import assert from 'node:assert/strict';
import test from 'node:test';
import { CommonActions, StackActions, StackRouter, TabRouter } from '@react-navigation/routers';
import { getFocusedTabKey } from '../src/application/navigation/mainTabSelection.ts';

const tabNames = ['Home', 'Transactions', 'Budgets', 'Savings', 'More'];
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

  tabState = tabs.getStateForAction(tabState, CommonActions.navigate('Savings'), tabOptions);
  assert.equal(getFocusedTabKey(tabState), tabState.routes.find((route) => route.name === 'Savings').key);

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
  assert.match(src, /accessibilityRole="tab"\s+accessibilityState=\{\{ selected: isFocused \}\}/);
  assert.match(src, /styles\.indicator, isFocused && styles\.activeIndicator/);
  assert.match(src, /indicator: \{ width: 24, height: 3, borderRadius: radius\.round \}/);
  assert.match(src, /activeIndicator: \{ backgroundColor: colors\.tabSelectedIcon \}/);
  assert.doesNotMatch(src, /isFocused && styles\.selectedIcon/);
});
