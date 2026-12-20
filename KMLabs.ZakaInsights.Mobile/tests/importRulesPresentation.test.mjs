import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const read = (name) => readFileSync(new URL('../src/' + name, import.meta.url), 'utf8');
const root = 'features/transactions/presentation/';
const screens = root + 'screens/';

function compile(file, modules) {
  const code = ts.transpileModule(read(file), {
    compilerOptions: { jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.CommonJS },
  }).outputText;
  const mod = { exports: {} };
  new Function('module', 'exports', 'require', code)(mod, mod.exports, (key) => {
    const value = modules[key] ?? modules[key.split('/').at(-1)];
    assert.ok(value, key);
    return value;
  });
  return mod.exports;
}

const element = (type, props) => ({ type, props: props ?? {} });
const jsx = { jsx: element, jsxs: element, Fragment: 'Fragment' };
const find = (node, type) => Array.isArray(node) ? node.flatMap((item) => find(item, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node] : []), ...find(node.props?.children, type)];

test('all three category subpanels share exactly the same navigation and import rules is not a primary tab', () => {
  const { categoryWorkspaceTabs, categorySubpanels, TransactionTabs } = compile(root + 'components/TransactionTabs.tsx', {
    'react/jsx-runtime': jsx, PanelTabs: { PanelTabs: 'PanelTabs' },
  });
  assert.deepEqual(categoryWorkspaceTabs.map(({ label }) => label), ['Ledger', 'Categories']);
  assert.deepEqual(categorySubpanels.map(({ label }) => label), ['Transaction categories', 'Category groups', 'Import rules']);
  assert.deepEqual(TransactionTabs({ active: 'transactions' }).props.options.map(({ label }) => label), ['Ledger', 'Categories', 'Transfers']);
  for (const name of ['DerivedCategoriesView', 'TransactionCategoriesView', 'FutureOverridesView']) {
    const source = read(screens + name + '.tsx');
    assert.match(source, /<PanelTabs label="Transaction views" options=\{categoryWorkspaceTabs\} value="categories"/);
    assert.match(source, /<PanelTabs level="nested" label="Category views" options=\{categorySubpanels\}/);
  }
  assert.match(read(screens + 'DerivedCategoriesView.tsx'), /navigation.replace\('FutureOverrides', \{ month \}\)/);
  assert.match(read(screens + 'TransactionCategoriesView.tsx'), /navigation.replace\('FutureOverrides', \{ month \}\)/);
  assert.match(read(screens + 'FutureOverridesView.tsx'), /navigation.replace\('TransactionCategories', \{ month: month === 'all' \? undefined : month \}\)/);
  assert.doesNotMatch(read(screens + 'TransactionsLedgerView.tsx'), /replace\('FutureOverrides'/);
});

test('list and detail show real provider identities plus original and replacement categories', () => {
  const rule = { provider: 'Discovery', id: 1, description: 'Example merchant', category: 'Dining',
    overrideCategory: 'Groceries', createdAtUtc: '2026-11-02T12:00:00Z' };
  const colors = { muted: 'muted', text: 'text', informationText: 'info', positive: 'green', softBorder: 'border',
    feedback: { info: { border: 'gold' }, success: { foreground: 'green' } } };
  let opens = 0;
  const { ImportRuleListCard, ImportRuleChange, ImportRuleIdentityCard } = compile(root + 'components/ImportRuleCards.tsx', {
    'react/jsx-runtime': jsx, 'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (s) => s } },
    'kmlabs.components.reactnative': { Icon: 'Icon' }, BankProviderIcon: { BankProviderIcon: 'BankProviderIcon' },
    bankProviderPresentation: { bankProviderPresentation: () => ({ label: 'Discovery Bank' }) },
    ControlIcon: { ControlIcon: 'ControlIcon' }, Panel: { Panel: 'Panel' },
    SessionActivity: { useSessionInteraction: () => () => {} }, AppThemeProvider: { useAppTheme: () => ({ colors }) },
    layoutTokens: { spacing: {}, typography: { caption: {}, body: {} } },
    futureOverrideRules: { futureOverrideDate: () => '02 Nov 2026' },
    TransactionCategoryBadge: { TransactionCategoryArtwork: 'TransactionCategoryArtwork' },
  });
  const row = ImportRuleListCard({ rule, onPress: () => { opens++; } });
  row.props.onPress();
  assert.equal(opens, 1);
  assert.equal(find(row, 'BankProviderIcon')[0].props.provider, 'Discovery');
  assert.match(row.props.accessibilityLabel, /Discovery Bank, Dining to Groceries/);
  const details = ImportRuleIdentityCard({ rule });
  assert.ok(find(details, 'Text').some(({ props }) => props.children === 'Active'));
  assert.ok(find(details, 'Text').some(({ props }) => props.children === 'Example merchant'));
  const comparison = ImportRuleChange({ rule, illustrated: true });
  assert.deepEqual(find(comparison, 'TransactionCategoryArtwork').map(({ props }) => props.category), ['Dining', 'Groceries']);
});

test('sort is local and stopping a rule uses the existing provider-scoped mutation with one confirmation', () => {
  const list = read(screens + 'FutureOverridesView.tsx');
  const detail = read(screens + 'FutureOverrideDetailView.tsx');
  const sort = read(root + 'components/FutureOverrideSortSheet.tsx');
  assert.match(list, /<SearchField placeholder="Search rules"/);
  assert.match(list, /Import rules are created when you change a transaction’s category, enable Future imports and save/);
  assert.match(list, /matching transactions use your chosen category instead of the bank’s/);
  assert.match(list, /<ControlIcon name="sort"/);
  assert.match(list, /onApply=\{\(sort\) => \{ vm.setSort\(sort\)/);
  assert.match(sort, /title="Sort rules"/);
  assert.match(sort, /label: 'Date created'/);
  assert.match(sort, /label: 'Bank'/);
  assert.match(sort, /label: 'Description'/);
  assert.match(sort, /label: 'Category'/);
  assert.match(detail, /title="Import rule"/);
  assert.match(detail, /<ImportRuleChange rule=\{rule\} illustrated/);
  assert.match(detail, /title="Stop this rule\?"/);
  assert.match(detail, /<ImportRuleIdentityCard rule=\{rule\} confirmation/);
  assert.match(detail, /await cancelFutureOverride\(client, rule, controller.signal\)/);
  assert.match(detail, /navigation.popTo\('FutureOverrides', \{ month, cancelledRule:/);
  assert.match(detail, /dismissible=\{!busy\}/);
  assert.match(detail, /past transactions keep their current categories/i);
  assert.doesNotMatch(detail, /label="Cancel"|label="Close"/);
});
