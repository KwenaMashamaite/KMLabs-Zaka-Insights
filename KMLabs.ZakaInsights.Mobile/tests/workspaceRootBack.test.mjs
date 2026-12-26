import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { CommonActions, StackActions, StackRouter, TabRouter } from '@react-navigation/routers';
import ts from 'typescript';
import { workspaceStack } from '../src/application/navigation/workspaceStack.ts';

const read = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
function readWorkspace(path, exportName) {
  const js = ts.transpileModule(read(path), { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
  const exports = {};
  new Function('require', 'exports', js)((id) => {
    assert.match(id, /workspaceStack$/);
    return { workspaceStack };
  }, exports);
  return exports[exportName];
}

function stack(path, exportName, initialRouteName, routeNames) {
  const base = StackRouter({ initialRouteName });
  const router = { ...base, ...readWorkspace(path, exportName)(base) };
  const config = { routeNames, routeParamList: {}, routeGetIdList: {} };
  return {
    initial: () => router.getInitialState(config),
    dispatch: (state, action) => router.getStateForAction(state, action, config),
    restore: (routes) => router.getRehydratedState({ routes }, config),
  };
}

const names = (state) => state.routes.map(({ name }) => name);
const more = stack('features/more/navigation/moreWorkspace.ts', 'moreWorkspaceStack', 'Uploads', [
  'Uploads', 'Accounts', 'AccountDetail', 'AccountStatementHistory', 'AccountStatementPdf', 'CombinedCredit', 'CreditUtilization',
  'Savings', 'Salary', 'Loans', 'Settings', 'SettingsSection', 'SettingsEditor', 'PersonalAccessTokens', 'Profile',
  'Documents', 'LibraryPdf', 'About', 'FeatureGuides', 'FeatureGuide', 'HowItWorks', 'Insights', 'InsightsScope', 'InsightsBreakdown', 'InsightsTransactions', 'Reports',
]);

test('each More main screen replaces the previous base and has no route to go back to', () => {
  let state = more.initial();
  for (const name of ['Savings', 'Accounts', 'Settings', 'Profile', 'Salary', 'Reports', 'Documents', 'Loans', 'Insights', 'About', 'Uploads']) {
    state = more.dispatch(state, CommonActions.navigate({ name, pop: true }));
    assert.deepEqual(names(state), [name]);
    assert.equal(more.dispatch(state, CommonActions.goBack()), null);
  }
});

test('Back preserves the real detail trail until Accounts, not the last workspace', () => {
  let state = more.dispatch(more.initial(), CommonActions.navigate('Accounts'));
  const accountKey = state.routes[0].key;
  for (const name of ['AccountDetail', 'AccountStatementHistory', 'AccountStatementPdf']) {
    state = more.dispatch(state, CommonActions.navigate(name, { accountNumber: 'test' }));
  }
  assert.deepEqual(names(state), ['Accounts', 'AccountDetail', 'AccountStatementHistory', 'AccountStatementPdf']);
  for (const name of ['AccountStatementHistory', 'AccountDetail', 'Accounts']) {
    state = more.dispatch(state, CommonActions.goBack());
    assert.equal(state.routes[state.index].name, name);
  }
  assert.equal(state.routes[0].key, accountKey);
  assert.equal(more.dispatch(state, CommonActions.goBack()), null);
});

test('a direct record link and restored history get the correct feature underneath', () => {
  const state = more.dispatch(more.restore([{ name: 'Savings' }]), CommonActions.navigate('LibraryPdf', { document: { id: 23 } }));
  assert.deepEqual(names(state), ['Documents', 'LibraryPdf']);
  assert.deepEqual(state.routes[1].params, { document: { id: 23 } });
  assert.deepEqual(names(more.dispatch(state, CommonActions.goBack())), ['Documents']);
  const restored = more.restore([{ name: 'Uploads' }, { name: 'Profile' }, { name: 'InsightsBreakdown' }, { name: 'InsightsScope' }]);
  assert.deepEqual(names(restored), ['Insights', 'InsightsBreakdown', 'InsightsScope']);
});

test('Salary peers have no Back trail and a petrol PDF returns to Benefits', () => {
  const salary = stack('features/salary/presentation/salaryWorkspaceStack.ts', 'salaryWorkspaceStack', 'Payslips',
    ['Payslips', 'History', 'Benefits', 'PetrolStatement', 'PetrolStatementPdf', 'PayslipDetails', 'PayslipDocument']);
  let state = salary.dispatch(salary.initial(), StackActions.popTo('History'));
  assert.deepEqual(names(state), ['History']);
  state = salary.dispatch(state, StackActions.popTo('Benefits'));
  assert.deepEqual(names(state), ['Benefits']);
  assert.equal(salary.dispatch(state, CommonActions.goBack()), null);
  for (const name of ['PetrolStatement', 'PetrolStatementPdf']) state = salary.dispatch(state, CommonActions.navigate(name));
  for (const name of ['PetrolStatement', 'Benefits']) {
    state = salary.dispatch(state, CommonActions.goBack());
    assert.equal(state.routes[state.index].name, name);
  }
});

test('main tab Android Back does not select a different tab', () => {
  const navigator = read('application/navigation/MainTabNavigator.tsx');
  const backBehavior = navigator.match(/backBehavior="(none)"/)[1];
  const tabs = TabRouter({ backBehavior });
  const config = { routeNames: ['Home', 'Chat', 'Transactions', 'Budgets', 'More'], routeParamList: {}, routeGetIdList: {} };
  let state = tabs.getInitialState(config);
  for (const name of ['Chat', 'Transactions', 'Budgets', 'More', 'Home']) {
    state = tabs.getStateForAction(state, CommonActions.navigate(name), config);
    assert.equal(state.routes[state.index].name, name);
    assert.equal(tabs.getStateForAction(state, CommonActions.goBack(), config), null);
  }
});

test('root render paths omit Back while local Settings and Savings detail paths retain it', () => {
  const moreNavigator = read('features/more/presentation/MoreNavigator.tsx');
  for (const component of ['SavingsNavigator', 'ProfileView', 'DocumentLibraryView', 'LoansView', 'AccountsPortfolioView',
    'BudgetReportSnapshotView', 'SettingsWorkspace', 'AboutView']) {
    for (const match of moreNavigator.matchAll(new RegExp('<' + component + '\\b[\\s\\S]*?/>', 'g'))) {
      assert.doesNotMatch(match[0], /onBack=/, component);
    }
  }
  assert.match(moreNavigator, /onBack=\{view === 'overview' \? undefined : navigation.goBack\}/);
  const savings = read('features/savings/presentation/SavingsNavigator.tsx');
  assert.doesNotMatch(savings.slice(0, savings.indexOf('name="GoalForm"')), /onBack=/);
  assert.match(savings, /name="GoalDetail"[\s\S]*onBack=\{navigation.goBack\}/);
  const settings = read('features/settings/presentation/SettingsWorkspace.tsx');
  assert.match(settings, /afterHeading=\{!blocked && backTarget.kind !== 'workspace' \?/);
});
