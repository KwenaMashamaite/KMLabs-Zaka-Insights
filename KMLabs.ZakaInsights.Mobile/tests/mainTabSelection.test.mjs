import assert from 'node:assert/strict';
import test from 'node:test';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { CommonActions, StackActions, StackRouter, TabRouter } from '@react-navigation/routers';
import { getFocusedTabKey } from '../src/application/navigation/mainTabSelection.ts';

const tabNames = ['Home', 'Chat', 'Transactions', 'Budgets', 'More'];
const tabOptions = { routeNames: tabNames, routeParamList: {}, routeGetIdList: {} };
const stackOptions = {
  routeNames: ['Overview', 'BudgetItemDetail'],
  routeParamList: {},
  routeGetIdList: {},
};

test('selects the parent tab while a detail route is active', () => {
  const tabs = TabRouter({ initialRouteName: 'Home' });
  const stack = StackRouter({ initialRouteName: 'Overview' });
  let tabState = tabs.getInitialState(tabOptions);
  let stackState = stack.getInitialState(stackOptions);
  stackState = stack.getStateForAction(stackState, StackActions.push('BudgetItemDetail', { id: 42 }), stackOptions);
  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('Budgets'), tabOptions);
  tabState = {
    ...tabState,
    routes: tabState.routes.map((route) => route.name === 'Budgets' ? { ...route, state: stackState } : route),
  };

  const budgetKey = tabState.routes.find((route) => route.name === 'Budgets').key;
  assert.equal(getFocusedTabKey(tabState), budgetKey);
  assert.equal(stackState.routes[stackState.index].name, 'BudgetItemDetail');

  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('Chat'), tabOptions);
  assert.equal(getFocusedTabKey(tabState), tabState.routes.find((route) => route.name === 'Chat').key);

  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('Budgets'), tabOptions);
  assert.equal(getFocusedTabKey(tabState), budgetKey);
  const restored = tabState.routes[tabState.index].state;
  assert.equal(restored.routes[restored.index].name, 'BudgetItemDetail');
  assert.deepEqual(restored.routes[restored.index].params, { id: 42 });
});

test('selects exactly one tab across all five routes including More', () => {
  const tabs = TabRouter({ initialRouteName: 'Home' });
  let state = tabs.getInitialState(tabOptions);

  for (const name of tabNames) {
    state = tabs.getStateForAction(state, CommonActions.navigate(name), tabOptions);
    const selected = state.routes.filter((route) => route.key === getFocusedTabKey(state));
    assert.deepEqual(selected.map((route) => route.name), [name]);
  }

  assert.deepEqual(state.routes.map((route) => route.name), tabNames);
});

test('does not select a tab when the navigator has no focused route', () => {
  assert.equal(getFocusedTabKey({ index: 0, routes: [] }), undefined);
});

test('one active-underline slot is rendered from the same selected state as the tab role', async () => {
  const { readFile } = await import('node:fs/promises');
  const src = await readFile(new URL('../src/application/navigation/MainTabBar.tsx', import.meta.url), 'utf8');
  const require = createRequire(import.meta.url);
  const shared = await readFile(join(dirname(require.resolve('kmlabs.components.reactnative')), 'shared/components/AppTabBar.js'), 'utf8');
  assert.match(src, /<AppTabBar variant="underline" selectedColor=\{colors\.tabSelectedIcon\}/);
  assert.match(src, /selected: isFocused/);
  assert.match(shared, /accessibilityRole: "tab"[^\n]+accessibilityState: \{ selected: !!item\.selected \}/);
  assert.match(shared, /styles\.underlineIndicator, item\.selected && \{ backgroundColor: ink \}/);
  assert.match(shared, /underlineIndicator: \{ width: 24, height: 3, borderRadius: 999 \}/);
  assert.match(shared, /underline \? styles\.underlineIcon/);
});

test('registered tabs show Chat second and keep drill-down state when switching tabs', async () => {
  const { readFile } = await import('node:fs/promises');
  const root = await readFile(new URL('../src/application/navigation/MainTabNavigator.tsx', import.meta.url), 'utf8');
  const chat = await readFile(new URL('../src/features/chat/presentation/ChatNavigator.tsx', import.meta.url), 'utf8');
  assert.deepEqual([...root.matchAll(/<Tab.Screen name="([^"]+)"/g)].map(match => match[1]), tabNames);
  assert.deepEqual([...chat.matchAll(/<Stack.Screen name="([^"]+)"/g)].map(match => match[1]),
    ['Workspace', 'ChatTransactions']);
  const tabs = TabRouter({ initialRouteName: 'Home' });
  const stack = StackRouter({ initialRouteName: 'Workspace' });
  const routeParamList = {};
  const routeGetIdList = {};
  const chatOptions = { routeNames: ['Workspace', 'ChatTransactions'], routeParamList, routeGetIdList };
  const references = [{ provider: 1, transactionId: 42, date: '2026-10-15' }];
  const chatState = stack.getStateForAction(stack.getInitialState(chatOptions),
    StackActions.push('ChatTransactions', { references }), chatOptions);
  let state = tabs.getInitialState(tabOptions);
  state = { ...state, routes: state.routes.map(route => route.name === 'Chat' ? { ...route, state: chatState } : route) };
  for (const name of ['Chat', 'More', 'Chat']) {
    state = tabs.getStateForAction(state, CommonActions.navigate(name), tabOptions);
  }
  const focused = state.routes[state.index];
  assert.equal(focused.name, 'Chat');
  assert.equal(focused.key, getFocusedTabKey(state));
  assert.deepEqual(focused.state.routes[focused.state.index].params, { references });
  const previous = stack.getStateForAction(focused.state, CommonActions.goBack(), chatOptions);
  assert.equal(previous.routes[previous.index].name, 'Workspace');
});
