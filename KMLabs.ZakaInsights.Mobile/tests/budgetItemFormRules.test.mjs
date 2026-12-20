import assert from 'node:assert/strict';
import test from 'node:test';
import { applyComponentTreatment, groupMatchingRules, isBudgetRuleValid, resolveBudgetAmount, validateItemDates } from '../src/features/budgets/viewmodels/budgetItemFormRules.ts';

test('amount mode and percentages resolve against the available slice without accepting invalid numbers', () => {
  assert.equal(resolveBudgetAmount('amount', '350.25', '17.5', 1000), 350.25);
  assert.equal(resolveBudgetAmount('percentage', '350.25', '17.5', 1000), 175);
  assert.equal(resolveBudgetAmount('percentage', '350.25', '100', 1000), 1000);
  assert.equal(resolveBudgetAmount('amount', '350,25', '', 1000), 350.25);
  assert.equal(resolveBudgetAmount('percentage', '', '17,5', 1000), 175);
  for (const value of ['101', 'Infinity', 'NaN', '-1', '0', '']) {
    assert.equal(resolveBudgetAmount('percentage', '350.25', value, 1000), 0);
  }
});

test('date choices support a period crossing months and reject missing, reversed, invalid and out-of-period values', () => {
  const validate = (from, to) => validateItemDates(from, to, '2027-01-25T00:00:00Z', '2027-02-24T00:00:00Z');
  assert.equal(validate('2027-01-25', '2027-02-24'), undefined);
  assert.match(validate('2027-02-01', '2027-01-31'), /start date/i);
  assert.match(validate('2027-02-30', '2027-02-30'), /valid/);
  assert.match(validate('2027-01-24', '2027-02-24'), /inside/);
});

test('include, exclude and neither never send the same component in both arrays', () => {
  assert.deepEqual(applyComponentTreatment(4, 'exclude', [2, 4], [3]), { included: [2], excluded: [3, 4] });
  assert.deepEqual(applyComponentTreatment(4, 'include', [2], [3, 4]), { included: [2, 4], excluded: [3] });
  assert.deepEqual(applyComponentTreatment(4, 'neither', [2], [3, 4]), { included: [2], excluded: [3] });
});

test('an exact rule accepts an imported description only in the current scope', () => {
  const options = ['COFFEE SHOP'];
  assert.equal(isBudgetRuleValid(['Discovery'], '', 'COFFEE SHOP', 1, options), true);
  assert.equal(isBudgetRuleValid(['Discovery'], 'Groceries', 'UNKNOWN', 1, options), false);
  assert.equal(isBudgetRuleValid(['Discovery'], 'Groceries', '', null, options), true);
  assert.equal(isBudgetRuleValid(['Discovery'], '', 'COFFEE', 2, options), true);
  assert.equal(isBudgetRuleValid(['Discovery'], '', 'COFFEE', null, options), false);
  assert.equal(isBudgetRuleValid([], 'Groceries', '', null, options), false);
});

test('one matching rule may display multiple banks without conflating different criteria', () => {
  const rule = { name: 'Coffee', category: 'Food', descriptionMatchType: 2, descriptionValue: 'COFFEE' };
  const groups = groupMatchingRules([
    { ...rule, provider: 'Capitec' }, { ...rule, provider: 'Discovery' },
    { ...rule, provider: 'Discovery', descriptionMatchType: 1 },
  ]);
  assert.deepEqual(groups.map(({ indexes, providers }) => ({ indexes, providers })), [
    { indexes: [0, 1], providers: ['Capitec', 'Discovery'] }, { indexes: [2], providers: ['Discovery'] },
  ]);
});
