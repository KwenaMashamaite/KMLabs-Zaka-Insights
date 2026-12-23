import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { CommonActions, StackActions, StackRouter } from '@react-navigation/routers';

const file = (name) => readFileSync(new URL('../src/features/transactions/' + name, import.meta.url), 'utf8');
const js = ts.transpileModule(file('viewmodels/useTransactionActionSheet.ts'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS },
}).outputText;
const names = ['Ledger', 'CategoryBreakdown', 'GroupingCategory', 'BudgetItemDetail', 'Split', 'EditDescription', 'EditName',
  'ChangeCategory', 'OverrideHistory', 'Details'];
const router = StackRouter({ initialRouteName: 'Ledger' });
const options = { routeNames: names, routeParamList: {}, routeGetIdList: {} };
const row = { id: 19, provider: 'Capitec' };

function harness(origin, resumeMenu = false) {
  let nav = router.getInitialState(options);
  if (origin !== 'Ledger') nav = router.getStateForAction(nav, CommonActions.navigate(origin), options);
  const active = () => nav.routes[nav.index].name;
  const states = [];
  const refs = [];
  let stateIndex;
  let refIndex;
  let wasFocused = false;
  const module = { exports: {} };
  const modules = {
    '../../../application/navigation/useWorkspacePosition': {
      useWorkspacePosition: (_, initial) => modules.react.useState(resumeMenu ? String(row.id) : initial),
    },
    react: {
      useState(initial) {
        const index = stateIndex++;
        if (!(index in states)) states[index] = initial;
        return [states[index], (value) => { states[index] = value; }];
      },
      useRef(initial) { const index = refIndex++; return refs[index] ??= { current: initial }; },
      useCallback(fn) { return fn; },
      useEffect() {},
    },
    '@react-navigation/native': {
      useIsFocused: () => active() === origin,
      useFocusEffect(fn) {
        const focused = active() === origin;
        if (focused && !wasFocused) fn();
        wasFocused = focused;
      },
    },
    'react-native': { AccessibilityInfo: {}, findNodeHandle: () => null },
    './transactionLedgerPresentation': { ledgerRowKey: (item) => String(item.id) },
  };
  new Function('require', 'module', 'exports', js)((id) => {
    assert.ok(id in modules, id);
    return modules[id];
  }, module, module.exports);
  return {
    render() {
      stateIndex = refIndex = 0;
      const read = () => { stateIndex = refIndex = 0; return module.exports.useTransactionActionSheet(resumeMenu ? [row] : []); };
      read();
      return read();
    },
    navigate(name) { nav = router.getStateForAction(nav, CommonActions.navigate(name), options); },
    push(name) { nav = router.getStateForAction(nav, StackActions.push(name), options); },
    back() { nav = router.getStateForAction(nav, CommonActions.goBack(), options); },
    active,
  };
}

test('Back returns to the same transaction actions menu from all routed actions and list entry points', () => {
  for (const origin of names.slice(0, 4)) {
    const h = harness(origin);
    h.render().open(row);
    for (const destination of names.slice(4)) {
      const sheet = h.render();
      assert.equal(sheet.visible, true);
      assert.equal(sheet.transaction, row);
      sheet.launch(() => h.navigate(destination));
      sheet.launch(() => assert.fail('A second tap should not open another route'));
      assert.equal(h.active(), destination);
      assert.equal(h.render().visible, false);
      assert.equal(h.render().transaction, row);
      h.back();
      assert.equal(h.active(), origin);
      assert.equal(h.render().visible, true);
      assert.equal(h.render().transaction, row);
    }
  }
});

test('a completed write closes the suspended menu before the action route returns', () => {
  const h = harness('Ledger');
  h.render().open(row);
  h.render().launch(() => h.navigate('EditDescription'));
  const action = h.render();
  assert.equal(action.visible, false);
  action.finishAction();
  h.back();
  assert.equal(h.render().transaction, null);
});

test('the same mounted sheet handles the return and existing save notifications across list views', () => {
  for (const name of ['TransactionsLedgerView', 'CategoryBreakdownView', 'GroupingCategoryDetailView']) {
    const owner = file(`presentation/screens/${name}.tsx`);
    assert.match(owner, /transaction=\{(?:sheet|actionSheet)\.transaction\} visible=\{(?:sheet|actionSheet)\.visible\}/);
    assert.match(owner, /onNavigate=\{\(route, transaction, split\) => (?:sheet|actionSheet)\.launch\(/);
    assert.match(owner, /useTransactionChangeListener\(routeKey,[\s\S]+?refreshAfterWrite\)/);
  }
  const menu = file('presentation/components/TransactionActionSheet.tsx');
  assert.match(menu, /const \[selected, setSelected\] = useState\(transaction\)/);
  assert.match(menu, /if \(!visible\) return null/);
  assert.match(menu, /onNavigate\(destination\.route, destination\.transaction/);
});


test('after a remount the saved menu resolves its row from the reloaded ledger', () => {
  const resumed = harness('Ledger', true);
  assert.deepEqual(resumed.render().transaction, row);
  resumed.render().close(false);
  assert.equal(resumed.render().transaction, null);
});

test('Budget action saves pop the pushed editor to the exact budget item and close its menu', () => {
  for (const destination of ['ChangeCategory', 'EditDescription', 'EditName', 'Split']) {
    const h = harness('BudgetItemDetail');
    h.render().open(row);
    h.render().launch(() => h.push(destination));
    assert.equal(h.active(), destination);
    h.render().finishAction();
    h.back();
    assert.equal(h.active(), 'BudgetItemDetail');
    assert.equal(h.render().transaction, null);
  }
});
