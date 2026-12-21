import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const jsx = (type, props) => ({ type, props });
function loadCard(name, workspaceData) {
  const file = new URL('../src/features/budgets/presentation/components/' + name + '.tsx', import.meta.url);
  const js = ts.transpileModule(readFileSync(file, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: (initial) => [initial, () => {}] },
    '../../../../shared/interaction/SessionActivity': { useSessionInteraction: () => () => {} },
    'react-native': { Pressable: 'Pressable', View: 'View', Text: 'Text', StyleSheet: { create: (styles) => styles } },
    'kmlabs.components.reactnative': { InformationHelp: 'Help' },
    '../../../../shared/components/Panel': { Panel: 'Panel' },
    '../../../../shared/components/ControlIcon': { ControlIcon: 'Icon' },
    '../../../../shared/components/FinancialDataRow': { FinancialDataRow: 'FinancialRow' },
    '../../../../shared/charts/ChartTrack': { ChartTrack: 'ChartTrack' },
    '../../../../theme/layoutTokens': { typography: {}, spacing: {}, radius: {} },
    '../../../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: { feedback: {} } }) },
    '../../viewmodels/budgetItemCardPresentation': { budgetItemCardPresentation: () => null },
    '../../viewmodels/budgetWorkspaceData': workspaceData,
    '../../viewmodels/budgetFormatting': { formatCurrency: (amount) => 'R' + amount },
    './BudgetItemIcon': { BudgetItemIcon: 'BudgetIcon' },
    './BudgetCardMetrics': { BudgetCardMetrics: 'Metrics' },
  };
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((id) => {
    assert.ok(id in modules, id);
    return modules[id];
  }, module, module.exports);
  return module.exports[name];
}
function* walk(node) {
  if (Array.isArray(node)) {
    for (const child of node) yield* walk(child);
  } else if (node && typeof node === 'object') {
    yield node;
    yield* walk(node.props?.children);
  }
}

test('the allocation summary uses standard information help and keeps the actual amount', () => {
  const render = loadCard('BudgetAllocationCard', {
    budgetAmounts: () => ({ budgeted: 100, remaining: 0, unallocated: 19 }),
  });
  const result = [...walk(render({ budget: { amount: 0 }, items: [] }))];
  const help = result.find(({ type }) => type === 'Help');
  assert.equal(help.props.subject, 'unallocated transactions');
  assert.match(help.props.document.introduction, /did not match any of your budget items/);
  assert.match(help.props.document.blocks[0].text, /bottom of the Budget items list/);
  assert.ok(result.some(({ type, props }) => type === 'Text' && props.children === 'R19'));
});

test('regular and system cards hide transaction counts and preserve status pills, context, and actions', () => {
  const render = loadCard('BudgetItemListCard', { isUnallocated: (item) => item.isSystemGenerated, isOtherIncome: () => false });
  const base = { name: 'Example', amount: 100, spentAmount: 40, transactionCount: 97 };
  const onPress = () => {};
  for (const flags of [{ isRecurring: true }, { isSystemGenerated: true }, {}]) {
    const card = render({ item: { ...base, ...flags }, onPress });
    const text = [...walk(card)].filter(({ type }) => type === 'Text').map(({ props }) => props.children).join(' ');
    assert.doesNotMatch(text, /97/);
    assert.equal(card.props.onPress, onPress);
    assert.equal(text.includes('Recurring'), Boolean(flags.isRecurring));
    assert.equal(text.includes('System'), Boolean(flags.isSystemGenerated));
    assert.equal(text.includes('Transactions outside a budget item'), Boolean(flags.isSystemGenerated));
  }
});

test('system budget cards place the System pill on its own left-aligned row below the explanation', () => {
  const render = loadCard('BudgetItemListCard', {
    isUnallocated: (item) => item.id === 2,
    isOtherIncome: (item) => item.id === 1,
  });
  const base = { name: 'Item', amount: 100, spentAmount: 40, isSystemGenerated: true };
  for (const [id, explanation] of [[1, 'Income outside salary'], [2, 'Transactions outside a budget item']]) {
    const card = render({ item: { ...base, id }, onPress() {} });
    const children = card.props.children.props.children.flat().filter(Boolean);
    const [description, pill] = children.slice(-2);
    assert.equal(description.type, 'Text');
    assert.equal(description.props.children, explanation);
    assert.equal(pill.type, 'View');
    assert.equal(pill.props.style[0].alignSelf, 'flex-start');
    assert.equal(pill.props.children.props.children, 'System');
  }
});
