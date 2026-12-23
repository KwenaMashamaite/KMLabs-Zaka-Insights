import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { createTransactionFilter } from '../src/features/transactions/viewmodels/transactionFormatting.ts';
import * as accountPortfolio from '../src/features/accounts/viewmodels/accountPortfolio.ts';
import * as formatting from '../src/features/transactions/viewmodels/transactionFormatting.ts';
import * as draft from '../src/features/transactions/viewmodels/transactionFilterDraft.ts';
import * as period from '../src/features/transactions/viewmodels/transactionPeriodPicker.ts';
import * as grouping from '../src/features/transactions/viewmodels/groupingCategoryDraft.ts';
import * as operations from '../src/features/transactions/viewmodels/transactionCategoryOperations.ts';
import * as categoryChoices from '../src/features/transactions/viewmodels/transactionFilterCategories.ts';
const { partitionFilterCategories } = categoryChoices;

const jsx = (type, props) => ({ type, props });
function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((item) => find(item, type));
  if (!node || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props?.children, type), ...find(node.props?.footer, type)];
}
function harness(file, component, initial, supplied = {}) {
  const s = [], refs = [];
  let hook = 0;
  const react = {
    useState: (value) => {
      const i = hook++;
      if (!(i in s)) s[i] = typeof value === 'function' ? value() : value;
      return [s[i], (next) => { s[i] = typeof next === 'function' ? next(s[i]) : next; }];
    },
    useRef: (value) => { const i = hook++; if (!(i in refs)) refs[i] = { current: value }; return refs[i]; },
    useEffect() {}, useCallback: (fn) => fn,
  };
  const modules = {
    react, accountPortfolio, 'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'fragment' },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (v) => v, hairlineWidth: 1 },
      useWindowDimensions: () => ({ width: 390, fontScale: 1 }) },
    'kmlabs.components.reactnative': { UnderlineTabs: 'UnderlineTabs' },
    AppThemeProvider: { useAppTheme: () => ({ colors: { feedback: { info: { surface: 'surface', border: 'border', foreground: 'text' } } } }) },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    SessionActivity: { useSessionInteraction: () => () => {} },
    CategoryIconPreferences: { useCategoryIconPreferences: () => ({ iconFor: (name) => name === 'Food' ? 'groceries' : undefined }) },
    transactionFilterDraft: draft, transactionFormatting: formatting, transactionPeriodPicker: period, transactionFilterCategories: categoryChoices,
    bankProviderPresentation: { bankProviderPresentation: (provider) => ({ label: provider }) },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    TransactionCategoryBadge: { TransactionCategoryArtwork: 'TransactionCategoryArtwork' },
    ...supplied,
  };
  const code = ts.transpileModule(readFileSync(new URL('../src/features/transactions/presentation/' + file, import.meta.url), 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const out = {};
  new Function('require', 'exports', code)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, out);
  return () => { hook = 0; return out[component](initial); };
}
const label = (tree, type, value) => find(tree, type).find((props) => props.label === value || props.accessibilityLabel === value);

test('the ledger shows Reset filters only for applied criteria and always after Summary', () => {
  const defaultFilter = createTransactionFilter('2026-12');
  const accounts = [{ provider: 'Capitec', accountNumber: '12345678', statementMonths: ['2026-12-01'] }];
  const vm = { filter: defaultFilter, accounts, state: { data: {}, activity: 'idle' }, search: '',
    transactions: [], visibleTransactions: [], summaries: [], refresh() {} };
  const changes = [];
  const render = harness('screens/TransactionsLedgerView.tsx', 'TransactionsLedgerView',
    { client: {}, navigation: { setParams: (params) => changes.push(params) }, routeKey: 'ledger' }, {
      react: { useState: (value) => [value, () => {}], useCallback: (fn) => fn, useMemo: (factory) => factory() },
      'react-native': { SectionList: 'SectionList', View: 'View', Text: 'Text', StyleSheet: { create: (v) => v } },
      'kmlabs.components.reactnative': { SearchActionToolbar: 'SearchActionToolbar' },
      useTransactionLedgerViewModel: { useTransactionLedgerViewModel: () => vm },
      transferMatchPresentation: { numberTransferMatches: () => new Map() },
      useTransactionActionSheet: { useTransactionActionSheet: () => ({}) },
      TransactionChanges: { useTransactionChangeListener() {} },
      transactionLedgerPresentation: { groupLedgerByDate: () => [], ledgerSortLabel: () => 'Newest first',
        ledgerSortAccessibilityLabel: () => 'Sort transactions' },
      transactionStyles: { createTransactionStyles: () => ({}) },
    });
  const actions = () => find(find(render(), 'SectionList')[0].ListHeaderComponent, 'SearchActionToolbar')[0].actions;
  assert.deepEqual(actions().map(({ id }) => id), ['filters', 'sort', 'summary']);
  vm.filter = { ...defaultFilter, sort: { sortBy: 2, direction: 1 } };
  assert.deepEqual(actions().map(({ id }) => id), ['filters', 'sort', 'summary']);
  vm.filter = { ...vm.filter, category: 'Groceries' };
  assert.deepEqual(actions().map(({ id }) => id), ['filters', 'sort', 'summary', 'reset-filters']);
  actions().at(-1).onPress();
  assert.equal(changes[0].filter.category, '');
  assert.deepEqual(changes[0].filter.sort, vm.filter.sort);
  vm.filter = changes[0].filter;
  assert.deepEqual(actions().map(({ id }) => id), ['filters', 'sort', 'summary']);
});

test('filters switch one sheet at a time, retain draft, use exact provider/account identity and only commit from root', () => {
  const initial = createTransactionFilter('2026-12');
  const accounts = [
    { provider: 'Capitec', accountNumber: '12345678', kind: 1, name: 'Main', statementMonths: ['2026-12-01'] },
    { provider: 'Discovery', accountNumber: '12345678', kind: 'Credit', name: 'Credit', statementMonths: ['2026-11-01'] },
  ];
  let vm = { filter: initial, accounts, providers: ['Capitec', 'Discovery'], state: { data: accounts, activity: 'idle' }, errors: {},
    categoryScopeReady: true, resultCount: 33, setFilter(next) { vm.filter = next; },
    selectCategory(name) { vm.filter = { ...vm.filter, category: name }; },
    clear() { vm.filter = initial; }, apply() { return vm.filter; } };
  const events = [];
  const render = harness('screens/TransactionFiltersView.tsx', 'TransactionScopeView',
    { client: {}, filter: initial, presentation: 'sheet', onApply: (value) => events.push(value), onCancel: () => events.push('cancel') },
    { useTransactionFiltersViewModel: { useTransactionFiltersViewModel: () => vm } });
  let tree = render();
  assert.equal(find(tree, 'Screen').length, 0);
  assert.equal(find(tree, 'BottomSheet').length, 1);
  assert.equal(label(tree, 'ActionButton', 'Apply filters').accessibilityLabel, 'Apply filters, 33 transactions');
  label(tree, 'TransactionFilterGroupRow', 'Banks').onPress();
  tree = render();
  assert.equal(find(tree, 'BottomSheet').length, 0);
  const [bankPicker] = find(tree, 'TransactionFilterSelectionSheet');
  bankPicker.onConfirm(['Capitec']);
  tree = render();
  assert.deepEqual(vm.filter.providers, ['Capitec']);
  label(tree, 'TransactionFilterGroupRow', 'Accounts').onPress();
  const [accountPicker] = find(render(), 'TransactionFilterSelectionSheet');
  assert.deepEqual(accountPicker.options.map((option) => option.group), ['Capitec']);
  assert.deepEqual(accountPicker.options.map((option) => option.accountSection), ['Transaction']);
  assert.equal(accountPicker.options[0].label, 'Main');
  assert.equal(accountPicker.options[0].description, '•••• 5678');
  assert.ok(!accountPicker.options[0].description.includes(accounts[0].accountNumber));
  accountPicker.onConfirm([draft.accountKey(accounts[0])]);
  tree = render();
  assert.equal(label(tree, 'TransactionFilterGroupRow', 'Accounts').value, '•••• 5678');
  label(tree, 'TransactionFilterGroupRow', 'Period').onPress();
  const [periodPicker] = find(render(), 'TransactionPeriodSheet');
  periodPicker.onConfirm({ ...vm.filter, fromDate: '2026-11-22', toDate: '2026-12-15' });
  tree = render();
  label(tree, 'TransactionFilterGroupRow', 'Category').onPress();
  find(render(), 'TransactionFilterCategorySheet')[0].onSelect('Food');
  tree = render();
  assert.equal(events.length, 0);
  assert.equal(initial.category, '');
  label(tree, 'ActionButton', 'Apply filters').onPress();
  assert.equal(events[0].category, 'Food');
  assert.equal(events[0].fromDate, '2026-11-22');
  assert.deepEqual(events[0].accountSelections, [{ provider: 'Capitec', accountNumber: '12345678' }]);
  label(tree, 'ActionButton', 'Reset').onPress();
  assert.equal(vm.filter, initial);
});

test('bank/account multi-selection commits only on Apply and searches provider group and suffix', () => {
  const events = [];
  const options = [{ value: 'a', label: 'Main', description: '•••• 1234', group: 'Capitec' },
    { value: 'b', label: 'Credit', description: '•••• 5678', group: 'Discovery' }];
  const render = harness('components/TransactionFilterSelectionSheet.tsx', 'TransactionFilterSelectionSheet',
    { title: 'Select accounts', options, selected: [], allLabel: 'All accounts', searchable: true, onConfirm: (value) => events.push(value), onClose: () => events.push('cancel') });
  label(render(), 'FilterChoiceRow', options[1].label).onPress();
  let tree = render();
  assert.equal(label(tree, 'FilterChoiceRow', 'All accounts').selected, false);
  assert.equal(events.length, 0);
  find(tree, 'SearchField')[0].onChangeText('5678');
  tree = render();
  assert.deepEqual(find(tree, 'FilterChoiceRow').map(({ label }) => label), [options[1].label]);
  label(tree, 'ActionButton', 'Apply').onPress();
  assert.deepEqual(events, [['b']]);
});

test('account choices show only populated title-case headings under each bank', () => {
  const options = [
    { value: 'credit-a', label: 'Card A', group: 'Capitec', accountSection: 'Credit' },
    { value: 'txn-a', label: 'Main A', group: 'Capitec', accountSection: 'Transaction' },
    { value: 'credit-b', label: 'Card B', group: 'Discovery', accountSection: 'Credit' },
    { value: 'savings-b', label: 'Reserve', group: 'Discovery', accountSection: 'Savings' },
    { value: 'other-b', label: 'Unclassified', group: 'Discovery' },
  ];
  const saved = [];
  const render = harness('components/TransactionFilterSelectionSheet.tsx', 'TransactionFilterSelectionSheet',
    { title: 'Select accounts', options, selected: [], allLabel: 'All accounts', searchable: true,
      onConfirm: (value) => saved.push(value), onClose() {} });
  const headings = (tree) => find(tree, 'Text').filter((props) => props.accessibilityRole === 'header').map((props) => props.children);
  const tree = render();
  assert.deepEqual(headings(tree), ['Capitec', 'Transaction', 'Credit', 'Discovery', 'Credit', 'Savings']);
  assert.deepEqual(find(tree, 'FilterChoiceRow').map((props) => props.label),
    ['All accounts', 'Main A', 'Card A', 'Card B', 'Reserve', 'Unclassified']);
  label(tree, 'FilterChoiceRow', 'Card A').onPress();
  find(tree, 'SearchField')[0].onChangeText('savings');
  assert.deepEqual(headings(render()), ['Discovery', 'Savings']);
  label(render(), 'FilterChoiceRow', 'Reserve').onPress();
  label(render(), 'ActionButton', 'Apply').onPress();
  assert.deepEqual(saved, [['credit-a', 'savings-b']]);
});

test('period year grid replaces the repeated month list and custom calendar uses exact inclusive dates', () => {
  const filter = createTransactionFilter('2026-12');
  const events = [];
  const render = harness('components/TransactionPeriodSheet.tsx', 'TransactionPeriodSheet',
    { filter, months: ['2025-08', '2026-12'], onConfirm: (value) => events.push(value), onClose() {} });
  let tree = render();
  label(tree, 'ActionButton', '2026').onPress();
  tree = render();
  assert.equal(tree.props.title, 'Choose year');
  assert.equal(find(tree, 'SegmentedTabs').length, 0);
  assert.equal(label(tree, 'ActionButton', 'Apply period'), undefined);
  assert.deepEqual(find(tree, 'Pressable').map(({ accessibilityLabel }) => accessibilityLabel), ['2025', '2026']);
  tree.props.onClose();
  tree = render();
  assert.equal(tree.props.title, 'Choose a period');
  assert.equal(find(tree, 'SegmentedTabs')[0].value, 'month');
  assert.equal(events.length, 0);
  label(tree, 'ActionButton', '2026').onPress();
  label(render(), 'Pressable', '2025').onPress();
  tree = render();
  assert.equal(label(tree, 'Pressable', 'January').disabled, true);
  label(tree, 'Pressable', 'August').onPress();
  tree = render();
  label(tree, 'ActionButton', 'Apply period').onPress();
  assert.equal(events[0].month, '2025-08');
  find(tree, 'SegmentedTabs')[0].onChange('custom');
  tree = render();
  label(tree, 'Pressable', '05 Dec 2026').onPress();
  tree = render();
  label(tree, 'Pressable', '19 Dec 2026').onPress();
  label(render(), 'ActionButton', 'Apply period').onPress();
  assert.equal(events[1].fromDate, '2026-12-05');
  assert.equal(events[1].toDate, '2026-12-19');
  assert.equal(formatting.dateRangeFilter(events[1]).toDate, '2026-12-19T23:59:59.999Z');
});

test('period helpers handle leap years, Monday-first placement and reversed range', () => {
  const days = period.calendarMonthDates('2024-02');
  assert.equal(days.indexOf('2024-02-01'), 3);
  assert.ok(days.includes('2024-02-29'));
  assert.equal(period.shiftCalendarMonth('2026-01', -1), '2025-12');
  const changed = period.chooseRangeDate({ field: 'start', fromDate: '2026-12-01', toDate: '2026-12-05' }, '2026-12-10');
  assert.equal(changed.toDate, '');
  assert.deepEqual(period.chooseRangeDate(changed, '2026-12-03'), { fromDate: '2026-12-03', toDate: '2026-12-10', field: 'start' });
});

test('bank options respect scope, while every custom definition appears with real artwork and guidance', () => {
  const data = partitionFilterCategories(['Food', 'Car Wash', 'Transport'], [{ name: 'Car Wash', icon: 'custom-car-wash' }, { name: 'Unused' }]);
  assert.deepEqual(data.bank.map(({ name }) => name), ['Food', 'Transport']);
  assert.deepEqual(data.custom.map(({ name }) => name), ['Car Wash', 'Unused']);
  assert.equal(data.custom[0].icon, 'custom-car-wash');
  const events = [];
  const wrapper = harness('components/TransactionFilterCategorySheet.tsx', 'TransactionFilterCategorySheet',
    { selected: '', state: { data, activity: 'idle' }, onSelect: (name) => events.push(name), onClose() {} });
  const content = find(wrapper(), 'TransactionCategoryPickerContent')[0];
  assert.match(content.bankGuidance, /selected accounts during this period/);
  assert.equal(content.allowAny, true);
  const render = harness('components/TransactionCategoryPickerContent.tsx', 'TransactionCategoryPickerContent',
    content);
  let tree = render();
  assert.equal(label(tree, 'FilterChoiceRow', 'Food').leading.props.icon, 'groceries');
  assert.equal(find(tree, 'UnderlineTabs')[0].value, 'bank');
  assert.match(find(tree, 'UnderlineTabs')[0].options.find(({ value }) => value === 'bank').panel.message, /selected accounts during this period/);
  assert.equal(find(tree, 'GroupingHint').length, 0);
  find(tree, 'UnderlineTabs')[0].onChange('custom');
  tree = render();
  assert.equal(find(tree, 'UnderlineTabs')[0].value, 'custom');
  assert.match(find(tree, 'UnderlineTabs')[0].options.find(({ value }) => value === 'custom').panel.message, /all banks/);
  assert.equal(find(tree, 'GroupingHint').length, 0);
  assert.equal(label(tree, 'FilterChoiceRow', 'Car Wash').leading.props.icon, 'custom-car-wash');
  assert.ok(label(tree, 'FilterChoiceRow', 'Unused'));
  label(tree, 'FilterChoiceRow', 'Unused').onPress();
  assert.equal(events.length, 0);
  label(wrapper(), 'ActionButton', 'Apply').onPress();
  assert.deepEqual(events, ['Unused']);
});

test('grouping rule category picker uses the same content, provider scope, all custom definitions and explicit grouped labels', () => {
  const providerOptions = [
    { provider: 'Capitec', transactionTypes: ['Rent', 'Airtime'] },
    { provider: 'Discovery', transactionTypes: ['Groceries', 'Airtime'] },
  ];
  const custom = [{ name: 'Airtime', icon: 'custom-airtime' }, { name: 'Unused', icon: 'custom-tea' }];
  const render = harness('components/GroupingCategoryEditor.tsx', 'GroupingCategoryEditor',
    { client: {}, categories: [], onClose() {}, onSaved() {} }, {
      groupingCategoryDraft: grouping, transactionCategoryOperations: operations,
      budgetIconCatalog: { findBudgetIcon: () => undefined }, GroupingCategoryRow: { groupingIcons: [] },
      GroupingCategoryFields: { GroupingHint: 'GroupingHint', GroupingPickerField: 'GroupingPickerField', GroupingChoiceRow: 'GroupingChoiceRow', GroupingRuleCard: 'GroupingRuleCard' },
      ConfirmationActions: { SheetConfirmationAction: 'SheetConfirmationAction' },
      useLoadBoundary: { useLoadBoundary: () => ({ data: { providerOptions, custom }, activity: 'idle' }) },
    });
  let tree = render();
  assert.ok(find(tree, 'Text').some(({ children }) => children === 'Include grouped categories'));
  assert.ok(find(tree, 'Text').some(({ children }) => children === 'Exclude grouped categories'));
  label(tree, 'ActionButton', 'Add rule').onPress();
  tree = render();
  label(tree, 'GroupingPickerField', 'Statement provider').onPress();
  tree = render();
  find(tree, 'GroupingChoiceRow').find(({ option }) => option.value === 'Discovery').onPress();
  find(render(), 'SheetConfirmationAction')[0].onConfirm();
  tree = render();
  label(tree, 'GroupingPickerField', 'Transaction category (optional)').onPress();
  tree = render();
  const [picker] = find(tree, 'TransactionCategoryPickerContent');
  assert.equal(find(tree, 'BottomSheet').length, 1);
  assert.match(picker.bankGuidance, /Discovery/);
  assert.deepEqual(picker.choices.bank.map(({ name }) => name), ['Groceries']);
  assert.deepEqual(picker.choices.custom.map(({ name }) => name), ['Airtime', 'Unused']);
  assert.equal(picker.allowAny, true);
  picker.onSelect('Unused');
  find(render(), 'SheetConfirmationAction')[0].onConfirm();
  tree = render();
  assert.equal(label(tree, 'GroupingPickerField', 'Transaction category (optional)').value, 'Unused');
  assert.equal(find(tree, 'SheetConfirmationAction')[0].confirmDisabled, false);
});

test('uncategorised bank records stay filterable, but cannot be assigned as a new category', () => {
  const bankOptions = [{ provider: 'Capitec', transactionTypes: ['Groceries', 'No category'] },
    { provider: 'Discovery', transactionTypes: ['Transport'] }];
  const eligible = operations.providerCategoryOptions('Capitec', bankOptions, true);
  assert.deepEqual(partitionFilterCategories(eligible, []).bank.map(({ name }) => name), ['Groceries', 'No category']);
  assert.deepEqual(operations.providerCategoryOptions('Capitec', bankOptions), ['Groceries']);
});

test('preview is debounced, uses the ledger query and search, hides stale counts and loads category choices on demand', async () => {
  const source = readFileSync(new URL('../src/features/transactions/viewmodels/useTransactionFiltersViewModel.ts', import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
  const slots = [], deps = [], effects = [], timers = new Map();
  let cursor = 0, boundary = 0, sequence = 0, calls = [], previewData = undefined, choicesOpen = false;
  const accounts = [
    { provider: 'Capitec', accountNumber: '1111', statementMonths: ['2026-12'] },
    { provider: 'Discovery', accountNumber: '1111', statementMonths: ['2026-12'] },
  ];
  const initial = draft.withAccountKeys({ ...createTransactionFilter('2026-12'), description: 'Shop', flow: 'MoneyOut',
    minimumAmount: '12.5', maximumAmount: '100' }, accounts, [draft.accountKey(accounts[1])]);
  const client = { getAccounts: async () => accounts, getCustomCategories: async () => [],
    queryTransactions: async (queries) => {
      calls.push(queries);
      return { transactions: [{ description: 'Shop groceries' }, { description: 'Shop transport' }], summaries: [] };
    } };
  const hooks = {
    useCallback: (fn) => fn, useMemo: (fn) => fn(),
    useState: (value) => { const i = cursor++; if (!(i in slots)) slots[i] = typeof value === 'function' ? value() : value;
      return [slots[i], (next) => { slots[i] = typeof next === 'function' ? next(slots[i]) : next; }]; },
    useEffect: (fn, current) => { const i = cursor++; if (!deps[i] || current.some((v, j) => v !== deps[i][j])) {
      deps[i] = current; effects.push(fn);
    } },
  };
  const boundaries = [];
  const modules = {
    react: hooks,
    useLoadBoundary: { useLoadBoundary: (key, load, enabled = true) => {
      const index = boundary++;
      boundaries[index] = { key, load, enabled };
      return { data: index === 0 ? accounts : index === 2 ? previewData : undefined, activity: 'idle', failure: null, refresh() {} };
    } },
    transactionFormatting: formatting, transactionFilterDraft: draft, transactionFilterCategories: { partitionFilterCategories },
    transactionLedgerPresentation: { searchLedger: (records, search) => records.filter(({ description }) => description.includes(search)) },
  };
  const out = {};
  new Function('require', 'exports', 'setTimeout', 'clearTimeout', js)((name) => modules[name.split('/').at(-1)], out,
    (fn) => { timers.set(++sequence, fn); return sequence; }, (id) => timers.delete(id));
  const render = () => {
    cursor = boundary = 0;
    const vm = out.useTransactionFiltersViewModel(client, initial, true, 'groceries', choicesOpen);
    effects.splice(0).forEach((effect) => effect());
    return vm;
  };
  const settle = () => { const pending = [...timers.values()]; timers.clear(); pending.forEach((fn) => fn()); };
  let model = render();
  assert.equal(boundaries[1].enabled, false);
  assert.equal(boundaries[2].enabled, false);
  assert.equal(model.resultCount, undefined);
  settle(); model = render();
  assert.equal(boundaries[2].enabled, true);
  previewData = await boundaries[2].load(new AbortController().signal);
  model = render();
  assert.equal(model.resultCount, 1);
  assert.equal(calls.length, 1);
  assert.equal(calls[0][0].provider, 'Discovery');
  assert.deepEqual(calls[0][0].filter.accountNumbers, ['1111']);
  assert.equal(calls[0][0].filter.minimumAmount, 12.5);
  assert.equal(calls[0][0].filter.description, 'Shop');
  assert.equal(calls[0][0].filter.flow, 2);
  model.setFilter({ ...model.filter, maximumAmount: '200' });
  assert.equal(render().resultCount, undefined);
  assert.equal(boundaries[2].enabled, false);
  choicesOpen = true;
  render();
  assert.equal(boundaries[1].enabled, true);
});

test('active filter counts are grouped, zero is a real bound, period and reset are consistent', () => {
  const initial = createTransactionFilter('2026-12');
  assert.deepEqual(draft.transactionFilterActivity(initial, '2026-12'), { total: 0, advanced: 0 });
  const three = { ...initial, category: 'Groceries', flow: 'MoneyOut', minimumAmount: '100', maximumAmount: '800' };
  assert.deepEqual(draft.transactionFilterActivity(three, '2026-12'), { total: 3, advanced: 0 });
  const advanced = { ...three, maximumFee: '0', minimumBalance: '500', month: '2026-11', sort: { sortBy: 8, direction: 1 } };
  assert.deepEqual(draft.transactionFilterActivity(advanced, '2026-12'), { total: 6, advanced: 2 });
  const reset = draft.resetTransactionFilter(advanced, '2026-12', []);
  assert.deepEqual(draft.transactionFilterActivity(reset, '2026-12'), { total: 0, advanced: 0 });
  assert.equal(reset.month, '2026-12');
  assert.deepEqual(reset.sort, advanced.sort);
  assert.equal(advanced.minimumBalance, '500');
});

test('advanced fields stay inside one expandable panel, show the active count and block invalid filters', () => {
  const initial = createTransactionFilter('2026-12');
  const accounts = [{ provider: 'Capitec', accountNumber: '1234', statementMonths: ['2026-12'] },
    { provider: 'Discovery', accountNumber: '5678', statementMonths: ['2026-12'] }];
  let vm = { filter: { ...initial, description: 'Rosebank' }, accounts, providers: ['Capitec', 'Discovery'], singleAccount: false,
    defaultMonth: '2026-12', state: { data: accounts, activity: 'idle' }, errors: {}, categoryScopeReady: true, resultCount: 48,
    setFilter(next) { vm.filter = next; vm.errors = draft.validateTransactionDraft(next, accounts); },
    clear() { vm.filter = initial; vm.errors = {}; }, apply() { return draft.commitTransactionDraft(vm.filter, accounts); } };
  const events = [];
  const render = harness('screens/TransactionFiltersView.tsx', 'TransactionScopeView',
    { client: {}, filter: initial, presentation: 'sheet', onApply: (value) => events.push(value), onCancel() {} },
    { useTransactionFiltersViewModel: { useTransactionFiltersViewModel: () => vm },
      GroupingCategoryFields: { GroupingHint: 'GroupingHint' } });
  let tree = render();
  assert.equal(label(tree, 'ActionButton', 'Reset').disabled, false);
  find(tree, 'SearchField')[0].onClear();
  tree = render();
  assert.equal(vm.filter.description, '');
  assert.equal(label(tree, 'ActionButton', 'Reset').disabled, true);
  label(tree, 'TransactionFilterGroupRow', 'Advanced filters').onPress();
  tree = render();
  assert.ok(find(tree, 'GroupingHint').some((item) => item.children === 'Select one account to filter by balance.'));
  assert.equal(label(tree, 'TransactionAmountBounds', 'Balance'), undefined);
  const fees = label(tree, 'TransactionAmountBounds', 'Fees');
  fees.onChange('minimumFee', '50');
  label(render(), 'TransactionAmountBounds', 'Fees').onChange('maximumFee', '20');
  tree = render();
  assert.equal(label(tree, 'TransactionFilterGroupRow', 'Advanced filters').value, '1 active');
  assert.equal(label(tree, 'TransactionFilterGroupRow', 'Advanced filters').expanded, true);
  assert.equal(label(tree, 'ActionButton', 'Apply filters').disabled, true);
  label(tree, 'TransactionAmountBounds', 'Fees').onChange('maximumFee', '80');
  vm.singleAccount = true;
  tree = render();
  label(tree, 'TransactionAmountBounds', 'Balance').onChange('minimumBalance', '500');
  vm.filter = draft.withAccountKeys(vm.filter, accounts, [draft.accountKey(accounts[0])]);
  vm.errors = draft.validateTransactionDraft(vm.filter, accounts);
  tree = render();
  assert.equal(label(tree, 'TransactionFilterGroupRow', 'Advanced filters').value, '2 active');
  assert.equal(label(tree, 'ActionButton', 'Apply filters').disabled, false);
  label(tree, 'ActionButton', 'Apply filters').onPress();
  assert.equal(events[0].maximumFee, '80');
  assert.equal(events[0].minimumBalance, '500');
});

test('currency floor/ceiling fields keep Rand prefix, float filled labels and display a group error', () => {
  const render = harness('components/TransactionAmountBounds.tsx', 'TransactionAmountBounds',
    { compact: true, label: 'Fees', minimum: 'minimumFee', maximum: 'maximumFee',
      values: { minimumFee: '50', maximumFee: '20' }, errors: { maximumFee: 'Maximum must be at least the minimum.' }, onChange() {} });
  const tree = render();
  const fields = find(tree, 'TransactionCurrencyField');
  assert.deepEqual(fields.map(({ label, value, invalid }) => ({ label, value, invalid })), [
    { label: 'Minimum', value: '50', invalid: false }, { label: 'Maximum', value: '20', invalid: true }]);
  assert.ok(find(tree, 'Text').some(({ children }) => children === 'Maximum must be at least the minimum.'));
  const colors = { error: 'red', muted: 'grey', text: 'white', softBorder: 'grey', solidSurface: 'black', feedback: { info: { border: 'gold' } } };
  const field = harness('components/TransactionCurrencyField.tsx', 'TransactionCurrencyField',
    { label: 'Maximum', accessibilityLabel: 'Maximum fees', value: '20', invalid: true, onChange() {} },
    { AppThemeProvider: { useAppTheme: () => ({ colors }) },
      layoutTokens: { radius: {}, spacing: {}, typography: { caption: { fontSize: 12 } } },
      'react-native': { View: 'View', Text: 'Text', TextInput: 'TextInput', StyleSheet: { create: (v) => v },
        useWindowDimensions: () => ({ fontScale: 1 }) } });
  const fieldTree = field();
  assert.ok(find(fieldTree, 'Text').some(({ children }) => children === 'R'));
  assert.ok(find(fieldTree, 'Text').some(({ children }) => children === 'Maximum'));
  assert.equal(find(fieldTree, 'TextInput')[0].value, '20');
});

test('description search clear is shown only for content and clears without affecting other filters', () => {
  let cleared = 0;
  const make = (value) => harness('../../../shared/components/SearchField.tsx', 'SearchField',
    { value, appearance: 'embedded', onClear: () => cleared++, clearAccessibilityLabel: 'Clear transaction description' })();
  let tree = make('Rosebank');
  const [field] = find(tree, 'TextField');
  const [clear] = find(field.trailing, 'Pressable');
  assert.equal(clear.accessibilityLabel, 'Clear transaction description');
  clear.onPress();
  assert.equal(cleared, 1);
  tree = make('');
  assert.equal(find(tree, 'TextField')[0].trailing, undefined);
});

test('the account option renders the masked number beneath the name and keeps one selection control', () => {
  const render = harness('components/FilterChoiceRow.tsx', 'FilterChoiceRow', {
    label: 'Long Name for an Emergency Savings Account', description: '•••• 7820',
    selected: true, multiple: true, onPress() {},
  });
  const tree = render();
  const [copy] = find(tree, 'View').filter((view) => find(view.children, 'Text').length === 2);
  assert.deepEqual(find(copy.children, 'Text').map(({ children }) => children),
    ['Long Name for an Emergency Savings Account', '•••• 7820']);
  assert.equal(find(tree, 'SelectionMark').length, 1);
  assert.equal(tree.props.accessibilityState.checked, true);
});
