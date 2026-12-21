import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as periodRules from '../src/features/budgets/viewmodels/budgetPeriodRules.ts';

const element = (type, props) => ({ type, props });
function load(path, libraries) {
  const source = readFileSync(new URL(path, import.meta.url), 'utf8');
  const output = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const exports = {};
  new Function('require', 'exports', output)((name) => {
    const key = name.split('/').at(-1);
    return libraries[name] ?? libraries[key] ?? { [key]: key };
  }, exports);
  return exports;
}

function setup(initialSalaryIncome, hasRecurringBudgetGap = false) {
  let index = 0;
  const states = [];
  const writes = [];
  let proposal = { data: { salaryIncome: initialSalaryIncome, hasRecurringBudgetGap }, activity: 'idle' };
  const client = { createBudget: async (draft) => {
    writes.push(draft);
    return [{ id: 12, month: draft.fromMonth, isCommitted: true }];
  } };
  const { useBudgetPeriodViewModel } = load('../src/features/budgets/viewmodels/useBudgetPeriodViewModel.ts', {
    react: {
      useCallback: (value) => value,
      useRef: (initial) => ({ current: initial }),
      useState: (initial) => {
        const slot = index++;
        if (!(slot in states)) states[slot] = typeof initial === 'function' ? initial() : initial;
        return [states[slot], (value) => { states[slot] = value; }];
      },
    },
    useLoadBoundary: { useLoadBoundary: () => proposal },
    budgetPeriodRules: periodRules,
  });
  return {
    render: () => { index = 0; return useBudgetPeriodViewModel(client, []); },
    setProposal: (next) => { proposal = next; },
    writes,
  };
}

test('without a payslip Mobile accepts a typed amount and sends it only after confirmation', async () => {
  const h = setup(0);
  let form = h.render();
  assert.equal(form.amount, '');
  assert.equal(form.suggestedAmount, undefined);
  assert.equal(form.canSave, false);
  form.setAmount('2000,50');
  form.setPayDay('32');
  assert.equal(h.render().canSave, false);
  form.setPayDay('25');
  form = h.render();
  assert.equal(form.canSave, true);
  assert.equal(await form.save(false), null);
  assert.deepEqual(h.writes, []);
  assert.equal((await h.render().save(true)).id, 12);
  assert.deepEqual(h.writes, [{ amount: 2000.5, payDay: 25, fromMonth: form.fromMonth, toMonth: form.fromMonth, confirmed: true }]);
});

test('a skipped budget month does not prevent creating a budget', async () => {
  const h = setup(0, true);
  const draft = h.render();
  draft.setAmount('2000');
  draft.setPayDay('25');
  const confirmed = h.render();
  assert.equal(confirmed.canSave, true);
  assert.equal((await confirmed.save(true)).id, 12);
});

test('a payslip suggests a value without locking the amount, and changing month clears the prior draft', () => {
  const h = setup(23000.75);
  let form = h.render();
  assert.equal(form.amount, '23000.75');
  form.setAmount('15000');
  assert.equal(h.render().amount, '15000');
  form.setPayDay('25');
  form.setFromMonth('2028-06-01');
  h.setProposal({ data: { salaryIncome: 0 }, activity: 'idle' });
  form = h.render();
  assert.equal(form.amount, '');
  assert.equal(form.payDay, '25');
  assert.equal(form.canSave, false);
});

test('a failed proposal is not silently treated as a missing payslip', async () => {
  const h = setup(0);
  h.setProposal({ data: undefined, failure: { kind: 'offline' }, activity: 'idle' });
  const form = h.render();
  form.setAmount('2000');
  form.setPayDay('25');
  assert.equal(h.render().canSave, false);
  assert.equal(await h.render().save(true), null);
  assert.deepEqual(h.writes, []);
});

function setupBudgetPeriodForm({ hasRecurringBudgetGap = false, salaryIncome = 0, failure } = {}) {
  const states = [];
  let index = 0;
  let fromMonth = '2027-01-01';
  let amount = salaryIncome > 0 ? String(salaryIncome) : '';
  let payDay = '';
  const { BudgetPeriodFormView } = load('../src/features/budgets/presentation/BudgetPeriodFormView.tsx', {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', Keyboard: { dismiss() {} }, StyleSheet: { create: (v) => v } },
    '@react-navigation/native': { usePreventRemove() {} },
    react: {
      useState: (initial) => {
        const slot = index++;
        if (!(slot in states)) states[slot] = initial;
        return [states[slot], (next) => { states[slot] = next; }];
      },
      useEffect() {},
    },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) }, layoutTokens: { spacing: {}, typography: {} },
    budgetFormatting: { formatLongMonth: (month) => month, formatCurrency: (amount) => String(amount) },
    budgetPeriodRules: periodRules,
    useBudgetPeriodViewModel: { useBudgetPeriodViewModel: () => ({
      fromMonth, amount, payDay, validation: {}, suggestedAmount: salaryIncome > 0 ? salaryIncome : undefined,
      setAmount: (next) => { amount = next; }, setPayDay: (next) => { payDay = next; },
      setFromMonth: (next) => { fromMonth = next; amount = ''; },
      canSave: !!amount && !!payDay && !failure,
      proposal: { data: failure ? undefined : { salaryIncome, hasRecurringBudgetGap }, failure, activity: 'idle' },
    }) },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    LoadBoundary: { LoadBoundary: ({ empty, emptyTitle, emptyMessage, state, children }) =>
      state.failure ? element('ErrorState', { error: state.failure })
        : empty ? element('EmptyState', { title: emptyTitle, message: emptyMessage }) : children },
  });
  const all = (node) => {
    if (Array.isArray(node)) return node.flatMap(all);
    if (!node?.props) return [];
    if (typeof node.type === 'function') return all(node.type(node.props));
    if (node.type === 'ConfirmationSheet' && !node.props.visible) return [node];
    return [node, ...all(node.props.children), ...all(node.props.footer)];
  };
  return () => {
    index = 0;
    const tree = BudgetPeriodFormView({ budgets: [], client: {}, navigation: {} });
    return all(tree);
  };
}

const getContinue = (nodes) => nodes.find(({ type, props }) => type === 'ActionButton' && props.label === 'Continue')?.props;
const hasAmount = (nodes) => nodes.some(({ type, props }) => type === 'TextField' && props.label === 'Budget amount');

test('missing payslip explains take-home pay and Continue reveals manual amount entry', () => {
  const render = setupBudgetPeriodForm();
  const first = render();
  const notice = first.find(({ type }) => type === 'EmptyState')?.props;
  assert.equal(notice?.title, 'Check the details');
  assert.match(notice?.message ?? '', /No payslip was found for December 2026/);
  assert.match(notice?.message ?? '', /take-home pay/);
  assert.equal(hasAmount(first), false);
  assert.equal(getContinue(first).disabled, false);
  getContinue(first).onPress();
  const second = render();
  assert.equal(hasAmount(second), true);
  assert.equal(second.find(({ type }) => type === 'EmptyState'), undefined);
  assert.equal(getContinue(second).disabled, true);
  second.find(({ type, props }) => type === 'SelectField' && props.label === 'Budget month').props.onPress();
  render().find(({ type }) => type === 'BudgetMonthPicker').props.onSelect('2026-11-01');
  assert.equal(hasAmount(render()), false);
  assert.match(render().find(({ type }) => type === 'EmptyState').props.message, /October 2026/);
});

test('a payslip suggestion opens the amount form directly and errors cannot be continued', () => {
  const suggested = setupBudgetPeriodForm({ salaryIncome: 20000 })();
  assert.equal(hasAmount(suggested), true);
  assert.equal(suggested.find(({ type }) => type === 'EmptyState'), undefined);
  const failed = setupBudgetPeriodForm({ failure: { kind: 'offline' } })();
  assert.equal(hasAmount(failed), false);
  assert.ok(failed.some(({ type }) => type === 'ErrorState'));
  assert.equal(getContinue(failed).disabled, true);
});

test('a gap warning explains the consequence before confirmation', () => {
  const render = setupBudgetPeriodForm({ hasRecurringBudgetGap: true });
  getContinue(render()).onPress();
  const form = render();
  form.find(({ type, props }) => type === 'TextField' && props.label === 'Budget amount').props.onChangeText('2000');
  form.find(({ type, props }) => type === 'TextField' && props.label === 'Pay day').props.onChangeText('25');
  getContinue(render()).onPress();
  const notice = render().find(({ type, props }) => type === 'FeedbackNotice' && props.title === 'Recurring items won’t carry over');
  assert.equal(notice?.props.tone, 'warning');
  assert.match(notice?.props.message ?? '', /still create this budget/);
});
