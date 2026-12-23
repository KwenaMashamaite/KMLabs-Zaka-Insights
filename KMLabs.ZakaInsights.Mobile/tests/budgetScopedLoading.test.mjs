import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

function load(file, imports) {
  const path = new URL('../src/features/budgets/' + file, import.meta.url);
  const source = readFileSync(path, 'utf8');
  const { outputText } = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS } });
  const exports = {};
  new Function('require', 'exports', outputText)((id) => {
    const name = id.split('/').at(-1);
    if (Object.hasOwn(imports, name)) return imports[name];
    throw new Error('Unexpected import: ' + id);
  }, exports);
  return exports;
}

const monthKey = (date) => date.slice(0, 7);
const monthInputDate = (date) => monthKey(date) + '-01';
const budget = (id, month) => ({ id, month, periodStartDate: month, periodEndDate: month, isFinalized: false });
const item = (id, scope) => ({ id, budgetId: scope.id, budgetMonth: scope.month, name: 'Rent' });

function harness(workspace = new Map()) {
  const slots = [];
  let cursor = 0;
  const operations = new Map();
  const react = {
    useState(initial) {
      const index = cursor++;
      slots[index] ??= { current: initial };
      return [slots[index].current, (value) => {
        slots[index].current = typeof value === 'function' ? value(slots[index].current) : value;
      }];
    },
    useRef(initial) {
      const index = cursor++;
      slots[index] ??= { current: initial };
      return slots[index];
    },
    useCallback(fn) { return fn; },
    useMemo(fn) { return fn(); },
    useEffect() {},
  };
  return {
    render(fn) { cursor = 0; return fn(); },
    operations,
    imports: {
      useWorkspacePosition: {
        useWorkspacePosition(field, initial) {
          const [value, set] = react.useState(workspace.has(field) ? workspace.get(field) : initial);
          return [value, (next) => { workspace.set(field, next); set(next); }];
        },
      },
      react, native: { useFocusEffect() {} }, errors: {},
      budgetFormatting: { monthKey, monthInputDate },
      budgetPeriodRules: { canonicalBudgetMonth: monthInputDate },
      budgetMutationRules: { canFinalizeBudget: () => true, canChangeBudgetItem: () => true },
      budgetDetailSeries: { summarizeBudgetTransactions: (transactions) => transactions },
      useLoadBoundary: {
        useLoadBoundary(key, operation, enabled = true) {
          const state = operations.get(key) ?? {};
          state.operation = operation;
          state.enabled = enabled;
          state.loadFresh = async () => {
            state.data = await state.operation(new AbortController().signal);
          };
          state.refresh = state.loadFresh;
          state.updateData = (update) => { if (state.data !== undefined) state.data = update(state.data); };
          operations.set(key, state);
          return state;
        },
      },
    },
  };
}

test('the Mobile period picker only requests its catalog once across month selection', async () => {
  const h = harness();
  const first = budget(41, '2026-07-01');
  const second = budget(41, '2026-08-01');
  const calls = [];
  const client = {
    async getBudgetPeriods() { calls.push('periods'); return [first, second]; },
    async getBudgetPeriod(id, month) { calls.push(['period', id, month]); return month === first.month ? first : second; },
    async getBudgetItems(id, month) { calls.push(['items', id, month]); return []; },
  };
  const { useBudgetsOverviewViewModel } = load('viewmodels/useBudgetsOverviewViewModel.ts', h.imports);
  const render = () => h.render(() => useBudgetsOverviewViewModel(client, '41:2026-07'));
  const initial = render();
  await initial.state.loadFresh();
  await render().selectBudget('41:2026-08');
  assert.deepEqual(calls, ['periods', ['period', 41, first.month], ['items', 41, first.month], ['period', 41, second.month], ['items', 41, second.month]]);
});

test('item summary verifies one period and item without fetching lists or transactions, and an empty result is reusable', async () => {
  const h = harness();
  const scope = budget(41, '2026-07-01');
  const record = item(71, scope);
  const calls = [];
  const client = {
    async getBudgetPeriod(id, month) { calls.push(['period', id, month]); return scope; },
    async getBudgetItem(id, periodId, month) { calls.push(['item', id, periodId, month]); return record; },
    async getBudgetItemTransactions(id) { calls.push(['transactions', id]); return []; },
  };
  const { useBudgetItemDetailsViewModel } = load('viewmodels/useBudgetItemDetailsViewModel.ts', h.imports);
  const render = (overview) => h.render(() => useBudgetItemDetailsViewModel(client, scope, record, overview));

  await render(false).state.loadFresh();
  assert.deepEqual(calls, [['period', 41, scope.month], ['item', 71, 41, scope.month]]);
  assert.equal(render(false).transactions.enabled, false);

  const tx = render(true).transactions;
  assert.equal(tx.enabled, true);
  await tx.loadFresh();
  assert.deepEqual(await tx.operation(new AbortController().signal, tx.data), []);
  assert.deepEqual(calls, [['period', 41, scope.month], ['item', 71, 41, scope.month], ['transactions', 71]]);
});

test('a Budget workspace remount loads the same selected period and shows the same panel', async () => {
  const original = new Map();
  const first = budget(41, '2026-07-01');
  const other = budget(42, '2026-08-01');
  const calls = [];
  const client = {
    async getBudgetPeriods() { calls.push('catalog'); return [first, other]; },
    async getBudgetPeriod(id, month) { calls.push(['period', id, month]); return id === first.id ? first : other; },
    async getBudgetItems(id, month) { calls.push(['items', id, month]); return []; },
  };
  const open = (checkpoint) => {
    const h = harness(checkpoint);
    const { useBudgetsOverviewViewModel } = load('viewmodels/useBudgetsOverviewViewModel.ts', h.imports);
    return () => h.render(() => useBudgetsOverviewViewModel(client, '41:2026-07'));
  };
  const initial = open(original);
  await initial().state.loadFresh();
  await initial().selectBudget('42:2026-08');
  initial().setWorkspaceView('health');
  calls.length = 0;
  const resumed = open(new Map(original));
  const restored = resumed();
  assert.equal(restored.workspaceView, 'health');
  await restored.state.loadFresh();
  assert.equal(resumed().selectedBudget.id, 42);
  assert.deepEqual(calls, ['catalog', ['period', 42, other.month], ['items', 42, other.month]]);
});

test('transaction menu dismissal and read-only focus returns keep cached rows; a write refreshes the same scope', async () => {
  const h = harness();
  const scope = budget(41, '2026-07-01');
  const record = item(71, scope);
  let rows = [{ description: 'Original', amount: 100 }];
  let calls = 0;
  const client = {
    async getBudgetPeriod() { return scope; },
    async getBudgetItem() { return record; },
    async getBudgetItemTransactions() { calls++; return rows; },
  };
  const { useBudgetItemDetailsViewModel } = load('viewmodels/useBudgetItemDetailsViewModel.ts', h.imports);
  const render = () => h.render(() => useBudgetItemDetailsViewModel(client, scope, record, true));
  await render().state.loadFresh();
  const original = render().transactions;
  await original.loadFresh();
  const signal = new AbortController().signal;
  assert.equal(await original.operation(signal, original.data), rows);
  assert.equal(calls, 1);
  render().setDetailView('transactions');
  assert.equal(render().transactions, original);
  const oldRows = original.data;
  rows = [];
  render().refreshAfterMutation();
  assert.equal(original.data, oldRows);
  await new Promise(resolve => setImmediate(resolve));
  assert.deepEqual(original.data, []);
  assert.equal(calls, 2);
  assert.equal(render().detailView, 'transactions');
  assert.equal(render().transactions, original);
});
