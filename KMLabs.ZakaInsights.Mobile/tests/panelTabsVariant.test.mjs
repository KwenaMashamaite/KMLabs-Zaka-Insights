import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import ts from 'typescript';
import { primaryPanelArtwork } from '../src/shared/components/primaryPanelArtwork.ts';
import { panelTabsVariant } from '../src/shared/components/panelTabsVariant.ts';

const workspace = [{ label: 'Ledger' }, { label: 'Categories' }, { label: 'Overrides' }];
const categories = [{ label: 'Derived' }, { label: 'Managed' }];

test('primary tabs switch to the scrolling control on narrow screens and at larger text sizes', () => {
  assert.equal(panelTabsVariant('primary', 450, 1, workspace), 'fixed');
  assert.equal(panelTabsVariant('primary', 280, 1, workspace), 'scrollable');
  assert.equal(panelTabsVariant('primary', 450, 1.5, workspace), 'scrollable');
  assert.equal(panelTabsVariant('primary', 170, 1, [{ label: 'A' }, { label: 'An unusually long section label' }]), 'scrollable');
});

test('nested tabs use the compact scrolling treatment even when they fit', () => {
  assert.equal(panelTabsVariant('nested', 800, 1, categories), 'compact');
  assert.equal(panelTabsVariant('nested', 250, 2, categories), 'compact');
});

test('Categories selects the shared primary and nested navigation treatments', () => {
  for (const name of ['DerivedCategoriesView', 'TransactionCategoriesView']) {
    const source = readFileSync(new URL(`../src/features/transactions/presentation/screens/${name}.tsx`, import.meta.url), 'utf8');
    assert.match(source, /<TransactionTabs active="categories"/);
    assert.match(source, /<CategoryViewTabs/);
    assert.doesNotMatch(source, /<SegmentedTabs/);
  }
});

test('primary tabs remain unfilled while Settings uses the shared nested treatment', async () => {
  const { readFile } = await import('node:fs/promises');
  const source = (path) => readFile(new URL('../src/' + path, import.meta.url), 'utf8');
  const adapter = await source('shared/components/PanelTabs.tsx');
  assert.match(adapter, /<UnderlineTabs appearance="unfilled"/);
  const settings = await source('features/settings/presentation/SettingsWorkspace.tsx');
  assert.match(settings, /<SettingsLayout tabAppearance="unfilled"/);
  assert.match(settings, /<PanelTabs label="Settings subsections" level="nested"/);
  assert.doesNotMatch(settings, /subpanels=/);
  const uploads = await source('features/uploads/presentation/components/UploadTabs.tsx');
  assert.match(uploads, /<PanelTabs label="Upload type"/);
  assert.equal((uploads.match(/label: '[^']+', disabled/g) ?? []).length, 4);
  assert.doesNotMatch(uploads, /SegmentedTabs/);
});

const require = createRequire(import.meta.url);
const element = (type, props) => ({ type, props });
const jsx = { jsx: element, jsxs: element, Fragment: 'Fragment' };
const native = { View: 'View', ScrollView: 'ScrollView', Pressable: 'Pressable', Text: 'Text',
  StyleSheet: { create: (styles) => styles, hairlineWidth: 1 }, useWindowDimensions: () => ({ fontScale: 2 }) };
const imports = { 'react/jsx-runtime': jsx, 'react-native': native };
const dist = dirname(require.resolve('kmlabs.components.reactnative'));

function evaluate(js, modules) {
  const module = { exports: {} };
  new Function('require', 'exports', 'module', js)((name) => {
    assert.ok(Object.hasOwn(modules, name), name);
    return modules[name];
  }, module.exports, module);
  return module.exports;
}

function resolveTabs(themeMode) {
  const colors = { surfaceRaised: themeMode === 'light' ? '#fafafa' : '#222222', border: '#888888',
    softBorder: '#444444', cardSurface: '#333333', selectedSurface: '#29241f', accent: '#dec6a9', text: '#eeeeee', muted: '#cccccc', action: '#111111' };
  const panel = evaluate(readFileSync(join(dist, 'shared/components/NavigationTabPanel.js'), 'utf8'), {
    ...imports, '../../theme/designTokens': require('kmlabs.components.reactnative/designTokens'), './Icon': { Icon: 'Icon' },
  });
  const controls = evaluate(readFileSync(join(dist, 'shared/components/Controls.js'), 'utf8'), {
    ...imports, '../../theme/designTokens': require('kmlabs.components.reactnative/designTokens'),
    '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors, themeMode }) }, './Icon': {}, './NavigationTabPanel': panel,
  });
  const navigation = evaluate(readFileSync(join(dist, 'shared/components/NavigationTabGroups.js'), 'utf8'), {
    ...imports, './NavigationTabPanel': panel, react: { useEffect() {}, useRef: (current) => ({ current }) },
    '../../theme/designTokens': require('kmlabs.components.reactnative/designTokens'),
    '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors, themeMode }) },
  });
  const source = readFileSync(new URL('../src/shared/components/PanelTabs.tsx', import.meta.url), 'utf8');
  const adapter = ts.transpileModule(source, { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText;
  const { PanelTabs } = evaluate(adapter, { ...imports, 'kmlabs.components.reactnative': { ...controls, ...navigation },
    '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: { ...colors, informationText: '#e0c6a9', actionText: '#111111', feedback: { info: { surface: '#30251c', border: '#957858', foreground: '#f1d8bb' } } }, themeMode }) },
    react: { useState: () => [250, () => {}] }, './panelTabsVariant': { panelTabsVariant },
    './AppArtwork': { AppArtwork: 'AppArtwork' }, './primaryPanelArtwork': { primaryPanelArtwork } });
  return { colors, controls, navigation, PanelTabs };
}

test('shared second level has a filled active tab while the primary row stays unfilled', () => {
  const options = [{ label: 'Overview', value: 'overview' }, { label: 'Budget vs actual', value: 'comparison' }];
  let chosen;
  const props = { label: 'Section', options, value: 'overview', onChange: (value) => { chosen = value; } };
  for (const themeMode of ['light', 'dark']) {
    const { colors, navigation, PanelTabs } = resolveTabs(themeMode);
    const nested = PanelTabs({ ...props, level: 'nested' });
    const primary = PanelTabs(props).props.children;
    const rendered = nested.type(nested.props).props.children[0];
    assert.equal(nested.type, navigation.FilledTabs);
    assert.equal(rendered.props.accessibilityRole, 'tablist');
    assert.equal(Object.assign({}, ...rendered.props.style).borderWidth, 1);
    assert.equal(Object.assign({}, ...primary.type(primary.props).props.style).backgroundColor, 'transparent');
    const scroll = rendered.props.children;
    assert.equal(scroll.props.horizontal, true);
    const [first, second] = scroll.props.children;
    assert.equal(first.props.accessibilityState.selected, true);
    assert.equal(second.props.accessibilityState.selected, false);
    assert.equal(second.props.children.props.children, 'Budget vs actual');
    assert.equal(first.props.style[1].backgroundColor, themeMode === 'dark' ? '#e0c6a9' : colors.action);
    second.props.onPress();
    assert.equal(chosen, 'comparison');
    chosen = undefined;
  }
});

test('SettingsLayout keeps the nested child directly below the primary row and hides both while searching', () => {
  const { controls, PanelTabs } = resolveTabs('dark');
  const { SettingsLayout } = evaluate(readFileSync(join(dist, 'shared/components/SettingsLayout.js'), 'utf8'), {
    ...imports, './Controls': controls, './Screen': { Screen: 'Screen' }, './SettingsSearch': { SettingsSearch: 'Search' },
  });
  const tabs = { options: [{ value: 'chat', label: 'AI Chat' }], value: 'chat', onChange: () => {} };
  const subsections = PanelTabs({ ...tabs, label: 'Settings subsections', level: 'nested' });
  const settings = { tabAppearance: 'unfilled', screen: {}, query: '', results: [], panels: tabs, children: [subsections] };
  const [slot, search, body] = SettingsLayout(settings).props.children;
  assert.equal(slot, undefined);
  const [primary, packageSubtabs, children] = body.props.children;
  assert.equal(search.type, 'Search');
  assert.equal(primary.props.appearance, 'unfilled');
  assert.equal(packageSubtabs, null);
  assert.equal(children[0], subsections);
  assert.equal(SettingsLayout({ ...settings, query: 'history' }).props.children[2], null);
});

test('transaction category source uses the illustrated panel-linked third level', () => {
  const source = readFileSync(new URL('../src/features/transactions/presentation/screens/DerivedCategoriesView.tsx', import.meta.url), 'utf8');
  assert.match(source, /<ContentTabs accessibilityLabel="Transaction category source"/);
  assert.match(source, /value=\{source\} onChange=\{setSource\}/);
  assert.match(source, /<AppArtwork name="accounts"/);
  assert.match(source, /<AppArtwork name="category"/);
  const { navigation, colors } = resolveTabs('dark');
  const content = element('Guidance', {});
  const tabs = navigation.ContentTabs({ accessibilityLabel: 'Category source', options: [
    { label: 'Bank categories', value: 'bank' }, { label: 'Custom categories', value: 'custom' },
  ], value: 'custom', onChange() {}, children: content });
  const [group, panel] = tabs.props.children;
  const [bank, custom] = group.props.children.props.children;
  assert.equal(group.props.accessibilityRole, 'tablist');
  assert.equal(custom.props.accessibilityState.selected, true);
  assert.equal(custom.props.style[2].backgroundColor, colors.selectedSurface);
  assert.equal(panel.props.style[1].backgroundColor, colors.selectedSurface);
  assert.equal(panel.props.children, content);
  const accent = (tab) => tab.props.children[1].props.children[1];
  assert.equal(accent(bank).props.style[1], false);
  assert.equal(accent(custom).props.style[1].backgroundColor, colors.accent);
});


test('the app attaches the existing guidance only to Category groups, Import rules and the transfer-rule tabs', () => {
  const source = (name) => readFileSync(new URL('../src/features/transactions/presentation/' + name, import.meta.url), 'utf8');
  const common = source('components/TransactionTabs.tsx');
  assert.match(common, /value: 'managed', label: 'Category groups', panel:/);
  assert.match(common, /value: 'importRules', label: 'Import rules', panel:/);
  assert.doesNotMatch(common, /value: 'derived', label: 'Transaction categories', panel:/);
  for (const name of ['TransactionCategoriesView', 'FutureOverridesView']) {
    const screen = source('screens/' + name + '.tsx');
    assert.match(screen, /<CategoryViewTabs/);
    assert.doesNotMatch(screen, /styles.hint/);
  }
  const transfers = source('screens/TransferRulesView.tsx');
  assert.match(transfers, /value: 'system', label: 'Built-in rules', panel:/);
  assert.doesNotMatch(transfers, /<FeedbackNotice title="System rules are read-only"/);
  assert.match(transfers, /value: 'personal', label: 'Your rules', panel:/);
  const props = { label: 'Section', options: [{ value: 'a', label: 'A', panel: { tone: 'info', message: 'A panel' } }],
    value: 'a', onChange() {} };
  const { PanelTabs } = resolveTabs('dark');
  const entry = PanelTabs({ ...props, level: 'nested' }).props.options[0];
  assert.equal(entry.panel.palette.backgroundColor, '#30251c');
});


test('all category routes restore the same navigator-owned level 2 scroll reference', () => {
  const main = readFileSync(new URL('../src/features/transactions/presentation/components/TransactionTabs.tsx', import.meta.url), 'utf8');
  const mock = {
    createContext() { return { Provider: 'Provider' }; },
    useContext() { return position; },
    useRef: (value) => ({ current: value }),
  };
  const position = { current: 138 };
  const { CategoryViewTabs, TransactionTabsProvider } = evaluate(ts.transpileModule(main, { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText, { ...imports, react: mock, '@react-navigation/native': {},
    '../../../../shared/components/PanelTabs': { PanelTabs: 'PanelTabs' } });
  assert.equal(TransactionTabsProvider({ children: null }).props.children.props.value.current, 0);
  const { PanelTabs } = resolveTabs('dark');
  for (const value of ['derived', 'managed', 'importRules']) {
    const route = CategoryViewTabs({ value, onChange() {} });
    assert.equal(route.props.scrollPosition, position);
    assert.equal(PanelTabs(route.props).props.scrollPosition, position);
  }
  assert.equal(position.current, 138);
});
