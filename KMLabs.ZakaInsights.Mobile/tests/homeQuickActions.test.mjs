import assert from 'node:assert/strict';
import test from 'node:test';
import { CommonActions, StackActions, StackRouter, TabRouter } from '@react-navigation/routers';
import { homeProfileIdentity } from '../src/features/home/viewmodels/homeProfileIdentity.ts';
import { homeQuickActions, navigateToHomeQuickAction } from '../src/features/home/navigation/homeQuickActions.ts';

const tabOptions = {
  routeNames: ['Home', 'Chat', 'Transactions', 'Budgets', 'More'],
  routeParamList: {},
  routeGetIdList: {},
};
const moreOptions = {
  routeNames: ['Uploads', 'Salary'],
  routeParamList: {},
  routeGetIdList: {},
};

test('Home exposes five shortcuts to supported destinations', () => {
  assert.deepEqual(homeQuickActions.map(({ id, label, icon }) => [id, label, icon]), [
    ['import-statement', 'Import statement', 'upload'],
    ['view-budgets', 'View budgets', 'budgets'],
    ['view-transactions', 'View transactions', 'receipt'],
    ['view-savings', 'View savings', 'wallet'],
    ['view-accounts', 'View accounts', 'bank'],
  ]);
});

test('Import statement opens Uploads even when Salary was previously active', () => {
  const tabs = TabRouter({ initialRouteName: 'Home' });
  const more = StackRouter({ initialRouteName: 'Uploads' });
  let tabState = tabs.getInitialState(tabOptions);
  let moreState = more.getInitialState(moreOptions);
  moreState = more.getStateForAction(moreState, StackActions.push('Salary'), moreOptions);
  const calls = [];
  const navigation = {
    navigate(name, params) {
      calls.push([name, params]);
      tabState = tabs.getStateForAction(tabState, CommonActions.navigate(name, params), tabOptions);
      if (name === 'More') {
        moreState = more.getStateForAction(
          moreState, CommonActions.navigate(params.screen, undefined, { pop: params.pop }), moreOptions,
        );
      }
    },
  };

  navigateToHomeQuickAction('import-statement', navigation);
  assert.deepEqual(calls, [['More', { screen: 'Uploads', pop: true }]]);
  assert.equal(tabState.routes[tabState.index].name, 'More');
  assert.equal(moreState.routes[moreState.index].name, 'Uploads');
  assert.deepEqual(moreState.routes.map((route) => route.name), ['Uploads']);
});

test('View budgets opens the Budgets tab and retains its existing nested state', () => {
  const tabs = TabRouter({ initialRouteName: 'Home' });
  const budgets = StackRouter({ initialRouteName: 'Overview' });
  const budgetOptions = {
    routeNames: ['Overview', 'BudgetItemDetail'], routeParamList: {}, routeGetIdList: {},
  };
  let budgetState = budgets.getInitialState(budgetOptions);
  budgetState = budgets.getStateForAction(
    budgetState, StackActions.push('BudgetItemDetail', { id: 42 }), budgetOptions,
  );
  let tabState = tabs.getInitialState(tabOptions);
  tabState = {
    ...tabState,
    routes: tabState.routes.map((route) => route.name === 'Budgets' ? { ...route, state: budgetState } : route),
  };
  const calls = [];
  const navigation = {
    navigate(name, params) {
      calls.push([name, params]);
      tabState = tabs.getStateForAction(tabState, CommonActions.navigate(name, params), tabOptions);
    },
  };

  navigateToHomeQuickAction('view-budgets', navigation);
  assert.deepEqual(calls, [['Budgets', undefined]]);
  const selected = tabState.routes[tabState.index];
  assert.equal(selected.name, 'Budgets');
  assert.equal(selected.state.routes[selected.state.index].name, 'BudgetItemDetail');
  assert.deepEqual(selected.state.routes[selected.state.index].params, { id: 42 });
});

test('added shortcuts target existing tabs and routes with safe back behavior', () => {
  const calls = [];
  const navigation = { navigate: (...args) => calls.push(args) };
  for (const action of ['view-transactions', 'view-savings', 'view-accounts']) {
    navigateToHomeQuickAction(action, navigation);
  }
  assert.deepEqual(calls, [
    ['Transactions', { screen: 'Ledger', pop: true }],
    ['More', { screen: 'Savings', initial: false, pop: true }],
    ['More', { screen: 'Accounts', pop: true }],
  ]);
});

test('the profile control uses the signed-in name and has an accessible fallback', () => {
  assert.deepEqual(homeProfileIdentity(' Kwena ', ' Mashamaite '), { initials: 'KM', label: 'Open profile for Kwena Mashamaite' });
  assert.equal(homeProfileIdentity('Nandi Grace Mokoena', '').initials, 'NM');
  assert.equal(homeProfileIdentity('', 'Élie').initials, 'É');
  assert.deepEqual(homeProfileIdentity('', ''), { initials: '', label: 'Open profile' });
});
