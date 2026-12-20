import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import {
  blankGroupingRule, changeGroupingRuleScope, groupingDescriptionOptions, groupingDraft, groupingRequest, validateGroupingRule,
} from '../src/features/transactions/viewmodels/groupingCategoryDraft.ts';

const discovery = {
  provider: 'Discovery',
  transactionTypes: ['Takeaways', 'Groceries'],
  descriptions: ['FOOD SHOP', 'RESTAURANT'],
  descriptionsByTransactionType: [
    { category: 'Takeaways', descriptions: ['RESTAURANT', ' RESTAURANT ', 'TAKEAWAY', '', 'X'.repeat(241)] },
    { category: 'Groceries', descriptions: ['FOOD SHOP'] },
  ],
};
const capitec = { provider: 'Capitec', transactionTypes: ['Groceries'], descriptions: ['OTHER SHOP'] };

test('transaction description choices are restricted to the selected provider and statement category', () => {
  const options = [discovery, capitec];
  assert.deepEqual(groupingDescriptionOptions(options, { ...blankGroupingRule, provider: ' discovery ', category: 'takeaways' }), ['RESTAURANT', 'TAKEAWAY']);
  assert.deepEqual(groupingDescriptionOptions(options, { ...blankGroupingRule, provider: 'Discovery' }), ['FOOD SHOP', 'RESTAURANT']);
  assert.deepEqual(groupingDescriptionOptions(options, { ...blankGroupingRule, provider: 'Discovery', category: 'Unknown' }), []);
  assert.deepEqual(groupingDescriptionOptions(options, { ...blankGroupingRule, provider: 'Capitec', category: 'Groceries' }), []);
  assert.deepEqual(groupingDescriptionOptions(options, { ...blankGroupingRule, provider: 'Capitec' }), ['OTHER SHOP']);
});

test('an existing saved description survives when it is no longer offered', () => {
  assert.deepEqual(groupingDescriptionOptions([discovery], {
    ...blankGroupingRule, provider: 'Discovery', category: 'takeaways', descriptionValue: 'PREVIOUS DESCRIPTION', descriptionMatchType: 2,
  }), ['RESTAURANT', 'TAKEAWAY', 'PREVIOUS DESCRIPTION']);
});

test('changing providers or statement categories clears conditions scoped to the old selection', () => {
  const rule = { provider: 'Discovery', category: 'Takeaways', descriptionValue: 'TAKEAWAY', descriptionMatchType: 2, name: 'Dinner' };
  assert.deepEqual(changeGroupingRuleScope(rule, { provider: 'Capitec' }),
    { ...rule, provider: 'Capitec', category: null, descriptionValue: null, descriptionMatchType: null });
  assert.deepEqual(changeGroupingRuleScope(rule, { category: 'Groceries' }),
    { ...rule, category: 'Groceries', descriptionValue: null, descriptionMatchType: null });
  assert.deepEqual(changeGroupingRuleScope(rule, { category: 'Takeaways' }), rule);
  assert.equal(rule.descriptionValue, 'TAKEAWAY');
});

test('category and matching-rule validation permits multiple provider rules in one request; invalid writes are blocked', () => {
  const first = { ...blankGroupingRule, provider: 'Discovery', category: 'Takeaways', descriptionValue: 'TAKEAWAY', descriptionMatchType: 1 };
  const second = { ...blankGroupingRule, provider: 'Capitec', descriptionValue: 'OTHER SHOP', descriptionMatchType: 1 };
  assert.ok(validateGroupingRule(blankGroupingRule));
  assert.ok(validateGroupingRule({ ...blankGroupingRule, provider: 'Discovery' }));
  assert.ok(validateGroupingRule({ ...first, descriptionMatchType: null }));
  assert.equal(validateGroupingRule(first), undefined);
  assert.equal(validateGroupingRule(second), undefined);
  assert.ok('error' in groupingRequest(groupingDraft(), []));
  const result = groupingRequest({ ...groupingDraft(), name: 'Takeouts', rules: [first, second] }, []);
  assert.deepEqual(result.request?.rules, [first, second]);
});

test('the actual category editor uses one staged sheet, valid-only footer actions and the description-options endpoint', async () => {
  const editor = await readFile(new URL('../src/features/transactions/presentation/components/GroupingCategoryEditor.tsx', import.meta.url), 'utf8');
  const fields = await readFile(new URL('../src/features/transactions/presentation/components/GroupingCategoryFields.tsx', import.meta.url), 'utf8');
  assert.equal(editor.match(/<BottomSheet\b/g)?.length, 1);
  assert.match(editor, /key=\{choice \? 'choice-' \+ choice.title : rule \? 'rule' : 'category'\}/);
  assert.match(editor, /if \(choice\)[\s\S]*setChoice\(undefined\)[\s\S]*else if \(rule\)[\s\S]*setRule\(undefined\)[\s\S]*else[\s\S]*onClose\(\)/);
  assert.match(editor, /getCategoryRuleOptions\(signal\)/);
  assert.match(editor, /confirmDisabled=\{confirmDisabled\}/);
  assert.match(editor, /hint=\{parentHint\}/);
  assert.ok(fields.indexOf('{hint ? (') < fields.indexOf('<FieldFrame'));
});

async function loadCategoryComponent(name, overrides = {}) {
  const input = await readFile(new URL('../src/features/transactions/presentation/components/' + name + '.tsx', import.meta.url), 'utf8');
  const { outputText, diagnostics } = ts.transpileModule(input, { fileName: name + '.tsx', reportDiagnostics: true,
    compilerOptions: { target: ts.ScriptTarget.ESNext, jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.CommonJS } });
  assert.deepEqual(diagnostics, []);
  const element = (type, props) => ({ type, props });
  const actualDraft = await import('../src/features/transactions/viewmodels/groupingCategoryDraft.ts');
  const mock = {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (styles) => styles } },
    react: {
      useState: (value) => [typeof value === 'function' ? value() : value, () => {}],
      useCallback: (fn) => fn, useRef: (current) => ({ current }),
    },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { spacing: {}, typography: {} },
    groupingCategoryDraft: actualDraft,
    CategoryIconPreferences: { useCategoryIconPreferences: () => ({ iconFor() {} }) },
    SessionActivity: { useSessionInteraction: () => () => {} },
    useLoadBoundary: { useLoadBoundary: () => ({}) },
    GroupingCategoryRow: { groupingIcons: [] },
    ...overrides,
  };
  const exports = {};
  new Function('require', 'exports', outputText)((path) => mock[path] ?? mock[path.split('/').at(-1)]
    ?? new Proxy({}, { get: (_target, component) => component }), exports);
  return exports;
}

function categoryNodes(input) {
  if (Array.isArray(input)) return input.flatMap(categoryNodes);
  if (!input?.props) return [];
  return [input, ...Object.values(input.props).flatMap(categoryNodes)];
}

test('Add subcategory displays its fixed parent and saves against that parent even if the draft differs', async () => {
  const parent = { id: 1, name: 'Food', icon: 'groceries' };
  const other = { id: 2, name: 'Car Ownership', icon: 'transport' };
  const calls = [];
  const { GroupingCategoryEditor } = await loadCategoryComponent('GroupingCategoryEditor', {
    react: {
      useState: (value) => [typeof value === 'function' ? {
        ...value(), parentCategoryId: other.id, name: 'New subcategory', rules: [{ ...blankGroupingRule, provider: 'Discovery', category: 'Groceries' }],
      } : value, () => {}],
      useCallback: (fn) => fn, useRef: (current) => ({ current }),
    },
  });
  const client = { createGroupingCategory: async (payload) => { calls.push(payload); return { id: 3, ...payload }; } };
  const editor = (extra) => categoryNodes(GroupingCategoryEditor({
    client, categories: [parent, other], onSaved() {}, onClose() {}, ...extra,
  }));
  const locked = editor({ parentId: parent.id });
  const field = locked.find(({ props }) => props.label === 'Parent category');
  assert.equal(field.props.value, parent.name);
  assert.equal(field.props.icon, parent.icon);
  assert.equal(field.props.onPress, undefined);
  assert.equal(field.props.hint, undefined);
  assert.ok(!locked.some(({ props }) => props.label === 'Parent category (optional)'));
  const save = locked.find(({ props }) => props.confirmLabel === 'Save group');
  assert.equal(save.props.confirmDisabled, false);
  save.props.onConfirm();
  assert.equal(calls[0]?.parentCategoryId, parent.id);

  for (const props of [{}, { category: { id: 4, name: 'Existing' }, parentId: parent.id }]) {
    const editable = editor(props).find(({ props }) => props.label === 'Parent category (optional)');
    assert.equal(typeof editable?.props.onPress, 'function');
  }
});

test('a display-only parent has neither a button nor a dropdown chevron', async () => {
  const { GroupingPickerField } = await loadCategoryComponent('GroupingCategoryFields');
  const render = (onPress) => categoryNodes(GroupingPickerField({ label: 'Parent category', value: 'Food', icon: 'groceries', onPress }));
  const locked = render(undefined);
  assert.ok(locked.some(({ props }) => props.children === 'Food'));
  assert.ok(!locked.some(({ props }) => props.accessibilityRole === 'button' || props.name === 'chevron-down'));
  const editable = render(() => {});
  assert.ok(editable.some(({ props }) => props.accessibilityRole === 'button'));
  assert.ok(editable.some(({ props }) => props.name === 'chevron-down'));
});
