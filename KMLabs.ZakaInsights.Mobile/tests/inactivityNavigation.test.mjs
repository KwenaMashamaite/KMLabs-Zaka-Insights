import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import './support/typescript.mjs';

const { InactivityNavigation } = await import('../src/application/navigation/InactivityNavigation.ts');
const { SessionRenewal } = await import('../src/features/auth/services/SessionRenewal.ts');

const signedIn = {
  index: 0,
  routes: [{ name: 'Main', state: {
    index: 1,
    routes: [{ name: 'Home' }, { name: 'Budgets', state: {
      index: 1,
      routes: [{ name: 'Overview' }, { name: 'BudgetItemDetail', params: { itemId: 42 } }],
    } }],
  } }],
};

test('inactivity captures the current nested destination and its Back path before authentication is removed', () => {
  const navigation = new InactivityNavigation();
  let now = Date.parse('2026-12-18T00:00:00Z');
  const profile = { id: 'owner', name: 'A', surname: 'B', email: 'owner@example.invalid', emailVerified: true };
  const session = { profile, accessToken: 'bearer', expiresAt: new Date(now + 120_000).toISOString(), lastInteractionAt: now };
  const renewal = new SessionRenewal({
    refresh: async () => { throw new Error('Unexpected refresh'); },
    save: async () => {},
    now: () => now,
    onExpired: (reason, active) => navigation.capture(reason, active.profile.id, signedIn),
  });
  renewal.setInactivityTimeout(30);
  renewal.replace(session);

  now += 30_000;
  assert.equal(renewal.enforceDeadline(), 'inactivity');
  assert.equal(renewal.current(), null);
  assert.equal(navigation.forAccount(undefined), undefined);
  const restored = navigation.forAccount(profile.id);
  assert.deepEqual(restored, signedIn);
  const budgetStack = restored.routes[0].state.routes[1].state;
  assert.equal(budgetStack.routes[budgetStack.index].params.itemId, 42);
  assert.equal(budgetStack.routes[budgetStack.index - 1].name, 'Overview');
  navigation.clear();
  assert.equal(navigation.forAccount(profile.id), undefined);
});

test('another account and non-inactivity sign-outs cannot restore protected navigation', () => {
  const navigation = new InactivityNavigation();
  assert.equal(navigation.forAccount('owner'), undefined);
  navigation.capture('inactivity', 'owner', signedIn);
  assert.equal(navigation.forAccount('other'), undefined);
  navigation.clear(); // The newly authenticated navigator has mounted.
  assert.equal(navigation.forAccount('owner'), undefined);
  navigation.capture('inactivity', 'owner', signedIn);
  navigation.capture('sessionEnded', 'owner', signedIn);
  assert.equal(navigation.forAccount('owner'), undefined);
});

test('a timeout without a mounted protected destination falls back to Home', () => {
  const navigation = new InactivityNavigation();
  navigation.capture('inactivity', 'owner', { index: 0, routes: [{ name: 'Auth' }] });
  assert.equal(navigation.forAccount('owner'), undefined);
  navigation.capture('inactivity', 'owner', undefined);
  assert.equal(navigation.forAccount('owner'), undefined);
});

test('the root navigator restores only at the authenticated mount and consumes the destination when ready', async () => {
  const root = await readFile(new URL('../src/application/navigation/RootNavigator.tsx', import.meta.url), 'utf8');
  const auth = await readFile(new URL('../src/features/auth/viewmodels/useAuthSessionViewModel.ts', import.meta.url), 'utf8');
  assert.match(root, /useAuthSessionViewModel\(captureOnSessionEnd\)/);
  assert.match(root, /accountId = authSessionViewModel\.session\?\.profile\.id/);
  assert.match(root, /<NavigationContainer\s+key=\{authSessionViewModel\.isAuthenticated/);
  assert.match(root, /initialState=\{inactivityNavigation\.forAccount\(accountId\)\}/);
  assert.match(root, /onReady=\{\(\) => \{ if \(accountId !== undefined\) inactivityNavigation\.clear\(\)/);
  assert.match(auth, /onExpired: \(reason, active, pendingRotation\) => \{\s*onSessionEnded\(reason, active\.profile\.id\);/);
});

test('after timeout, rehydration keeps the exact record, its controls, and its parent Back context', async () => {
  const { CommonActions, StackActions, StackRouter, TabRouter } = await import('@react-navigation/routers');
  const { WorkspacePosition } = await import('../src/application/navigation/WorkspacePosition.ts');
  // React Navigation rehydrates initial state with new navigator keys, but retains route keys.
  const config = (...routeNames) => ({ routeNames, routeParamList: {}, routeGetIdList: {} });
  const rootConfig = config('Main');
  const tabConfig = config('Home', 'Budgets');
  const budgetConfig = config('Overview', 'BudgetItemDetail');
  const root = StackRouter({});
  const tabs = TabRouter({ initialRouteName: 'Home', backBehavior: 'none' });
  const budget = StackRouter({ initialRouteName: 'Overview' });
  const rootState = root.getInitialState(rootConfig);
  const tabState = tabs.getStateForAction(tabs.getInitialState(tabConfig), CommonActions.navigate('Budgets'), tabConfig);
  const budgetState = budget.getStateForAction(budget.getInitialState(budgetConfig),
    StackActions.push('BudgetItemDetail', { itemId: 42 }), budgetConfig);
  const overview = budgetState.routes[0].key;
  const detail = budgetState.routes[1].key;
  tabState.routes[tabState.index].state = budgetState;
  rootState.routes[0].state = tabState;

  const current = new WorkspacePosition();
  current.write(overview, 'budgetPeriod', '41:2026-07');
  current.write(overview, 'budgetPanel', 'breakdown');
  current.write(detail, 'itemPanel', 'history');
  current.write(detail, 'itemHistory', 'graph');
  current.write('already-popped', 'itemPanel', 'rules');
  const session = new InactivityNavigation();
  session.capture('inactivity', 'owner', rootState, current);
  current.write(detail, 'itemHistory', 'periods'); // A late update cannot change the saved position.
  assert.equal(session.workspaceForAccount(undefined), undefined);
  assert.equal(session.workspaceForAccount('other'), undefined);

  function partial({ key, routeNames, ...state }) {
    return { ...state, stale: true, routes: state.routes.map((route) =>
      route.state ? { ...route, state: partial(route.state) } : route) };
  }
  const saved = session.forAccount('owner');
  const resumedRoot = root.getRehydratedState(partial(saved), rootConfig);
  const resumedTabs = tabs.getRehydratedState(resumedRoot.routes[0].state, tabConfig);
  assert.equal(resumedTabs.routes[resumedTabs.index].name, 'Budgets');
  const resumedBudget = budget.getRehydratedState(resumedTabs.routes[resumedTabs.index].state, budgetConfig);
  const route = resumedBudget.routes[resumedBudget.index];
  assert.equal(route.params.itemId, 42);
  assert.equal(route.key, detail);
  const workspace = session.workspaceForAccount('owner');
  assert.equal(workspace.read(route.key, 'itemPanel').value, 'history');
  assert.equal(workspace.read(route.key, 'itemHistory').value, 'graph');
  assert.equal(workspace.read('already-popped', 'itemPanel'), undefined);
  session.clear();
  assert.equal(session.workspaceForAccount('owner'), undefined);

  const afterBack = budget.getStateForAction(resumedBudget, CommonActions.goBack(), budgetConfig);
  workspace.retainRoutes(afterBack);
  assert.equal(workspace.read(afterBack.routes[afterBack.index].key, 'budgetPeriod').value, '41:2026-07');
  assert.equal(workspace.read(overview, 'budgetPanel').value, 'breakdown');
  assert.equal(workspace.read(detail, 'itemPanel'), undefined);
});

test('workspace controls initialise from the resumed route, not from the component default', async () => {
  const { readFileSync } = await import('node:fs');
  const { default: ts } = await import('typescript');
  const { WorkspacePosition } = await import('../src/application/navigation/WorkspacePosition.ts');
  const source = readFileSync(new URL('../src/application/navigation/useWorkspacePosition.ts', import.meta.url), 'utf8');
  const { outputText } = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS } });
  let store = new WorkspacePosition();
  let routeKey = 'Settings-instance';
  let nextSlot = 0;
  let slots = [];
  const routeContext = {};
  const react = {
    createContext: () => ({}),
    useContext: (context) => context === routeContext ? { key: routeKey } : store,
    useCallback: (callback) => callback,
    useRef: (initial) => slots[nextSlot++] ?? { current: initial },
    useState(initial) {
      const i = nextSlot++;
      if (!(i in slots)) slots[i] = initial();
      return [slots[i], (change) => { slots[i] = change(slots[i]); }];
    },
  };
  const exports = {};
  new Function('require', 'exports', outputText)((name) => name === 'react'
    ? react : { NavigationRouteContext: routeContext }, exports);
  const draw = () => {
    nextSlot = 0;
    return exports.useWorkspacePosition('settingsSelection', { panel: 'general', child: 'appearance' });
  };
  const [, set] = draw();
  set({ panel: 'ai', child: 'permissions' });
  set((current) => ({ ...current, child: 'history' }));
  const nav = new InactivityNavigation();
  nav.capture('inactivity', 'owner', { index: 0, routes: [{ name: 'Main', key: 'main', state: { routes: [{ key: routeKey }] } }] }, store);
  store = nav.workspaceForAccount('owner');
  slots = []; // The screen really unmounts during sign-out.
  assert.deepEqual(draw()[0], { panel: 'ai', child: 'history' });

  routeKey = 'different-Settings-instance';
  slots = [];
  assert.deepEqual(draw()[0], { panel: 'general', child: 'appearance' });
  nav.capture('sessionEnded', 'owner', signedIn, store);
  assert.equal(nav.workspaceForAccount('owner'), undefined);
});
