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

function renderBudgetPeriodForm(hasRecurringBudgetGap = false) {
  const { BudgetPeriodFormView } = load('../src/features/budgets/presentation/BudgetPeriodFormView.tsx', {
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (v) => v } },
    '@react-navigation/native': { usePreventRemove() {} },
    react: { useState: (value) => [value, () => {}], useEffect() {} },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) }, layoutTokens: { spacing: {}, typography: {} },
    budgetFormatting: { formatLongMonth: () => 'June 2028' },
    budgetPeriodRules: periodRules,
    useBudgetPeriodViewModel: { useBudgetPeriodViewModel: () => ({
      fromMonth: '2028-06-01', amount: '', payDay: '', validation: {},
      proposal: { data: { salaryIncome: 0, hasRecurringBudgetGap }, activity: 'idle' },
    }) },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
  });
  const tree = BudgetPeriodFormView({ budgets: [], client: {}, navigation: {} });
  const all = (node) => Array.isArray(node) ? node.flatMap(all) : !node?.props ? [] : [node, ...all(node.props.children)];
  return all(tree);
}

test('a gap warning explains the consequence before confirmation', () => {
  const warning = ({ type, props }) => type === 'FeedbackNotice' && props.title === 'Recurring items won’t carry over';
  assert.equal(renderBudgetPeriodForm(false).some(warning), false);
  const notice = renderBudgetPeriodForm(true).find(warning);
  assert.equal(notice?.props.tone, 'warning');
  assert.match(notice?.props.message ?? '', /still create this budget/);
});

test('the Mobile form shows the amount entry when a proposal has no salary suggestion', () => {
  const all = renderBudgetPeriodForm();
  assert.ok(all.some(({ type, props }) => type === 'TextField' && props.label === 'Budget amount' && props.value === '' && props.editable));
  assert.ok(all.some(({ type, props }) => type === 'Text' && /Enter the amount/.test(props.children)));
  assert.ok(!all.some(({ type, props }) => type === 'FeedbackNotice' && /payslip/.test(props.title)));
});
