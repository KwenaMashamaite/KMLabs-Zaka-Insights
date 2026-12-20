import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as options from '../src/features/uploads/models/uploadOptions.ts';
import * as queue from '../src/features/uploads/models/uploadQueue.ts';
import { getAppColors } from '../src/theme/appTheme.ts';

const jsx = (type, props) => ({ type, props });
function find(node, type) {
  if (Array.isArray(node)) return node.flatMap((child) => find(child, type));
  if (!node || typeof node !== 'object') return [];
  return [...(node.type === type ? [node.props] : []), ...find(node.props.children, type), ...find(node.props.footer, type)];
}
const copy = (node) => find(node, 'Text').map(({ children }) => [children].flat().join('')).join(' ');

function load(name, folder = 'components/', overrides = {}) {
  const source = readFileSync(new URL(`../src/features/uploads/presentation/${folder}${name}.tsx`, import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } }).outputText;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { StyleSheet: { create: (s) => s }, View: 'View', Text: 'Text', Pressable: 'Pressable', ActivityIndicator: 'ActivityIndicator' },
    '@react-navigation/native': { usePreventRemove() {}, useFocusEffect() {} },
    react: { useState: (initial) => [initial, () => {}], useMemo: (fn) => fn(), useCallback: (fn) => fn },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors('light') }) },
    layoutTokens: { spacing: {}, radius: {}, typography: {} },
    uploadOptions: options, uploadQueue: queue,
    useReducedMotion: { useReducedMotion: () => true },
    SessionActivity: { useSessionInteraction: () => () => {} },
    ...overrides,
  };
  const output = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, output);
  return output[name];
}

test('each upload tab offers the correct source file types and batch limit', () => {
  const Card = load('UploadDropZone');
  for (const [mode, title, format] of [
    ['statements', 'Bank statements', 'PDF'], ['transactions', 'Transaction exports', 'CSV'],
    ['payslips', 'Payslips', 'PDF'], ['benefits', 'Petrol card statements', 'PDF'],
  ]) {
    const view = Card({ mode, onPress() {} });
    assert.match(copy(view), new RegExp(`${title} Select up to 20 ${format} files`));
    assert.equal(find(view, 'ActionButton')[0].label, 'Browse files');
  }
});

test('selected files show their type and size and use a named icon-only remove action', () => {
  const List = load('UploadFileList');
  const file = { uri: 'fake://1', name: 'export.csv', size: 194 };
  const removed = [];
  const tree = List({ files: [file], mode: 'transactions', onClear() {}, onRemove: (entry) => removed.push(entry) });
  assert.match(copy(tree), /Selected files 1 of 20 CSV export.csv 194 B/);
  assert.equal(find(tree, 'ActionButton').length, 1);
  const remove = find(tree, 'Pressable')[0];
  assert.equal(remove.accessibilityLabel, 'Remove export.csv');
  remove.onPress();
  assert.deepEqual(removed, [file]);
});

test('provider choices remain single-select and expose the actual supported brands', () => {
  const Sheet = load('UploadProviderSheet');
  const selected = [];
  let closed = 0;
  const tree = Sheet({ mode: 'statements', visible: true, selectedProviderId: 'capitec',
    providers: options.uploadProviders.statements, onClose: () => closed++, onSelect: (value) => selected.push(value) });
  assert.deepEqual(find(tree, 'UploadProviderArtwork').map(({ providerId }) => providerId), ['capitec', 'discovery']);
  const rows = find(tree, 'Pressable');
  assert.deepEqual(rows.map(({ accessibilityState }) => accessibilityState.checked), [true, false]);
  rows[1].onPress();
  assert.deepEqual(selected, ['discovery']);
  assert.equal(closed, 1);
});

test('progress has one live batch heading and a distinct status for each file', () => {
  const Progress = load('UploadProgress');
  const tree = Progress({ outcomes: [
    { key: 1, fileName: 'ok.pdf', state: 'imported' }, { key: 2, fileName: 'active.pdf', state: 'working' },
    { key: 3, fileName: 'wait.pdf', state: 'queued' },
  ] });
  assert.equal(find(tree, 'Panel').length, 1);
  assert.equal(find(tree, 'FeedbackNotice').length, 0);
  assert.deepEqual(find(tree, 'Text').filter(({ accessibilityRole }) => accessibilityRole === 'header')
    .map(({ children }) => children), ['Importing files']);
  assert.match(copy(tree), /1 of 3 finished ok.pdf Imported active.pdf Waiting for confirmation wait.pdf Queued/);
  assert.equal(find(tree, 'View').find(({ accessibilityRole }) => accessibilityRole === 'progressbar').accessibilityValue.now, 1);
});

test('the workspace shows footer actions only for a selected idle batch, never alongside upload progress', () => {
  let model;
  const render = load('UploadsView', '', {
    apiHttpClientFactory: { createAuthenticatedApiHttpClient() {} },
    UploadsApiClient: { UploadsApiClient: class {} },
    useUploadsViewModel: { useUploadsViewModel: () => model },
    documentStorageNotice: { documentStorageNotice: () => undefined },
    useLoadBoundary: { useLoadBoundary: () => ({}) },
    useLoadRefreshControl: { useLoadRefreshControl() {} },
  });
  const props = { session: { accessToken: 'test' } };
  model = { mode: 'statements', providerId: 'capitec', providers: options.uploadProviders.statements,
    passwordStatus: { data: { isSet: true } }, passwordGate: 'ready', fileResults: [], files: [] };
  assert.equal(find(render(props), 'Screen')[0].footer, undefined);
  assert.equal(find(render(props), 'UploadDropZone').length, 1);
  model = { ...model, files: [{ uri: 'fake://one', name: 'test.pdf' }], canUpload: true };
  let tree = render(props);
  assert.equal(find(tree, 'UploadFileList').length, 1);
  assert.deepEqual(find(find(tree, 'Screen')[0].footer, 'ActionButton').map(({ label }) => label), ['Add files', 'Import 1 file']);
  model = { ...model, isUploading: true, progress: [] };
  tree = render(props);
  assert.equal(find(tree, 'Screen')[0].footer, undefined);
  assert.equal(find(tree, 'UploadFileList').length, 0);
  assert.equal(find(tree, 'UploadProgress').length, 1);
});

test('import results show the reason inside its file card and use semantic icons in both themes', () => {
  for (const theme of ['light', 'dark']) {
    const colors = getAppColors(theme);
    const Results = load('UploadResults', 'components/', { AppThemeProvider: { useAppTheme: () => ({ colors }) } });
    const tree = Results({ results: [
      { key: '1', fileName: 'ok.pdf', state: 'imported', message: 'Confirmed.' },
      { key: '2', fileName: 'wrong.pdf', state: 'failed', message: 'Choose an original statement.' },
      { key: '3', fileName: 'unknown.pdf', state: 'uncertain', message: 'Check your records before retrying.' },
      { key: '4', fileName: 'queued.pdf', state: 'not-started', message: 'No import request was sent.' },
    ] });
    const cards = find(tree, 'Panel');
    assert.equal(cards.length, 4);
    assert.match(copy(cards[1].children), /wrong\.pdf Not imported Choose an original statement\./);
    assert.match(copy(cards[2].children), /unknown\.pdf Not confirmed Check your records before retrying\./);
    assert.match(copy(cards[3].children), /queued\.pdf Not sent No import request was sent\./);
    assert.doesNotMatch(copy(cards[0].children), /original statement/);
    assert.deepEqual(find(tree, 'ControlIcon').map(({ name, color }) => [name, color]), [
      ['check', colors.feedback.success.foreground], ['alert', colors.feedback.error.foreground],
      ['alert', colors.feedback.warning.foreground], ['receipt', colors.feedback.info.foreground],
    ]);
    assert.equal(find(tree, 'SheetAction').length, 0);
    assert.equal(find(tree, 'Pressable').length, 0);
  }
});
