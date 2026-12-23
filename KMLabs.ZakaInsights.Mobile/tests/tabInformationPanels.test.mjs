import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { documentStorageNotice } from '../src/features/documents/services/documentStorageNotice.ts';
import { settingsPanels } from '../src/features/settings/viewmodels/settingsPanels.ts';

const read = (file) => readFileSync(new URL('../src/' + file, import.meta.url), 'utf8');
const element = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((item) => find(item, type))
  : !node?.props ? [] : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
const colors = { feedback: { info: { surface: 'info-surface', border: 'info-border', foreground: 'info-text' } } };
function load(file, modules) {
  const output = ts.transpileModule(read(file), { compilerOptions: { jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.CommonJS } }).outputText;
  const exports = {};
  const defaults = {
    react: { useCallback: (fn) => fn, useRef: (current) => ({ current }), useState: (value) => [value, () => {}], useMemo: (fn) => fn() },
    'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (value) => value } },
    AppThemeProvider: { useAppTheme: () => ({ colors }) }, layoutTokens: { spacing: {}, typography: {} },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
  };
  new Function('require', 'exports', output)((specifier) => {
    const name = specifier.split('/').at(-1);
    return modules[specifier] ?? modules[name] ?? defaults[specifier] ?? defaults[name] ?? { [name]: name };
  }, exports);
  return exports;
}

test('document storage guidance belongs only to the selected type with a confirmed disabled flag', () => {
  let group = 'budgets';
  let flags = [{ name: 'PersistBudgetReportDocuments', enabled: false }, { name: 'PersistPaySlipDocuments', enabled: false },
    { name: 'PersistBankStatementDocuments', enabled: true }];
  let failure = false;
  const { DocumentLibraryView } = load('features/documents/presentation/DocumentLibraryView.tsx', {
    useWorkspacePosition: { useWorkspacePosition: (key) => [key === 'documentGroup' ? group : '', () => {}] },
    useLoadBoundary: { useLoadBoundary: (key) => key === 'document-library'
      ? { data: { kind: 'ready', documents: [] }, activity: 'idle' } : { data: flags, failure } },
    documentStorageNotice: { documentStorageNotice },
    filterDocumentLibrary: { filterDocumentLibrary: () => [] },
  });
  const render = () => DocumentLibraryView({ client: {}, passwordClient: {}, emailClient: {} });
  for (const value of ['budgets', 'payslips', 'statements']) {
    group = value;
    const tree = render();
    const [tabs] = find(tree, 'PanelTabs');
    assert.equal(tabs.value, value);
    assert.deepEqual(tabs.options.filter((option) => option.panel).map((option) => option.value),
      value === 'statements' ? [] : [value]);
    if (value !== 'statements') assert.deepEqual(tabs.options.find((option) => option.value === value).panel,
      { ...documentStorageNotice(value, flags), tone: 'info' });
    assert.equal(find(tree, 'FeedbackNotice').length, 0);
  }
  group = 'budgets'; failure = true;
  assert.ok(find(render(), 'PanelTabs')[0].options.every((option) => !option.panel));
});

test('settings guidance uses the nearest visible tab, without changing row help or operational feedback', () => {
  let selection = { panel: 'financial', child: 'transactions' };
  let features = new Set();
  const editors = {
    transactions: { notice: ['Matching guidance.'] },
    email: {}, payslipSchedule: { notice: ['Reminder guidance.'] }, budgetDelivery: { notice: ['Delivery guidance.'] },
    aiFeatures: { notice: ['General guidance.'] }, chatRetention: { notice: ['History guidance.'] },
  };
  const { SettingsWorkspace } = load('features/settings/presentation/SettingsWorkspace.tsx', {
    'kmlabs.components.reactnative': { SettingsLayout: 'SettingsLayout', SettingsNotice: 'SettingsNotice' },
    SettingsPanelFrame: { SettingsPanelContext: { Provider: 'Provider' }, SettingsPanelFrame: 'SettingsPanelFrame' },
    useWorkspacePosition: { useWorkspacePosition: (key, fallback) => [key === 'settingsSelection' ? selection : fallback, () => {}] },
    settingsBack: { settingsBackTarget: () => ({ kind: 'workspace' }) }, useFocusedBack: { useFocusedBack() {} },
    useLoadBoundary: { useLoadBoundary: () => ({ data: features }) },
    settingsEditors: { settingsEditors: editors }, settingsPanels: { settingsPanels },
    reportPreferences: { reportSectionPreferences: () => ({ notice: ['Report sections guidance.'] }) },
    settingsSearch: { searchIndividualSettings: () => [] },
  });
  const render = () => SettingsWorkspace({ client: {}, chatClient: {}, passwordClient: {}, tokenClient: {} });
  let layout = find(render(), 'SettingsLayout')[0];
  assert.equal(layout.panels.options.find((option) => option.value === 'financial').panel.message, 'Matching guidance.');
  assert.equal(find(layout.children, 'PanelTabs').length, 0);
  selection = { panel: 'notifications', child: 'payslipSchedule' };
  layout = find(render(), 'SettingsLayout')[0];
  assert.equal(layout.panels.options.find((option) => option.value === 'notifications').panel, undefined);
  let nested = find(layout.children, 'PanelTabs')[0];
  assert.equal(nested.options.find((option) => option.value === 'payslipSchedule').panel.message, 'Reminder guidance.');
  assert.equal(nested.options.find((option) => option.value === 'email').panel, undefined);
  selection = { panel: 'ai', child: 'history' };
  nested = find(find(render(), 'SettingsLayout')[0].children, 'PanelTabs')[0];
  assert.equal(nested.options.find((option) => option.value === 'history').panel, undefined);
  features = new Set(['PersistentChatHistory']);
  nested = find(find(render(), 'SettingsLayout')[0].children, 'PanelTabs')[0];
  assert.equal(nested.options.find((option) => option.value === 'history').panel.message, 'History guidance.');
  const editor = read('features/settings/presentation/SettingsEditor.tsx');
  assert.doesNotMatch(editor, /<SettingsNotice text=\{definition.notice/);
  assert.match(editor, /information=\{preferenceInformation\(path, field\)\}/);
  assert.match(editor, /<SettingsNotice error text=\{failure/);
});
