import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { appendSplitLine, initialSplitLines, newSplitLine, removeSplitLine, replaceSplitLine, splitAmountCents, splitBalance, splitDraftChanged, splitDraftRequest, splitLineRequest } from '../src/features/transactions/viewmodels/transactionSplitDraft.ts';

const clientSource = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const clientCode = ts.transpileModule(clientSource, {
  compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext },
}).outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(clientCode).toString('base64'));

const fuel = { key: 'fuel', transactionId: 51, description: ' Fuel ', amount: '600', category: ' Transport ' };
const snacks = { key: 'snacks', transactionId: 52, description: 'Snacks', amount: '55,00', category: 'Food' };

test('empty, short, balanced and over-allocated drafts reconcile in cents', () => {
  assert.deepEqual(splitBalance([newSplitLine('1'), newSplitLine('2')], 655),
    { parentCents: 65500, allocatedCents: 0, remainingCents: 65500 });
  assert.equal(splitBalance([fuel, { ...snacks, amount: '25' }], 655).remainingCents, 3000);
  assert.equal(splitBalance([fuel, snacks], 655).remainingCents, 0);
  assert.equal(splitBalance([fuel, { ...snacks, amount: '55.01' }], 655).remainingCents, -1);
  assert.equal(splitBalance([{ ...fuel, amount: '0.1' }, { ...snacks, amount: '0.2' }], 0.3).remainingCents, 0);
});

test('invalid amounts or incomplete values cannot be submitted', () => {
  for (const bad of ['', '1e2', '0x10', '-1', 'Infinity', '1,2.3']) {
    assert.equal(splitAmountCents(bad), null, bad);
    assert.equal(splitLineRequest({ ...fuel, amount: bad }), null, bad);
  }
  assert.equal(splitLineRequest({ ...fuel, amount: '0.00' }), null);
  assert.equal(splitLineRequest({ ...fuel, description: ' ' }), null);
  assert.equal(splitLineRequest({ ...fuel, description: 'A'.repeat(501) }), null);
  assert.equal(splitLineRequest({ ...fuel, category: 'C'.repeat(201) }), null);
  assert.equal(splitLineRequest({ ...fuel, category: ' ' }), null);
  assert.equal(splitDraftRequest([fuel], 600), null);
  assert.equal(splitDraftRequest([fuel, { ...snacks, amount: '25' }], 655), null);
});

test('a two-line amount change preserves the automatic remainder and never mutates either prior line', () => {
  const result = replaceSplitLine([fuel, snacks], { ...snacks, amount: '25' }, 655);
  assert.deepEqual(result.map((line) => line.amount), ['630.00', '25.00']);
  assert.equal(fuel.amount, '600');
  assert.equal(snacks.amount, '55,00');
  assert.equal(replaceSplitLine([fuel, snacks], { ...snacks, description: 'Snack' }, 655)[0], fuel);
  const third = { ...newSplitLine('3'), amount: '30' };
  assert.deepEqual(replaceSplitLine([fuel, snacks, third], { ...snacks, amount: '25' }, 655).map((line) => line.amount), ['600', '25.00', '30']);
});

test('Web parity: new lines inherit parent fields and split even and odd totals without changing bank direction', () => {
  const parent = { description: 'Parent transaction', category: 'Food' };
  for (const [signedAmount, expected] of [[100, ['50.00', '50.00']], [-100.01, ['50.00', '50.01']], [0.02, ['0.01', '0.01']]]) {
    const absolute = Math.abs(signedAmount);
    const lines = initialSplitLines(parent, absolute);
    assert.deepEqual(lines.map((line) => line.amount), expected);
    assert.ok(lines.every((line) => line.description === parent.description && line.category === parent.category));
    assert.equal(splitDraftChanged(lines, initialSplitLines(parent, absolute)), false);
    assert.equal(splitBalance(lines, absolute).remainingCents, 0);
  }
  assert.deepEqual(initialSplitLines(parent, 0.01), []);
  assert.deepEqual(newSplitLine('3', parent), { ...parent, key: '3', amount: '0.00' });
});

test('Web parity: decimal input rounds to even and adjusts only valid positive pairs in either direction', () => {
  const base = initialSplitLines({ description: 'Parent', category: 'Food' }, 100);
  for (const [raw, cents] of [['0.003', 0], ['1.234', 123], ['1.235', 124], ['1.245', 124], ['1.24501', 125]]) {
    assert.equal(splitAmountCents(raw), cents);
  }
  const fromFirst = replaceSplitLine(base, { ...base[0], amount: '30' }, 100);
  const fromSecond = replaceSplitLine(base, { ...base[1], amount: '30,00' }, 100);
  assert.deepEqual(fromFirst.map((line) => line.amount), ['30.00', '70.00']);
  assert.deepEqual(fromSecond.map((line) => line.amount), ['70.00', '30.00']);
  assert.equal(splitDraftChanged(fromFirst, base), true);
  assert.equal(splitDraftChanged(replaceSplitLine(base, { ...base[0], amount: '50' }, 100), base), false);
  for (const raw of ['', '0', '0.005', '100', '101']) {
    const invalid = replaceSplitLine(base, { ...base[0], amount: raw }, 100);
    assert.equal(invalid[1], base[1]);
    assert.equal(splitDraftRequest(invalid, 100), null);
  }
});

test('line removal preserves stable identity and the minimum of two lines', () => {
  const third = newSplitLine('3');
  assert.deepEqual(removeSplitLine([fuel, snacks], fuel.key), [fuel, snacks]);
  assert.deepEqual(removeSplitLine([fuel, snacks, third], snacks.key), [fuel, third]);
  assert.deepEqual(removeSplitLine([fuel, snacks, third], 'unrelated'), [fuel, snacks, third]);
});

test('existing split, child and revert endpoints keep the right record, payload and cancellation signal', async () => {
  const calls = [];
  const signal = new AbortController().signal;
  const response = { provider: 'Bank A/1', id: 52, parentTransactionId: 17, description: 'Snacks' };
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data: response }) };
  } });
  const payload = splitDraftRequest([fuel, snacks], 655);
  await client.saveSplit('Bank A/1', 17, payload, signal);
  const updated = await client.updateSplitLine('Bank A/1', 52, splitLineRequest(snacks), signal);
  await client.removeSplit('Bank A/1', 17, signal);
  assert.deepEqual(updated, response);
  assert.deepEqual(calls, [
    ['/api/financial-data/providers/Bank%20A%2F1/transactions/17/split', 'PUT',
      { children: [{ description: 'Fuel', amount: 600, category: 'Transport' }, { description: 'Snacks', amount: 55, category: 'Food' }] }, signal],
    ['/api/financial-data/providers/Bank%20A%2F1/transactions/52/split-child', 'PUT',
      { description: 'Snacks', amount: 55, category: 'Food' }, signal],
    ['/api/financial-data/providers/Bank%20A%2F1/transactions/17/split', 'DELETE', undefined, signal],
  ]);
});

test('a rejected split write leaves its draft unchanged and retryable', async () => {
  const signal = new AbortController().signal;
  const client = new TransactionsApiClient({ async request() {
    return { ok: false, status: 503, statusText: 'Unavailable', contentType: 'application/json',
      body: '{"success":false,"message":"Unavailable"}' };
  } });
  const lines = [fuel, snacks];
  const original = structuredClone(lines);
  await assert.rejects(client.saveSplit('Bank A/1', 17, splitDraftRequest(lines, 655), signal), /temporarily unavailable/i);
  await assert.rejects(client.removeSplit('Bank A/1', 17, signal), /temporarily unavailable/i);
  assert.deepEqual(lines, original);
  assert.notEqual(splitDraftRequest(lines, 655), null);
});

test('split reads address one transaction and category-only reads are scoped by provider', async () => {
  const calls = [];
  const signal = new AbortController().signal;
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data: [] }) };
  } });
  await client.getSplit('Bank A/1', 17, signal);
  await client.getCategoryOptions(signal, 'Bank A/1');
  await client.getCategoryOptions(signal);
  assert.deepEqual(calls, [
    ['/api/financial-data/providers/Bank%20A%2F1/transactions/17/split', 'GET', undefined, signal],
    ['/api/transaction-categories/rule-options?includeDescriptions=false&provider=Bank%20A%2F1', 'GET', undefined, signal],
    ['/api/transaction-categories/rule-options?includeDescriptions=false', 'GET', undefined, signal],
  ]);
});

test('adding an incomplete split line does not mutate the parent; a valid line is staged in cents', () => {
  const lines = initialSplitLines({ description: 'Parent', category: 'Food' }, 100);
  assert.deepEqual(appendSplitLine(lines, 'new', { description: '', category: 'Food', amount: '1.23' }), lines);
  const updated = appendSplitLine(lines, 'new', { description: '  Snack ', category: ' Food ', amount: '1,23' });
  assert.equal(lines.length, 2);
  assert.deepEqual(updated[2], { key: 'new', description: 'Snack', category: 'Food', amount: '1.23' });
  assert.equal(splitBalance(updated, 100).remainingCents, -123);
  assert.equal(splitDraftRequest(updated, 100), null);
  assert.deepEqual(appendSplitLine(updated, 'new', updated[2]), updated);
});

test('formatting-only edits do not make a saved split dirty', () => {
  const original = initialSplitLines({ description: 'Parent', category: 'Food' }, 100);
  const edited = replaceSplitLine(original, { ...original[0], description: '  Parent  ', amount: '50,00' }, 100);
  assert.equal(splitDraftChanged(edited, original), false);
});
