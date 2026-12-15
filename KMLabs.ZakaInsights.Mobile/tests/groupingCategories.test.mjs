import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';
import { eligibleGroupingComponents, eligibleGroupingParents, filterGroupingCategories, groupingDraft, groupingRequest } from '../src/features/transactions/viewmodels/groupingCategoryDraft.ts';

const src = await readFile(new URL('../src/features/transactions/services/TransactionsApiClient.ts', import.meta.url), 'utf8');
const code = ts.transpileModule(src, { compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext } }).outputText
  .replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(code).toString('base64'));

const parents = [{ id: 1, name: 'Household' }, { id: 2, name: 'Food and drink' }, { id: 3, name: 'Takeaways' },
  { id: 4, name: 'Groceries', parentCategoryId: 1 }, { id: 5, name: 'Circular', components: [{ categoryId: 1 }] }];
const rule = { provider: ' Capitec ', category: ' Groceries ', descriptionValue: ' STORE ', descriptionMatchType: 2, name: ' Example ' };

test('search, hierarchy, self and transitive component exclusion stay scoped to grouping categories', () => {
  assert.deepEqual(filterGroupingCategories(parents, '  food  ').map((item) => item.id), [2]);
  assert.deepEqual(eligibleGroupingParents(parents, 1).map((item) => item.id), [2, 3, 5]);
  assert.deepEqual(eligibleGroupingComponents(parents, null, 1).map((item) => item.id), [2, 3]);
  assert.deepEqual(eligibleGroupingComponents(parents, 2, 1).map((item) => item.id), [4]);
  assert.deepEqual(eligibleGroupingComponents(parents, 1), []);
});

test('grouping edit hydrates direct rules and separates included and excluded components', () => {
  const draft = groupingDraft({ id: 1, name: 'Household', icon: 'home', parentCategoryId: null,
    components: [{ categoryId: 2, isExcluded: false }, { categoryId: 3, isExcluded: true }], rules: [{ ...rule, id: 51 }] });
  assert.deepEqual(draft.componentCategoryIds, [2]);
  assert.deepEqual(draft.excludedComponentCategoryIds, [3]);
  assert.deepEqual(draft.rules, [rule]);
  assert.equal(draft.icon, 'home');
});

test('invalid, duplicate and circular definitions never produce a write payload', () => {
  const draft = { ...groupingDraft(), name: 'Trip', rules: [rule] };
  for (const rejected of [
    { ...draft, name: '' },
    { ...draft, name: ' food and drink ' },
    { ...draft, rules: [], excludedComponentCategoryIds: [2] },
    { ...draft, componentCategoryIds: [2], excludedComponentCategoryIds: [2] },
    { ...draft, parentCategoryId: 4 },
    { ...draft, componentCategoryIds: [5] },
    { ...draft, rules: [{ ...rule, provider: '' }] },
    { ...draft, rules: [{ ...rule, descriptionMatchType: null }] },
    { ...draft, rules: [rule, { ...rule, name: 'Another title' }] },
  ]) {
    assert.ok('error' in groupingRequest(rejected, parents, 1), JSON.stringify(rejected));
  }
});

test('grouping writes use their own endpoints, unchanged wire fields, and scoped detail routes', async () => {
  const calls = [];
  const signal = new AbortController().signal;
  const created = { id: 12, name: 'Trip' };
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json', body: JSON.stringify({ success: true, data: created }) };
  } });
  const outcome = groupingRequest({ ...groupingDraft(), name: ' Trip ', icon: 'home',
    componentCategoryIds: [2, 2], excludedComponentCategoryIds: [3], rules: [rule] }, parents, 1);
  assert.deepEqual(outcome.request, {
    name: 'Trip', icon: 'home', parentCategoryId: null, componentCategoryIds: [2], excludedComponentCategoryIds: [3],
    rules: [{ provider: 'Capitec', category: 'Groceries', descriptionValue: 'STORE', descriptionMatchType: 2, name: 'Example' }],
  });
  const filter = { fromDate: '2026-12-01T00:00:00.000Z', toDate: '2026-12-31T23:59:59.999Z', sort: { sortBy: 1, direction: 2 } };
  assert.deepEqual(await client.createGroupingCategory(outcome.request, signal), created);
  await client.updateGroupingCategory(12, outcome.request, signal);
  await client.getGroupingCategoryRules(12, signal);
  await client.queryGroupingCategory(12, filter, signal);
  await client.deleteGroupingCategory(12, signal);
  assert.deepEqual(calls, [
    ['/api/transaction-categories', 'POST', outcome.request, signal],
    ['/api/transaction-categories/12', 'PUT', outcome.request, signal],
    ['/api/transaction-categories/12/effective-rules', 'GET', undefined, signal],
    ['/api/transaction-categories/12/transactions/query', 'POST', filter, signal],
    ['/api/transaction-categories/12', 'DELETE', undefined, signal],
  ]);
});

test('a write rejected by the server does not alter the draft or report success', async () => {
  const input = { ...groupingDraft(), name: 'Trip', rules: [rule] };
  const original = structuredClone(input);
  const client = new TransactionsApiClient({ async request() {
    return { ok: false, status: 400, statusText: 'Bad Request', contentType: 'application/json',
      body: '{"success":false,"message":"Category is in use."}' };
  } });
  const signal = new AbortController().signal;
  await assert.rejects(client.updateGroupingCategory(1, groupingRequest(input, parents, 1).request, signal), /Category is in use/);
  await assert.rejects(client.deleteGroupingCategory(1, signal), /Category is in use/);
  assert.deepEqual(input, original);
});
