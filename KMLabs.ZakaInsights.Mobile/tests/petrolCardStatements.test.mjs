import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { benefitProviders, benefitStatementMonth, filterBenefitStatements } from '../src/features/benefits/viewmodels/petrolCardStatements.ts';

const source = await readFile(new URL('../src/features/benefits/services/BenefitsApiClient.ts', import.meta.url), 'utf8');
const compiled = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext } })
  .outputText.replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { BenefitsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));

const statement = { id: 9, statementMonth: '2026-04-01T00:00:00', totalAmount: 250.50, companyName: 'Example employer' };
const cards = [
  { id: 1, provider: 'StandardBank', statements: [statement, { ...statement, id: 10, statementMonth: '2026-06-01' }] },
  { id: 2, provider: 'Example Bank', statements: [statement] },
];

test('benefit statements preserve exact card and provider identity while searching by month, label and company', () => {
  assert.deepEqual(benefitProviders(cards), ['All', 'Example Bank', 'StandardBank']);
  assert.equal(benefitStatementMonth("2026-04-01T00:00:00+02:00"), "April 2026");
  assert.deepEqual(filterBenefitStatements(cards, 'All', ' APRIL ').map(({ cardId }) => cardId), [2, 1]);
  assert.deepEqual(filterBenefitStatements(cards, 'standardbank', 'example employer').map(({ statement }) => statement.id), [10, 9]);
  assert.equal(filterBenefitStatements(cards, 'All', 'standard bank').length, 2);
  assert.deepEqual(filterBenefitStatements(cards, 'All', 'unrelated'), []);
});

test('benefits reads the authenticated petrol-card endpoint and rejects malformed or unsuccessful responses', async () => {
  const signal = new AbortController().signal;
  let payload = { success: true, data: cards };
  const client = new BenefitsApiClient({ async request(...args) {
    assert.deepEqual(args, ['/api/benefits/petrol-card', 'GET', undefined, signal]);
    return { ok: true, status: 200, body: JSON.stringify(payload) };
  } });
  assert.deepEqual(await client.getPetrolCards(signal), cards);
  payload = { success: true, data: [] };
  assert.deepEqual(await client.getPetrolCards(signal), []);
  payload = { success: true, data: [{ ...cards[0], statements: [{}] }] };
  await assert.rejects(client.getPetrolCards(signal), /incomplete/);
  payload = { success: false };
  await assert.rejects(client.getPetrolCards(signal), /incomplete/);
});
