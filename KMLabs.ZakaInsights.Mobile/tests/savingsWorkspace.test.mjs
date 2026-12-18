import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { savingsAccountKey, savingsProviderFor } from '../src/features/savings/viewmodels/savingsBalances.ts';

const jsx = (type, props) => ({ type, props });
const path = '../src/features/savings/presentation/';
const read = (name) => readFileSync(new URL(path + name, import.meta.url), 'utf8');
const compile = (name, modules) => {
  const js = ts.transpileModule(read(name), { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText;
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((name) => {
    if (name.endsWith('/useWorkspacePosition')) return { useWorkspacePosition: (_, initial) => modules.react.useState(initial) };
    assert.ok(name in modules, name);
    return modules[name];
  }, module, module.exports);
  return module.exports;
};
const capitec = { provider: 'Capitec', accountNumber: '001', accountName: 'Reserve', displayName: 'Emergency savings' };
const discovery = { provider: 'Discovery', accountNumber: '001', accountName: 'Holiday', displayName: 'Holiday savings' };

test('Savings tabs change content in place, share the account scope and keep goal drilldowns on the stack', () => {
  const states = [], navigated = [];
  let cursor = 0;
  const nav = { navigate: (...args) => navigated.push(args) };
  const { SavingsNavigator } = compile('SavingsNavigator.tsx', {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    react: { useMemo: (fn) => fn(), useEffect: () => {}, useState: (initial) => {
      const i = cursor++;
      if (states.length <= i) states[i] = initial;
      return [states[i], (value) => { states[i] = value; }];
    } },
    '@react-navigation/native-stack': { createNativeStackNavigator: () => ({ Navigator: 'Navigator', Screen: 'Screen' }) },
    '../../../shared/components/PanelTabs': { PanelTabs: 'PanelTabs' },
    '../../../shared/motion/useReducedMotion': { useReducedMotion: () => false },
    '../../../shared/motion/pageTransitionOptions': { pageTransitionOptions: () => ({}) },
    '../../../shared/http/apiHttpClientFactory': { createAuthenticatedApiHttpClient: () => ({}) },
    '../services/SavingsApiClient': { SavingsApiClient: function Client() {} },
    '../viewmodels/useSavingsAccounts': { useSavingsAccounts: () => ({ data: [capitec, discovery] }) },
    '../viewmodels/savingsBalances': { savingsAccountKey },
    './SavingsBalanceBreakdownView': { SavingsBalanceBreakdownView: 'Breakdown' },
    './SavingsGoalForm': { SavingsGoalForm: 'GoalForm' },
    './SavingsGoalsView': { SavingsGoalDetailView: 'GoalDetail', SavingsGoalsView: 'Goals' },
    './SavingsContributionsView': { SavingsContributionsView: 'Contributions' },
    './SavingsView': { SavingsView: 'Overview' },
  });
  const tree = SavingsNavigator({ session: { accessToken: 'test' }, onBack: () => {}, onOpenUploads: () => {} });
  assert.deepEqual(tree.props.children.map((route) => route.props.name), ['Current', 'GoalForm', 'GoalDetail']);
  const workspace = tree.props.children[0].props.children({ navigation: nav });
  const draw = () => { cursor = 0; return workspace.type(workspace.props); };
  const overview = draw();
  assert.equal(overview.type, 'Overview');
  assert.deepEqual(overview.props.workspaceTabs.props.options.map((opt) => opt.label),
    ['Overview', 'Contributions', 'Savings goals', 'Balance breakdown']);
  overview.props.onSelect(savingsAccountKey(discovery));
  overview.props.workspaceTabs.props.onChange('contributions');
  const contributions = draw();
  assert.equal(contributions.type, 'Contributions');
  assert.equal(contributions.props.accountKey, savingsAccountKey(discovery));
  contributions.props.onAccountChange(savingsAccountKey(capitec));
  contributions.props.workspaceTabs.props.onChange('goals');
  const goals = draw();
  assert.equal(goals.type, 'Goals');
  assert.equal(goals.props.accountKey, savingsAccountKey(capitec));
  assert.deepEqual(navigated, []);
  goals.props.onOpen(9, goals.props.accountKey);
  assert.deepEqual(navigated, [['GoalDetail', { id: 9, accountKey: savingsAccountKey(capitec) }]]);
  assert.equal(draw().type, 'Goals');
  goals.props.workspaceTabs.props.onChange('breakdown');
  const breakdown = draw();
  assert.equal(breakdown.type, 'Breakdown');
  breakdown.props.onChooseAccount();
  assert.equal(draw().props.selectedKey, savingsAccountKey(capitec));
});

test('Savings balance hero owns its scope selector and provider icons follow identified accounts', () => {
  const overview = read('SavingsView.tsx');
  assert.match(overview, /<SavingsBalancePanel[\s\S]*accountSelector=\{<SavingsAccountTrigger compact account=\{selected\}/);
  assert.ok(overview.indexOf('{workspaceTabs}') < overview.indexOf('>Savings accounts</Text>'));
  assert.doesNotMatch(overview, /<ActionButton/);
  for (const screen of ['SavingsAccountRow.tsx', 'SavingsBalanceBreakdownView.tsx']) {
    assert.match(read(screen), /<BankProviderIcon provider=\{account.provider\}/);
  }
  assert.match(read('SavingsAccountControls.tsx'), /provider \? <BankProviderIcon provider=\{provider\}/);
  assert.equal(savingsProviderFor([capitec, discovery], '001', 'Holiday savings'), 'Discovery');
  assert.equal(savingsProviderFor([capitec, discovery], '001', 'Savings'), undefined);
  assert.equal(savingsProviderFor([capitec], '001', ''), 'Capitec');
  assert.equal(savingsProviderFor([capitec], '', 'Reserve'), undefined);
});
