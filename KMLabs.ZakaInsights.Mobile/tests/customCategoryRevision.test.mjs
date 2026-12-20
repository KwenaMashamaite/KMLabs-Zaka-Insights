import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';

const root = '../src/features/transactions/';
const read = (path) => readFile(new URL(root + path, import.meta.url), 'utf8');

test('bank and custom categories are peer views inside Transaction categories, not a separate labels route', async () => {
  const list = await read('presentation/screens/DerivedCategoriesView.tsx');
  const groups = await read('presentation/screens/TransactionCategoriesView.tsx');
  const navigator = await read('presentation/TransactionsNavigator.tsx');
  const tabs = await read('presentation/components/TransactionTabs.tsx');
  assert.match(tabs, /label: 'Transaction categories'/);
  assert.match(tabs, /label: 'Category groups'/);
  assert.match(tabs, /label: 'Import rules'/);
  assert.match(list, /label: 'Bank categories'/);
  assert.match(list, /label: 'Custom categories'/);
  assert.match(list, /<UnderlineTabs appearance="unfilled" options=/);
  assert.match(list, /label: 'All time'/);
  assert.match(list, /label: 'By month'|>By month</);
  assert.match(list, /<CustomCategoryEditor/);
  assert.doesNotMatch(groups, /Transaction labels|Bank and custom labels/);
  assert.doesNotMatch(navigator, /TransactionLabels/);
  assert.match(list, /Your bank assigns these categories on import/);
  assert.match(list, /Create a category once and use it across all your banks/);
});

test('custom-category add/edit follows one staged sheet, with saving restricted to valid changes', async () => {
  const editor = await read('presentation/components/CustomCategoryEditor.tsx');
  assert.match(editor, /if \(selecting\) return <CategoryIconPicker key="custom-icon-picker"/);
  assert.match(editor, /<BottomSheet key="custom-category-form"/);
  assert.match(editor, /title=\{category \? 'Edit custom category' : 'New custom category'\}/);
  const picker = await read('presentation/components/CategoryIconPicker.tsx');
  assert.match(picker, /searchCustomCategoryIcons\(search\)/);
  assert.match(picker, /<GroupingChoiceRow/);
  assert.match(editor, /name.trim\(\) !== category.name \|\| icon !== initialIcon/);
  assert.match(editor, /if \(!canSave \|\| flight.current\) return;/);
  assert.match(editor, /icon !== initialIcon \? icon : undefined/);
  assert.match(editor, /dismissible=\{!busy\}/);
});

test('custom category icon keys round-trip through the existing create and edit endpoints; name-only requests omit icon', async () => {
  const source = await read('services/TransactionsApiClient.ts');
  const compiled = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.ESNext } }).outputText
    .replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
  const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));
  const calls = [];
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data: { id: 7, name: 'Example', icon: 'custom-airtime' } }) };
  } });
  const signal = new AbortController().signal;
  assert.equal((await client.createCustomCategory('Example', signal, 'custom-airtime')).icon, 'custom-airtime');
  await client.renameCustomCategory(7, 'Example', signal, 'custom-car-wash');
  await client.renameCustomCategory(7, 'Changed', signal);
  assert.deepEqual(calls.map(([url, method, body]) => [url, method, body]), [
    ['/api/transaction-categories/custom', 'POST', { name: 'Example', icon: 'custom-airtime' }],
    ['/api/transaction-categories/custom/7', 'PUT', { name: 'Example', icon: 'custom-car-wash' }],
    ['/api/transaction-categories/custom/7', 'PUT', { name: 'Changed' }],
  ]);
});
