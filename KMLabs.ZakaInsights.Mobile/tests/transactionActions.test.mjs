import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { ledgerRowKey } from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';

const formattingUrl = new URL('../src/features/transactions/viewmodels/transactionFormatting.ts', import.meta.url).href;
const source = await readFile(new URL('../src/features/transactions/viewmodels/transactionActions.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'./transactionFormatting'", JSON.stringify(formattingUrl));
const { availableTransactionActions, transactionActionDestination, loadTransactionSplitLines } =
  await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

function record(id, overrides = {}) {
  return {
    id, provider: 'Bank A', accountNumber: '12345678', date: '2026-02-18T10:00:00Z',
    description: 'Purchase', originalDescription: 'Purchase', category: 'Groceries',
    originalCategory: 'Groceries', moneyIn: null, moneyOut: 120, fee: null,
    isSplitParent: false, isMatchedInternalTransfer: false, ...overrides,
  };
}

test('actions reflect split, override and amount eligibility', () => {
  assert.deepEqual(availableTransactionActions(record(1)), ['split', 'description', 'name', 'category', 'history', 'details']);
  assert.deepEqual(availableTransactionActions(record(2, { isSplitParent: true })),
    ['split', 'splitLines', 'history', 'details']);
  assert.deepEqual(availableTransactionActions(record(3, { parentTransactionId: 2 })),
    ['editSplitLine', 'description', 'name', 'category', 'history', 'details']);
  assert.deepEqual(availableTransactionActions(record(4, { descriptionOverride: 'Coffee', categoryOverride: 'Food' })),
    ['split', 'description', 'name', 'category', 'revertDescription', 'revertCategory', 'history', 'details']);
  assert.deepEqual(availableTransactionActions(record(5, { moneyOut: 0.01, descriptionOverride: '  ', categoryOverride: 'Food' })),
    ['description', 'name', 'category', 'revertCategory', 'history', 'details']);
  assert.ok(availableTransactionActions(record(6, { moneyOut: 0.02 })).includes('split'));
  assert.ok(!availableTransactionActions(record(7, { moneyOut: null })).includes('split'));
  assert.ok(!availableTransactionActions(record(8, { nameOverride: 'Named' })).includes('revertDescription'));
});

test('each existing destination receives the exact selected provider and record', () => {
  const first = record(17);
  const second = record(17, { provider: 'Bank B', accountNumber: '99990000' });
  const child = record(18, { parentTransactionId: 17 });
  for (const selected of [first, second, child]) {
    const expected = { split: 'Split', editSplitLine: 'Split', description: 'EditDescription', name: 'EditName', category: 'ChangeCategory', history: 'OverrideHistory', details: 'Details' };
    for (const action of availableTransactionActions(selected)) {
      const destination = transactionActionDestination(action, selected);
      if (expected[action]) {
        assert.equal(destination.route, expected[action]);
        assert.equal(destination.transaction, selected);
        assert.equal(ledgerRowKey(destination.transaction), ledgerRowKey(selected));
      } else {
        assert.equal(destination, undefined);
      }
    }
  }
  assert.notEqual(ledgerRowKey(first), ledgerRowKey(second));
});

test('split lines query the parent account and month and exclude other parents and providers', async () => {
  const parent = record(10, { isSplitParent: true });
  const first = record(11, { parentTransactionId: 10, moneyOut: 50 });
  const second = record(12, { parentTransactionId: 10, moneyOut: 70 });
  const signal = new AbortController().signal;
  const client = {
    async queryTransactions(queries, receivedSignal) {
      assert.equal(receivedSignal, signal);
      assert.deepEqual(queries, [{ provider: 'Bank A', filter: {
        accountNumbers: ['12345678'], fromDate: '2026-02-01T00:00:00.000Z',
        toDate: '2026-02-28T23:59:59.999Z', sort: { sortBy: 1, direction: 1 },
      } }]);
      return { transactions: [second, record(11, { parentTransactionId: 10, provider: 'Bank B' }),
        record(13, { parentTransactionId: 9 }), record(14, { parentTransactionId: 10, accountNumber: '0000' }), first] };
    },
  };
  const result = await loadTransactionSplitLines(client, parent, signal);
  assert.deepEqual(result, [first, second]);
  assert.equal(transactionActionDestination('category', result[1]).transaction, second);
});

test('empty split lines and request failures remain distinguishable', async () => {
  const parent = record(10, { isSplitParent: true });
  const signal = new AbortController().signal;
  assert.deepEqual(await loadTransactionSplitLines({ async queryTransactions() { return { transactions: [] }; } }, parent, signal), []);
  const failure = new Error('Offline');
  await assert.rejects(loadTransactionSplitLines({ async queryTransactions() { throw failure; } }, parent, signal),
    (error) => error === failure);
});
