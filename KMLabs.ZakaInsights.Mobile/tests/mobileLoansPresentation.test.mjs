import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { registerHooks } from 'node:module';
registerHooks({ resolve(specifier, context, next) {
  if (specifier.startsWith('.') && !/\.[a-z]+$/i.test(specifier)) return next(specifier + '.ts', context);
  return next(specifier, context);
} });
const { getAppColors } = await import('../src/theme/appTheme.ts');
const health = await import('../src/features/loans/viewmodels/loanCreditHealth.ts');
const finance = await import('../src/features/loans/viewmodels/carFinance.ts');
const { readLoanOverview } = await import('../src/features/loans/viewmodels/loanOverview.ts');
const clientModule = { exports: {} };
const clientCode = ts.transpileModule(readFileSync(new URL('../src/features/loans/services/LoansClient.ts', import.meta.url), 'utf8'),
  { compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 } }).outputText;
new Function('require', 'module', 'exports', clientCode)((path) => {
  if (path.endsWith('carFinance')) return finance;
  if (path.endsWith('loanCreditHealth')) return health;
  if (path.endsWith('loanOverview')) return { readLoanOverview };
  if (path.endsWith('ApiHttpError')) return { ApiHttpError: Error };
  throw Error('Unexpected import: ' + path);
}, clientModule, clientModule.exports);
const { LoansClient } = clientModule.exports;

const statement = {
  id: 11, accountId: 7, documentId: 4, vehicleDescription: 'Example vehicle', registrationNumber: null,
  statementDate: '2026-11-10', periodStart: '2026-10-11', periodEnd: '2026-11-10',
  commencedOn: '2026-01-01', expiryDate: '2031-12-31', originalTermMonths: 72, remainingInstalments: 62,
  originalCapital: 200000, outstandingCapital: 175000, actualContractBalance: 250000,
  instalmentAmount: 5000, frequency: 'Monthly', balloonResidual: 10000, advanceAmount: 0, arrearAmount: 0,
  instalmentDueDate: '2030-11-28', instalmentDueAmount: 5000, amountDue: 5000,
  paymentsReceived: 5000, interest: 1900, fees: 100, openingBalance: 178000,
};
const account = { id: 7, provider: 'volkswagen-financial-services', maskedAccountNumber: '•••• 9876', latestStatement: statement };
const card = (name, amount, usage, lastFour, limit = 10000) => ({
  provider: name, providerName: name + ' Bank', accountName: name + ' card', maskedAccountNumber: lastFour,
  creditLimit: limit, amountOwed: amount, availableCredit: limit - amount, utilizationPercent: usage, dataThrough: '2026-11-10',
});
const cards = [card('capitec', 2000, 20, '0001'), card('discovery', 6000, 60, '0002')];
const credit = { creditCards: cards, overallUtilizationPercent: 40, totalOwed: 8000, combinedCreditLimit: 20000, availableCredit: 12000 };
const overview = { totalDebt: 183000, categories: [
  { category: 'credit-cards', displayName: 'Credit cards', amountOwed: 8000, percentage: 8000 / 183000 * 100 },
  { category: 'car-finance', displayName: 'Car finance', amountOwed: 175000, percentage: 175000 / 183000 * 100 },
] };
const activity = [
  { id: 9, sequence: 1, date: '2026-10-28', description: 'Payment received', amount: 5000, isCredit: true, balance: 173000 },
  { id: 10, sequence: 2, date: '2026-11-10', description: 'Interest', amount: 1900, isCredit: false, balance: 174900 },
];
const source = new URL('../src/features/loans/presentation/', import.meta.url);
const make = (type, props) => ({ type, props });

function setup(name, theme, loadData, initial = {}, props = {}) {
  const colors = getAppColors(theme);
  const updates = [];
  let cursor = 0;
  const jsx = { jsx: make, jsxs: make, Fragment: 'Fragment' };
  const modules = {
    'react/jsx-runtime': jsx,
    'react': {
      useCallback: (f) => f,
      useState: (defaultValue) => {
        const index = cursor++;
        return [initial[index] ?? defaultValue, (value) => { updates[index] = value; }];
      },
    },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: (s) => s, hairlineWidth: 1 } },
    'react-native-svg': { __esModule: true, default: 'Svg', Circle: 'Circle' },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
  };
  const cache = {};
  function load(file) {
    if (cache[file]) return cache[file];
    const module = { exports: {} };
    const code = ts.transpileModule(readFileSync(new URL(file + '.tsx', source), 'utf8'), {
      compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
    }).outputText;
    new Function('require', 'module', 'exports', code)((path) => {
      if (modules[path]) return modules[path];
      const key = path.split('/').at(-1);
      if (key === 'useWorkspacePosition') return { useWorkspacePosition: (k, defaultValue) => [initial[k] ?? defaultValue, (v) => { updates.push(v); }] };
      if (key === 'AppThemeProvider') return { useAppTheme: () => ({ colors, themeMode: theme }) };
      if (key === 'layoutTokens') return { typography: { caption: {}, body: {}, compactLabel: {}, contentHeading: {}, display: {} }, spacing: { xs: 4, sm: 8, md: 12 } };
      if (key === 'loanCreditHealth') return health;
      if (key === 'carFinance') return finance;
      if (key === 'SessionActivity') return { useSessionInteraction: () => () => {} };
      if (key === 'useLoadBoundary') return { useLoadBoundary: (k) => ({ data: loadData[k], activity: 'idle', refresh() {} }) };
      if (key === 'useLoadRefreshControl') return { useLoadRefreshControl: () => undefined };
      if (key === 'ChartTrack') return { ChartTrack: 'ChartTrack', ChartProgress: 'ChartProgress' };
      if (['FinanceCards', 'LoanCreditCardsView', 'CarFinanceViews'].includes(key)) return load(key);
      return { [key]: key };
    }, module, module.exports);
    return cache[file] = module.exports;
  }
  const defaultProps = { client: {}, accountId: 7, statementId: 11, onBack() {}, onTab() {}, onUploads() {},
    onFinanceUpload() {}, onAgreement() {}, onHistory() {}, onStatement() {}, onPdf() {} };
  const tree = load(name === 'CarFinancePanel' || name === 'CarFinanceAgreementView' || name === 'CarFinanceHistoryView' || name === 'CarFinanceStatementView' ? 'CarFinanceViews' : name)[name]({ ...defaultProps, ...props });
  return { tree, colors, updates };
}

function nodes(input, out = []) {
  if (Array.isArray(input)) input.forEach((item) => nodes(item, out));
  else if (input && typeof input === 'object' && 'type' in input) {
    const node = typeof input.type === 'function' ? input.type(input.props) : input;
    if (node) { out.push(node); nodes(node.props.children, out); nodes(node.props.header, out); }
  }
  return out;
}
const all = (root, type) => nodes(root).filter((node) => node.type === type);
const copy = (root) => all(root, 'Text').map((node) => Array.isArray(node.props.children) ? node.props.children.join('') : node.props.children);

for (const theme of ['light', 'dark']) {
  test(theme + ': overview includes capital, real account counts, debt colour and coming up only for actual due dates', () => {
    const { tree, updates } = setup('LoansView', theme, { 'loan-workspace-overview': { overview, credit, accounts: [account] } });
    const texts = copy(tree);
    assert.ok(texts.includes(finance.financeMoney(183000)));
    assert.ok(texts.includes('Across 3 accounts'));
    assert.ok(texts.includes('Coming up'));
    assert.ok(!texts.includes(finance.financeMoney(statement.actualContractBalance)));
    all(tree, 'Pressable').find((p) => p.props.accessibilityLabel?.startsWith('Car finance,')).props.onPress();
    assert.equal(updates.at(-1), 'car');
  });
  test(theme + ': credit cards show provider icons, separate number and colour-coded utilisation and preserve detail action', () => {
    const { tree, colors, updates } = setup('LoanCreditCardsView', theme, { 'loan-credit-cards': credit });
    const rows = all(tree, 'Pressable').filter((p) => p.props.accessibilityLabel?.includes(' owed,'));
    assert.equal(rows.length, 2);
    rows.forEach((entry, i) => {
      assert.ok(copy(entry).includes(health.visibleCardSuffix(cards[i].maskedAccountNumber)));
      assert.equal(all(entry, 'BankProviderIcon')[0].props.provider, cards[i].provider);
      const amount = all(entry, 'Text').find((n) => n.props.children === finance.financeMoney(cards[i].amountOwed));
      assert.equal(amount.props.style[1].color, i ? colors.feedback.error.foreground : colors.feedback.success.foreground);
      assert.equal(all(entry, 'ChartTrack')[0].props.percent, cards[i].utilizationPercent);
      entry.props.onPress();
      assert.equal(updates[0], JSON.stringify([cards[i].provider, cards[i].maskedAccountNumber, cards[i].accountName]));
    });
    all(tree, 'Pressable').find((p) => p.props.accessibilityLabel === 'Learn more about credit health').props.onPress();
    assert.equal(updates[1], true);
  });
  test(theme + ': agreement and statement panels use reported capital, optional PDF and signed activity', () => {
    const a = setup('CarFinanceAgreementView', theme, { 'finance-agreement-7': account }).tree;
    assert.ok(copy(a).includes(finance.financeMoney(statement.actualContractBalance)));
    assert.ok(copy(a).includes(finance.financeMoney(statement.outstandingCapital)));
    const data = { 'finance-statement-11': { account, statement }, 'finance-activity-11': activity };
    const summary = setup('CarFinanceStatementView', theme, data).tree;
    assert.ok(copy(summary).includes('Where your payment went'));
    assert.ok(all(summary, 'ActionButton').some((b) => b.props.label === 'View statement PDF'));
    const noPdf = setup('CarFinanceStatementView', theme, { 'finance-statement-11': { account, statement: { ...statement, documentId: null } } }).tree;
    assert.ok(!all(noPdf, 'ActionButton').some((b) => b.props.label === 'View statement PDF'));
    const tx = setup('CarFinanceStatementView', theme, data, { financeStatementPanel: 'transactions' }).tree;
    assert.ok(copy(tx).includes('Payment received'));
    assert.ok(copy(tx).includes('Interest'));
    assert.ok(copy(tx).some((x) => x === '−' + finance.financeMoney(5000)));
  });
  test(theme + ': finance history uses actual chronological values and offers statement drilldown', () => {
    const old = { ...statement, id: 10, periodEnd: '2026-10-10', outstandingCapital: 178000 };
    let opened;
    const { tree } = setup('CarFinanceHistoryView', theme, { 'finance-history-7': { account, statements: [statement, old] } }, {},
      { onStatement: (accountId, statementId) => { opened = [accountId, statementId]; } });
    const chart = all(tree, 'CartesianChart')[0];
    assert.deepEqual(chart.props.points.map((p) => p.values[0]), [178000, 175000]);
    all(tree, 'Pressable').find((p) => p.props.accessibilityLabel?.startsWith('November')).props.onPress();
    assert.deepEqual(opened, [7, 11]);
  });
}

test('reconciled payment allocation, zero baseline, inaccurate totals and dates', () => {
  assert.deepEqual(finance.capitalProgress(statement), { amount: 25000, percent: 12.5 });
  assert.equal(finance.capitalProgress({ ...statement, originalCapital: 0 }).percent, undefined);
  assert.deepEqual(finance.paymentBreakdown(statement), { capital: 3000, reconciled: true, percent: 60 });
  assert.equal(finance.paymentBreakdown({ ...statement, fees: 200 }).percent, undefined);
  assert.equal(finance.paymentBreakdown({ ...statement, paymentsReceived: 0 }).reconciled, false);
  assert.equal(finance.daysUntil('2026-11-28', new Date(2026, 10, 25)), 3);
  assert.equal(finance.upcomingFinance([account], new Date(2031, 0, 1)).length, 0);
  assert.equal(finance.upcomingFinance([{ ...account, latestStatement: { ...statement, outstandingCapital: 0 } }], new Date(2026, 10, 25)).length, 0);
});
test('API contracts reject missing fields, wrong account and malformed transaction, and preserve sequence', async () => {
  assert.throws(() => finance.readCarFinanceAccounts([{ ...account, latestStatement: { ...statement, outstandingCapital: null } }]));
  assert.throws(() => finance.readCarFinanceStatements([statement], 1));
  assert.throws(() => finance.readCarFinanceTransactions([{ ...activity[0], amount: -1 }]));
  assert.deepEqual(finance.readCarFinanceTransactions([...activity].reverse()), activity);
  const paths = [];
  const client = new LoansClient({ async request(path) {
    paths.push(path);
    const data = path.endsWith('transactions') ? activity : path.endsWith('statements') ? [statement] : [account];
    return { ok: true, body: JSON.stringify({ success: true, data }) };
  } });
  const signal = new AbortController().signal;
  assert.deepEqual(await client.getCarFinance(signal), [account]);
  assert.deepEqual(await client.getCarFinanceStatements(7, signal), [statement]);
  assert.deepEqual(await client.getCarFinanceTransactions(11, signal), activity);
  assert.deepEqual(paths, ['/api/loans/car-finance', '/api/loans/car-finance/7/statements', '/api/loans/car-finance/statements/11/transactions']);
});

test('car finance selects the requested agreement, handles paid-off positions and opens correct routes', () => {
  const paid = { ...account, id: 8, latestStatement: { ...statement, id: 12, accountId: 8, outstandingCapital: 0, remainingInstalments: 0 } };
  const opened = [];
  const { tree } = setup('CarFinancePanel', 'dark', {}, {}, {
    accounts: [account, paid], selectedId: 8, onSelect: (id) => opened.push(id),
    onAgreement: (id) => opened.push(id), onHistory: (id) => opened.push(id),
  });
  assert.ok(copy(tree).includes('Paid off'));
  assert.ok(!copy(tree).includes('Next instalment'));
  const buttons = all(tree, 'Pressable');
  assert.equal(buttons.filter((p) => p.props.accessibilityRole === 'radio').length, 2);
  buttons.find((p) => p.props.accessibilityLabel?.startsWith('Agreement details')).props.onPress();
  buttons.find((p) => p.props.accessibilityLabel?.startsWith('Statement history')).props.onPress();
  assert.deepEqual(opened, [8, 8]);
});
test('empty finance account and zero-limit card have explicit states rather than fake values', () => {
  const { tree } = setup('LoansView', 'light', { 'loan-workspace-car': { accounts: [] } }, { loansPanel: 'car' });
  assert.equal(all(tree, 'LoadBoundary')[0].props.empty, true);
  const emptyCredit = { ...credit, creditCards: [card('capitec', 0, 0, '1111', 0)], combinedCreditLimit: 0, totalOwed: 0, availableCredit: 0 };
  const creditTree = setup('LoanCreditCardsView', 'light', { 'loan-credit-cards': emptyCredit }).tree;
  assert.ok(copy(creditTree).includes('Utilisation unavailable'));
});
test('credit detail keeps provider logo, card number and utilisation explanation', () => {
  const key = JSON.stringify([cards[0].provider, cards[0].maskedAccountNumber, cards[0].accountName]);
  const detailTree = setup('LoanCreditCardsView', 'dark', { 'loan-credit-cards': credit }, { 0: key }).tree;
  const detail = all(detailTree, 'BottomSheet')[0];
  assert.equal(all(detail, 'BankProviderIcon')[0].props.provider, cards[0].provider);
  assert.deepEqual(copy(detail).slice(0, 4), ['Provider', cards[0].providerName, 'Card', '•••• 0001']);
  const helpTree = setup('LoanCreditCardsView', 'dark', { 'loan-credit-cards': credit }, { 1: true }).tree;
  assert.ok(copy(all(helpTree, 'BottomSheet')[0]).includes('These bands describe utilisation, not a credit score.'));
});
