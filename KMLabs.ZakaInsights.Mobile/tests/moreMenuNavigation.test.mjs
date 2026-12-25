import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { CommonActions, StackActions, StackRouter, TabRouter } from '@react-navigation/routers';
import { morePreferencesOptions, moreWorkspaceOptions } from '../src/features/more/models/moreMenuOptions.ts';
import { getActiveMoreDestination, getMoreDestinationRoute } from '../src/features/more/navigation/moreMenuNavigation.ts';

const tabOptions = {
  routeNames: ['Home', 'Savings', 'Transactions', 'Budgets', 'More'],
  routeParamList: {},
  routeGetIdList: {},
};
const stackOptions = { routeNames: ['Uploads', 'Salary', 'Insights', 'Savings', 'Reports', 'Documents', 'Accounts', 'Loans', 'Profile', 'Settings', 'SettingsSection', 'About', 'HowItWorks'], routeParamList: {}, routeGetIdList: {} };

test('highlights the actual More destination including nested salary screens', () => {
  const tabs = TabRouter({ initialRouteName: 'Home' });
  const stack = StackRouter({ initialRouteName: 'Uploads' });
  let tabState = tabs.getInitialState(tabOptions);
  let stackState = stack.getInitialState(stackOptions);
  assert.equal(getActiveMoreDestination(tabState), undefined);

  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('More'), tabOptions);
  tabState = {
    ...tabState,
    routes: tabState.routes.map((route) => route.name === 'More' ? { ...route, state: stackState } : route),
  };
  assert.equal(getActiveMoreDestination(tabState), 'uploads');

  stackState = stack.getStateForAction(stackState, StackActions.push('Salary'), stackOptions);
  tabState = {
    ...tabState,
    routes: tabState.routes.map((route) => route.name === 'More' ? { ...route, state: stackState } : route),
  };
  assert.equal(getActiveMoreDestination(tabState), 'salary');

  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('Home'), tabOptions);
  assert.equal(getActiveMoreDestination(tabState), undefined);
  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('More'), tabOptions);
  assert.equal(getActiveMoreDestination(tabState), 'salary');
});

test('uses the nested route before a stale navigation parameter', () => {
  const state = {
    index: 0,
    routes: [{ name: 'More', params: { screen: 'Uploads' }, state: { index: 1, routes: [{ name: 'Uploads' }, { name: 'Salary' }] } }],
  };
  assert.equal(getActiveMoreDestination(state), 'salary');
  assert.equal(getActiveMoreDestination({ index: 0, routes: [{ name: 'More', params: { screen: 'Salary' } }] }), 'salary');
  assert.equal(getActiveMoreDestination({ index: 0, routes: [{ name: 'More', state: { routes: [{ name: 'Unknown' }] } }] }), undefined);
});

test('only working destinations have routes and unavailable entries remain informational', () => {
  const options = [...moreWorkspaceOptions, ...morePreferencesOptions];
  assert.deepEqual(options.filter((option) => option.kind === 'destination').map((option) => [option.id, getMoreDestinationRoute(option.id)]), [
    ['salary', 'Salary'],
    ['uploads', 'Uploads'],
    ['insights', 'Insights'],
    ['savings', 'Savings'],
    ['reports', 'Reports'],
    ['documents', 'Documents'],
    ['accounts', 'Accounts'],
    ['loans', 'Loans'],
    ['profile', 'Profile'],
    ['settings', 'Settings'],
    ['about', 'About'],
  ]);
  assert.deepEqual(options.filter((option) => option.kind === 'unavailable').map((option) => option.id), [
  ]);
  assert.deepEqual(options.filter((option) => option.kind === 'action').map((option) => option.id), ['signout']);
});
test('opens all registered stack routes from the menu destinations', () => {
  const stack = StackRouter({ initialRouteName: 'Uploads' });
  let state = stack.getInitialState(stackOptions);

  for (const destination of ['salary', 'uploads', 'insights', 'savings', 'reports', 'documents', 'accounts', 'loans', 'profile', 'settings', 'about']) {
    const screen = getMoreDestinationRoute(destination);
    state = stack.getStateForAction(state, CommonActions.navigate(screen, undefined, { pop: true }), stackOptions);
    assert.equal(state.routes[state.index].name, screen);
    assert.equal(getActiveMoreDestination({
      index: 0,
      routes: [{ name: 'More', state }],
    }), destination);
  }
});

test('keeps Settings active on a section route', () => {
  assert.equal(getActiveMoreDestination({ index: 0, routes: [{ name: 'More', state: { routes: [{ name: 'SettingsSection' }] } }] }), 'settings');
});

test('Savings remains the active More destination on a linked goal or target', () => {
  const savings = StackRouter({ initialRouteName: 'Current' });
  const savingsOptions = { routeNames: ['Current', 'Goals', 'GoalDetail'], routeParamList: {}, routeGetIdList: {} };
  const child = savings.getStateForAction(savings.getInitialState(savingsOptions),
    CommonActions.navigate('GoalDetail', { id: 8, linkedTargetId: 21 }), savingsOptions);
  const state = { index: 0, routes: [{ name: 'More', state: { index: 1, routes: [
    { name: 'Uploads' }, { name: 'Savings', state: child },
  ] } }] };
  assert.equal(getActiveMoreDestination(state), 'savings');
  assert.equal(child.routes[child.index].params.linkedTargetId, 21);
  assert.equal(savings.getStateForAction(child, CommonActions.goBack(), savingsOptions).routes[0].name, 'Current');
});


test('every More and Preferences row supplies a distinct description to the shared destination row', () => {
  const options = [...moreWorkspaceOptions, ...morePreferencesOptions];
  for (const option of options) {
    assert.ok(option.description?.trim(), option.id);
    assert.notEqual(option.description.toLowerCase(), option.label.toLowerCase(), option.id);
  }
  assert.equal(new Set(options.map(({ description }) => description)).size, options.length);
  const view = readFileSync(new URL('../src/features/more/presentation/components/MoreMenu.tsx', import.meta.url), 'utf8');
  assert.match(view, /<DestinationRow[^>]*description=\{option\.description\}/);
});

test('only More navigation rows opt in to the main navigation label typography', () => {
  const view = readFileSync(new URL('../src/features/more/presentation/components/MoreMenu.tsx', import.meta.url), 'utf8');
  assert.match(view, /showPreferences \? morePreferencesOptions : moreWorkspaceOptions/);
  assert.match(view, /<DestinationRow[^>]*compact[^>]*labelVariant=\{option\.kind === 'action' \? 'default' : 'navigation'\}/);
});

test('Insights remains active on supporting transactions', () => {
  assert.equal(getActiveMoreDestination({ index: 0, routes: [{ name: 'More', state: { routes: [{ name: 'InsightsTransactions' }] } }] }), 'insights');
});

test('vehicle finance details, retained PDF and upload belong to the Loans workspace', () => {
  for (const name of ['CarFinanceAgreement', 'CarFinanceHistory', 'CarFinanceStatement', 'CarFinancePdf', 'CarFinanceUpload']) {
    assert.equal(getActiveMoreDestination({ index: 0, routes: [{ name: 'More', state: { routes: [{ name }] } }] }), 'loans');
  }
  const workspace = readFileSync(new URL('../src/features/more/navigation/moreWorkspace.ts', import.meta.url), 'utf8');
  for (const name of ['CarFinanceAgreement', 'CarFinanceHistory', 'CarFinanceStatement', 'CarFinancePdf', 'CarFinanceUpload']) {
    assert.ok(workspace.includes(name + ": 'Loans'"), name);
  }
});

test('finance statement, PDF and import back trail returns to the originating loan detail', async () => {
  const { registerHooks } = await import('node:module');
  const hooks = registerHooks({ resolve(specifier, context, next) {
    if (specifier.startsWith('.') && !/\.[a-z]+$/i.test(specifier)) return next(specifier + '.ts', context);
    return next(specifier, context);
  } });
  try {
    const { moreWorkspaceStack } = await import('../src/features/more/navigation/moreWorkspace.ts');
    const rootRouter = StackRouter({ initialRouteName: 'Uploads' });
    const router = { ...rootRouter, ...moreWorkspaceStack(rootRouter) };
    const options = { routeNames: [...stackOptions.routeNames, 'CarFinanceAgreement', 'CarFinanceHistory',
      'CarFinanceStatement', 'CarFinancePdf', 'CarFinanceUpload'], routeParamList: {}, routeGetIdList: {} };
    let state = router.getInitialState(options);
    state = router.getStateForAction(state, CommonActions.navigate('Loans'), options);
    state = router.getStateForAction(state, StackActions.push('CarFinanceHistory', { accountId: 7 }), options);
    state = router.getStateForAction(state, StackActions.push('CarFinanceStatement', { accountId: 7, statementId: 11 }), options);
    state = router.getStateForAction(state, StackActions.push('CarFinancePdf', { documentId: 4 }), options);
    assert.deepEqual(state.routes.map((r) => r.name), ['Loans', 'CarFinanceHistory', 'CarFinanceStatement', 'CarFinancePdf']);
    state = router.getStateForAction(state, CommonActions.goBack(), options);
    assert.deepEqual(state.routes.at(-1).params, { accountId: 7, statementId: 11 });
    state = router.getStateForAction(state, CommonActions.goBack(), options);
    assert.equal(state.routes.at(-1).name, 'CarFinanceHistory');
    state = router.getStateForAction(state, StackActions.push('CarFinanceUpload'), options);
    state = router.getStateForAction(state, CommonActions.goBack(), options);
    assert.deepEqual(state.routes.at(-1).params, { accountId: 7 });
    state = router.getStateForAction(state, CommonActions.goBack(), options);
    assert.deepEqual(state.routes.map((r) => r.name), ['Loans']);
  } finally { hooks.deregister(); }
});
