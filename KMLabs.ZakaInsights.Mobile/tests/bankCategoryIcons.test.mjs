import assert from 'node:assert/strict';
import test from 'node:test';
import { readFile } from 'node:fs/promises';
import ts from 'typescript';
import { bankCategoryIconFor, replaceBankCategoryIcon } from '../src/features/transactions/viewmodels/bankCategoryIcons.ts';

const base = '../src/features/transactions/';
const read = (path) => readFile(new URL(base + path, import.meta.url), 'utf8');

test('optional bank icon changes are case-insensitive, isolated by category, and clear back to default', () => {
  const icons = [{ category: 'Groceries', icon: 'custom-tea' }, { category: 'Fuel', icon: 'custom-car-wash' }];
  assert.equal(bankCategoryIconFor(icons, ' GROCERIES '), 'custom-tea');
  assert.equal(bankCategoryIconFor(icons, 'Rent'), null);
  const updated = replaceBankCategoryIcon(icons, { category: 'groceries', icon: 'custom-beer' });
  assert.equal(bankCategoryIconFor(updated, 'Groceries'), 'custom-beer');
  assert.equal(bankCategoryIconFor(updated, 'Fuel'), 'custom-car-wash');
  const cleared = replaceBankCategoryIcon(updated, { category: 'Groceries', icon: null });
  assert.equal(bankCategoryIconFor(cleared, 'Groceries'), null);
  assert.equal(bankCategoryIconFor(icons, 'Groceries'), 'custom-tea');
});

test('bank and custom category editors use the same picker and only banks can explicitly clear an icon', async () => {
  const editor = await read('presentation/components/CustomCategoryEditor.tsx');
  const detail = await read('presentation/screens/CategoryBreakdownView.tsx');
  const picker = await read('presentation/components/CategoryIconPicker.tsx');
  assert.match(editor, /<CategoryIconPicker key="custom-icon-picker" value=\{icon\}/);
  assert.match(detail, /<CategoryIconPicker value=\{selectedBankIcon\} allowClear requireChange/);
  assert.match(detail, /selectedBankIcon \? 'Edit icon' : 'Add icon'/);
  assert.match(detail, /saveBankCategoryIcon\(category, icon, request.signal\)/);
  assert.match(detail, /navigation.setParams\(\{ bankIcon: saved.icon \}\)/);
  assert.match(detail, /customCategory \? <ActionButton label="Delete category"/);
  assert.match(picker, /searchCustomCategoryIcons\(search\)/);
  assert.match(picker, /label: 'Default icon', hint: 'No assigned icon'/);
  assert.match(picker, /requireChange && pending === value/);
  assert.match(picker, /dismissible=\{!busy\}/);
  const row = await read('presentation/components/TransactionCategoryListCard.tsx');
  assert.match(row, /item.custom \? item.custom.icon : item.bankIcon === undefined \? iconFor\(item.name\) : item.bankIcon/);
});

test('dedicated bank icon endpoint writes only a preference; clearing sends explicit null', async () => {
  const source = await read('services/TransactionsApiClient.ts');
  const compiled = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.ESNext } }).outputText
    .replace("'../../../shared/http/ApiHttpError'", JSON.stringify(new URL('../src/shared/http/ApiHttpError.ts', import.meta.url).href));
  const { TransactionsApiClient } = await import('data:text/javascript;base64,' + Buffer.from(compiled).toString('base64'));
  const calls = [];
  const client = new TransactionsApiClient({ async request(...args) {
    calls.push(args);
    const data = args[1] === 'GET' ? [{ category: 'Fuel', icon: 'custom-car-wash' }] : args[2];
    return { ok: true, status: 200, statusText: 'OK', contentType: 'application/json',
      body: JSON.stringify({ success: true, data }) };
  } });
  const signal = new AbortController().signal;
  assert.equal((await client.getBankCategoryIcons(signal))[0].icon, 'custom-car-wash');
  assert.deepEqual(await client.saveBankCategoryIcon('Fuel', 'custom-ev-charging', signal), { category: 'Fuel', icon: 'custom-ev-charging' });
  assert.deepEqual(await client.saveBankCategoryIcon('Fuel', null, signal), { category: 'Fuel', icon: null });
  assert.deepEqual(calls.map(([url, method, body]) => [url, method, body]), [
    ['/api/transaction-categories/bank-icons', 'GET', undefined],
    ['/api/transaction-categories/bank-icons', 'PUT', { category: 'Fuel', icon: 'custom-ev-charging' }],
    ['/api/transaction-categories/bank-icons', 'PUT', { category: 'Fuel', icon: null }],
  ]);
});

test('the shared picker accepts a deliberate clear and never writes until Apply', async () => {
  const source = await read('presentation/components/CategoryIconPicker.tsx');
  const code = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const element = (type, props) => ({ type, props: props ?? {} });
  const values = [];
  let index = 0;
  const useState = (initial) => {
    const i = index++;
    if (!(i in values)) values[i] = initial;
    return [values[i], (next) => { values[i] = next; }];
  };
  const modules = {
    react: { useState },
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { StyleSheet: { create: (value) => value }, Text: 'Text', View: 'View' },
    BottomSheet: { BottomSheet: 'BottomSheet' },
    ConfirmationActions: { SheetConfirmationAction: 'SheetConfirmationAction' },
    SearchField: { SearchField: 'SearchField' },
    FeedbackNotice: { FeedbackNotice: 'FeedbackNotice' },
    AppThemeProvider: { useAppTheme: () => ({ colors: { muted: 'muted' } }) },
    layoutTokens: { spacing: { sm: 8 }, typography: { caption: {}, body: {} } },
    customCategoryIconCatalog: {
      findCustomCategoryIcon: (key) => key ? { key } : undefined,
      searchCustomCategoryIcons: () => [{ key: 'custom-beer', label: 'Beer', group: 'Drinks' }],
    },
    GroupingCategoryFields: { GroupingChoiceRow: 'GroupingChoiceRow', GroupingHint: 'GroupingHint' },
  };
  const exports = {};
  new Function('require', 'exports', code)((key) => modules[key] ?? modules[key.split('/').at(-1)], exports);
  const find = (node, type) => Array.isArray(node) ? node.flatMap((v) => find(v, type))
    : !node || typeof node !== 'object' ? []
      : [...(node.type === type ? [node] : []), ...find(node.props.children, type)];
  const writes = [];
  const props = { value: 'custom-beer', allowClear: true, requireChange: true, onClose: () => {}, onApply: (value) => writes.push(value) };
  const render = () => { index = 0; return exports.CategoryIconPicker(props); };
  let tree = render();
  assert.equal(tree.props.footer.props.confirmDisabled, true);
  find(tree, 'GroupingChoiceRow').find((item) => item.props.option.label === 'Default icon').props.onPress();
  assert.deepEqual(writes, []);
  tree = render();
  assert.equal(tree.props.footer.props.confirmDisabled, false);
  tree.props.footer.props.onConfirm();
  assert.deepEqual(writes, [null]);
});
