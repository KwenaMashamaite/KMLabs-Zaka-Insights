import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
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
