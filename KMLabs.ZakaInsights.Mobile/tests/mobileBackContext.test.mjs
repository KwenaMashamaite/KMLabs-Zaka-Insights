import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { backFromRecord } from '../src/application/navigation/workspaceBack.ts';
import { settingsBackTarget } from '../src/features/settings/viewmodels/settingsBack.ts';

const read = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
const load = (path, imports) => {
  const js = ts.transpileModule(read(path), { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((id) => {
    assert.ok(Object.hasOwn(imports, id), id);
    return imports[id];
  }, module, module.exports);
  return module.exports;
};

test('Settings returns from explicit drill-ins and search results rather than leaving the workspace', () => {
  const generation = { selection: { panel: 'reports', child: 'reportGeneration' }, query: '' };
  const search = { selection: { panel: 'general', child: 'appearance' }, query: 'budget' };
  assert.deepEqual(settingsBackTarget('', [search, generation]), { kind: 'restore', parent: generation });
  assert.deepEqual(settingsBackTarget('', [search]), { kind: 'restore', parent: search });
  assert.deepEqual(settingsBackTarget('budget', [search]), { kind: 'clearSearch' });
  assert.deepEqual(settingsBackTarget('', []), { kind: 'workspace' });

  const settings = read('features/settings/presentation/SettingsWorkspace.tsx');
  assert.match(settings, /onSelect=\{\(\{ destination \}\) => openChild\(settingsPanelFor\(destination\)\)\}/);
  assert.match(settings, /openChild\(\{ panel: 'reports', child: 'reportSections' \}\)/);
  assert.match(settings, /const choosePeer[\s\S]+setBackTrail\(\[\]\)/);
  assert.match(settings, /useFocusedBack\(blocked \|\| backTarget.kind !== 'workspace' \? goBack : undefined\)/);
});

test('Android Back consumes a local step only while its screen is focused', () => {
  let focus, registered, calls = 0, removed = 0;
  const { useFocusedBack } = load('shared/navigation/useFocusedBack.ts', {
    '@react-navigation/native': { useFocusEffect: (callback) => { focus = callback; } },
    react: { useCallback: (callback) => callback },
    'react-native': { BackHandler: { addEventListener: (event, callback) => {
      assert.equal(event, 'hardwareBackPress');
      registered = callback;
      return { remove: () => { registered = undefined; removed++; } };
    } } },
  });
  useFocusedBack(() => calls++);
  assert.equal(registered, undefined);
  const blur = focus();
  assert.equal(registered(), true);
  assert.equal(calls, 1);
  blur();
  assert.equal(registered, undefined);
  assert.equal(removed, 1);
  useFocusedBack();
  assert.equal(focus(), undefined);
});

test('Split line Back closes its in-screen editor, and Budget form Back remains focus scoped', () => {
  const split = read('features/transactions/presentation/screens/SplitTransactionView.tsx');
  assert.match(split, /if \(inFlight.current\) return;\s+if \(currentLine && !direct\) \{\s+addPending.current = false;\s+setAdding\(false\);\s+setEditing\(null\);\s+\}\s+else navigation.goBack\(\)/);
  assert.match(split, /useFocusedBack\(currentLine && !direct \? goBack : undefined\)/);
  assert.doesNotMatch(split, /onCancel=\{goBack\}/);
  assert.match(split, /event.preventDefault\(\)/);
  const budget = read('features/budgets/presentation/BudgetItemFormView.tsx');
  assert.match(budget, /useFocusedBack\(section !== 'item' \? goBack : undefined\)/);
  assert.match(budget, /setSection\('classification'\)/);
});

test('ordinary Back pops once; a cross-workspace record returns to its existing source tab', () => {
  const actions = [];
  const pop = () => actions.push('pop');
  const jump = (tab) => actions.push(tab);
  backFromRecord(undefined, true, pop, jump);
  assert.deepEqual(actions.splice(0), ['pop']);
  backFromRecord('Chat', true, pop, jump);
  assert.deepEqual(actions.splice(0), ['pop', 'Chat']);
  backFromRecord('More', false, pop, jump);
  assert.deepEqual(actions.splice(0), ['More']);
  backFromRecord('More', true, pop);
  assert.deepEqual(actions, ['pop']);
});

test('cross-workspace record header and Android Back share the same action and respect busy guards', () => {
  const actions = [];
  let hardwareBack;
  const { useRecordBack } = load('application/navigation/useRecordBack.ts', {
    '@react-navigation/native': { TabActions: { jumpTo: (name) => ({ type: 'JUMP_TO', payload: { name } }) } },
    react: { useCallback: (callback) => callback },
    '../../shared/navigation/useFocusedBack': { useFocusedBack: (back) => { hardwareBack = back; } },
    './workspaceBack': { backFromRecord },
  });
  const navigation = {
    goBack: () => actions.push('pop'),
    getState: () => ({ index: 1 }),
    getParent: () => ({ getState: () => ({ routeNames: ['Chat', 'More', 'Transactions'] }),
      dispatch: (action) => actions.push(action.payload.name) }),
  };
  const visibleBack = useRecordBack(navigation, 'Chat');
  assert.equal(visibleBack, hardwareBack);
  visibleBack();
  assert.deepEqual(actions.splice(0), ['pop', 'Chat']);
  useRecordBack(navigation, 'More', true);
  hardwareBack();
  assert.deepEqual(actions, []);
  const ordinaryBack = useRecordBack(navigation);
  assert.equal(hardwareBack, undefined);
  ordinaryBack();
  assert.deepEqual(actions, ['pop']);

  const chat = read('features/chat/presentation/ChatNavigator.tsx');
  assert.match(chat, /screen: 'Details', params: \{ transaction: exact, returnTab: 'Chat' \}, initial: false/);
  assert.match(chat, /screen: 'BudgetItemDetail', params: \{ budget: exact, budgetItem, returnTab: 'Chat' \}, initial: false/);
  const more = read('features/more/presentation/MoreNavigator.tsx');
  assert.match(more, /screen: 'Details', params: \{ transaction, returnTab: 'More' \}, initial: false/);
  assert.match(more, /screen: 'BudgetItemDetail', params: \{ budget, budgetItem: item, returnTab: 'More' \}, initial: false/);
  assert.match(more, /screen: 'Overview',\s+params: \{ linkedBudgetKey: getBudgetKey\(budget\), linkedBudgetRequestId: \+\+budgetPeriodRequest.current \}, initial: false, pop: true/);
  assert.doesNotMatch(read('features/budgets/presentation/BudgetNavigator.tsx'), /ManagedBudgetItems/);
});
