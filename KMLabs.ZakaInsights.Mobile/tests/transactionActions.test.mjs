import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { loadSplitEditorData, loadTransactionSplit } from '../src/features/transactions/viewmodels/transactionSplitLoading.ts';
import { ledgerRowKey } from '../src/features/transactions/viewmodels/transactionLedgerPresentation.ts';

const formattingUrl = new URL('../src/features/transactions/viewmodels/transactionFormatting.ts', import.meta.url).href;
const source = await readFile(new URL('../src/features/transactions/viewmodels/transactionActions.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'./transactionFormatting'", JSON.stringify(formattingUrl));
const { availableTransactionActions, transactionActionDestination } =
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

test('new split uses the ledger record and only loads categories; refresh reads the exact family', async () => {
  const selected = record(10);
  const signal = new AbortController().signal;
  const calls = [];
  const client = {
    async getSplit(provider, id, receivedSignal) {
      assert.equal(receivedSignal, signal);
      calls.push([provider, id]);
      return [selected];
    },
    async getCategoryOptions(receivedSignal, provider) {
      assert.equal(provider, 'Bank A');
      assert.equal(receivedSignal, signal);
      calls.push('categories');
      return [];
    },
  };
  const [initial] = await loadSplitEditorData(client, selected, signal, true);
  assert.equal(initial.parent, selected);
  assert.deepEqual(initial.lines, []);
  assert.deepEqual(calls.splice(0), ['categories']);
  await loadSplitEditorData(client, selected, signal, false);
  assert.deepEqual(calls, [['Bank A', 10], 'categories']);
});

test('saved split fetches exact selected ID; selecting a line in a loaded family reuses it', async () => {
  const parent = record(10, { isSplitParent: true });
  const first = record(11, { parentTransactionId: 10, moneyOut: 50 });
  const second = record(12, { parentTransactionId: 10, moneyOut: 70 });
  const signal = new AbortController().signal;
  const splitLookups = [];
  const client = {
    async getSplit(provider, id, receivedSignal) {
      assert.equal(receivedSignal, signal);
      splitLookups.push([provider, id]);
      return [second, parent, record(11, { parentTransactionId: 10, provider: 'Bank B' }),
        record(13, { parentTransactionId: 9 }), record(14, { parentTransactionId: 10, accountNumber: '0000' }), first];
    },
    async getCategoryOptions() { return []; },
  };
  const family = await loadTransactionSplit(client, parent, signal);
  assert.deepEqual(family.lines, [first, second]);
  assert.equal((await loadSplitEditorData(client, first, signal, true, family))[0], family);
  assert.deepEqual(splitLookups, [['Bank A', 10]]);
  await loadSplitEditorData(client, first, signal, false, family);
  assert.deepEqual(splitLookups, [['Bank A', 10], ['Bank A', 11]]);
});

test('missing transactions, missing saved split lines and request failures are distinct', async () => {
  const parent = record(10, { isSplitParent: true });
  const signal = new AbortController().signal;
  await assert.rejects(loadTransactionSplit({ async getSplit() { return []; } }, parent, signal), /parent transaction/);
  await assert.rejects(loadTransactionSplit({ async getSplit() { return [parent]; } }, parent, signal), /saved split lines/);
  const failure = new Error('Offline');
  await assert.rejects(loadTransactionSplit({ async getSplit() { throw failure; } }, parent, signal),
    (error) => error === failure);
});
