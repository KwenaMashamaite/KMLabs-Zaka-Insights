import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as model from '../src/features/benefits/viewmodels/petrolStatementDetail.ts';
import * as statements from '../src/features/benefits/viewmodels/petrolCardStatements.ts';
import * as transactions from '../src/features/benefits/viewmodels/petrolTransactionPresentation.ts';
import { bankProviderPresentation } from '../src/shared/components/bankProviderPresentation.ts';
import { formatCurrency } from '../src/features/salary/viewmodels/salaryPayslipList.ts';
import { pdfExportName } from '../src/features/documents/viewmodels/documentPdf.ts';
import { readProtectedDocument } from '../src/features/documents/services/documentAccess.ts';

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type)];

function load(path, overrides = {}, mode = 'dark') {
  const js = ts.transpileModule(readFileSync(new URL('../src/features/' + path, import.meta.url), 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    react: { useCallback: (callback) => callback, useState: () => [undefined, () => {}], useRef: (current) => ({ current }) },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', Platform: { OS: 'android' },
      StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, useWindowDimensions: () => ({ width: 390, fontScale: 1 }) },
    '@react-navigation/native': { usePreventRemove: () => {} },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode), themeMode: mode }) },
    appTheme: { getAppColors },
    SessionActivity: { useSessionInteraction: () => () => {} },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    petrolStatementDetail: model,
    petrolCardStatements: statements,
    petrolTransactionPresentation: transactions,
    bankProviderPresentation: { bankProviderPresentation },
    salaryPayslipList: { formatCurrency },
    documentPdf: { pdfExportName },
    documentAccess: { readProtectedDocument },
    ...overrides,
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, exports);
  return exports;
}

const retained = { id: 3, statementMonth: '2026-10-01', documentId: 23, companyName: 'Example Company',
  totalAmount: 212, usage: { litresFuelled: 0 },
  transactions: [{ id: 1, description: 'Test charge', transactionDate: '2026-10-12', totalAmount: 212 }] };
const missing = { id: 2, statementMonth: '2026-09-01', documentId: null };
const card = { provider: 'StandardBank', id: 1, statements: [missing, retained] };

for (const mode of ['dark', 'light']) {
  test(mode + ': history shows every period newest first; only retained PDFs are actionable', () => {
    const { PetrolStatementHistory } = load('benefits/presentation/PetrolStatementHistory.tsx', {}, mode);
    const opened = [];
    const tree = PetrolStatementHistory({ card, onPdf: (identity) => opened.push(identity) });
    const labels = find(tree, 'Text').map(({ children }) => Array.isArray(children) ? children.join('') : children);
    assert.ok(labels.includes('2 statements'));
    assert.ok(labels.indexOf('October 2026') < labels.indexOf('September 2026'));
    assert.ok(labels.includes('PDF unavailable'));
    assert.ok(!labels.includes(formatCurrency(retained.totalAmount)));
    assert.deepEqual(find(tree, 'BankProviderIcon').map(({ provider }) => provider), ['StandardBank', 'StandardBank']);
    assert.equal(find(tree, 'ControlIcon').length, 1);
    const [action] = find(tree, 'Pressable');
    assert.equal(find(tree, 'Pressable').length, 1);
    action.onPress();
    assert.deepEqual(opened, [{ provider: 'StandardBank', cardId: 1, statementId: 3 }]);
  });
}

test('the viewer uses the exact retained document and pairs its original bytes with source statement data', async () => {
  const { PetrolStatementPdfView } = load('benefits/presentation/PetrolStatementPdfView.tsx');
  const signal = new AbortController().signal;
  const bytes = new Uint8Array([37, 80, 68, 70, 45]).buffer;
  const requested = [];
  const props = {
    identity: { provider: 'StandardBank', cardId: 1, statementId: 3 },
    client: { getPetrolCards: async () => [card] },
    pdf: { read: async (item, requestSignal) => { requested.push([item, requestSignal]); return bytes; } },
  };
  const view = PetrolStatementPdfView(props).props;
  const file = await view.read(signal);
  assert.equal(view.title, 'Statement PDF');
  assert.equal(view.subtitle, undefined);
  assert.equal(file.bytes, bytes);
  assert.equal(file.fileName, 'Petrol-card-statement-2026-10.pdf');
  assert.equal(file.preview.statement, retained);
  assert.deepEqual(requested, [[{ id: '23', isStored: true }, signal]]);
  const unmatched = PetrolStatementPdfView({ ...props, identity: { ...props.identity, provider: 'Other' } }).props;
  assert.equal(await unmatched.read(signal), null);
  const discarded = PetrolStatementPdfView({ ...props, identity: { ...props.identity, statementId: 2 } }).props;
  assert.equal(await discarded.read(signal), null);
  assert.equal(requested.length, 1);
});

test('the document preview renders actual extracted readings, keeping missing values distinct from zero', () => {
  const { PetrolStatementPreview } = load('benefits/presentation/PetrolStatementPreview.tsx');
  const tree = PetrolStatementPreview({ provider: card.provider, statement: retained });
  const labels = find(tree, 'Text').map(({ children }) => children);
  for (const label of ['Example Company', 'October 2026', '0 L', 'Unavailable', 'Test charge', formatCurrency(212)]) assert.ok(labels.includes(label));
  assert.ok(labels.some((label) => String(label).startsWith('Statement preview.')));
  assert.ok(!labels.includes('SAMPLE'));
});

test('protected preview and Download PDF are gated by the existing password/retention check', async () => {
  let loadPdf;
  let state = { activity: 'idle', data: { kind: 'password' } };
  const dependencies = {
    useLoadBoundary: { useLoadBoundary: (_, load) => { loadPdf = load; return state; } },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    nativePdfActions: {},
  };
  const { ProtectedPdfView } = load('documents/presentation/ProtectedPdfView.tsx', dependencies);
  const data = { bytes: new ArrayBuffer(5), preview: retained };
  let reads = 0;
  let isSet = false;
  const props = {
    scope: 'test-statement', title: 'Statement PDF',
    presentation: { description: 'View or download your petrol card statement.', renderPreview: () => jsx('StatementPreview', {}) },
    passwordClient: { getDocumentPasswordStatus: async () => ({ isSet }) },
    read: async () => { reads++; return data; },
  };
  const signal = new AbortController().signal;
  let view = ProtectedPdfView(props);
  assert.equal(find(view, 'StatementPreview').length, 0);
  assert.equal(find(view, 'ActionButton').find(({ label }) => label === 'Download PDF').disabled, true);
  assert.deepEqual(await loadPdf(signal), { kind: 'password' });
  assert.equal(reads, 0);
  isSet = true;
  state = { activity: 'idle', data: await loadPdf(signal) };
  assert.equal(state.data.file.bytes, data.bytes);
  view = ProtectedPdfView(props);
  assert.equal(find(view, 'StatementPreview').length, 1);
  assert.equal(find(view, 'ActionButton').find(({ label }) => label === 'Download PDF').disabled, false);
  state = { activity: 'idle', data: { kind: 'missing' } };
  assert.equal(find(ProtectedPdfView(props), 'StatementPreview').length, 0);
});

test('Android saves the original bytes through a user-chosen folder and cleans up partial files', async () => {
  const trace = [];
  let grant = false;
  let failWrite = false;
  const bytes = Uint8Array.of(37, 80, 68, 70, 45, 255).buffer;
  class Directory {
    exists = false;
    create() { this.exists = true; }
    delete() { trace.push('delete cache'); this.exists = false; }
  }
  class File {
    create() {}
    write(contents) { this.contents = contents; }
    async base64() { return Buffer.from(this.contents).toString('base64'); }
  }
  const { downloadNativePdf } = load('documents/services/nativePdfActions.ts', {
    'expo-file-system': { Directory, File, Paths: { cache: 'cache' } },
    'expo-file-system/legacy': { EncodingType: { Base64: 'base64' }, StorageAccessFramework: {
      requestDirectoryPermissionsAsync: async () => grant ? { granted: true, directoryUri: 'folder' } : { granted: false },
      createFileAsync: async (...args) => { trace.push(args); return 'new-file'; },
      writeAsStringAsync: async (target, data, options) => {
        trace.push([target, data, options]);
        if (failWrite) throw Error('write failed');
      },
      deleteAsync: async (target) => { trace.push(['delete', target]); },
    } },
    'expo-sharing': {},
  });
  assert.equal(await downloadNativePdf(bytes, 'statement.pdf'), 'cancelled');
  assert.deepEqual(trace, []);
  grant = true;
  assert.equal(await downloadNativePdf(bytes, 'statement.pdf'), 'saved');
  assert.deepEqual(trace.slice(0, 3), [
    ['folder', 'statement', 'application/pdf'], ['new-file', Buffer.from(bytes).toString('base64'), { encoding: 'base64' }], 'delete cache',
  ]);
  failWrite = true;
  assert.equal(await downloadNativePdf(bytes, 'statement.pdf'), 'failed');
  assert.deepEqual(trace.at(-1), ['delete', 'new-file']);
});
