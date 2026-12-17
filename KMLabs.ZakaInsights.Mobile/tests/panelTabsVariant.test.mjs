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
    assert.match(source, /<PanelTabs label="Transaction views"/);
    assert.match(source, /<PanelTabs level="nested" label="Category views"/);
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
  StyleSheet: { create: (styles) => styles }, useWindowDimensions: () => ({ fontScale: 2 }) };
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
    softBorder: '#444444', text: '#eeeeee', muted: '#cccccc', action: '#111111' };
  const controls = evaluate(readFileSync(join(dist, 'shared/components/Controls.js'), 'utf8'), {
    ...imports, '../../theme/designTokens': require('kmlabs.components.reactnative/designTokens'),
    '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors, themeMode }) }, './Icon': {},
  });
  const source = readFileSync(new URL('../src/shared/components/PanelTabs.tsx', import.meta.url), 'utf8');
  const adapter = ts.transpileModule(source, { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText;
  const { PanelTabs } = evaluate(adapter, { ...imports, 'kmlabs.components.reactnative': controls,
    react: { useState: () => [250, () => {}] }, './panelTabsVariant': { panelTabsVariant },
    './AppArtwork': { AppArtwork: 'AppArtwork' }, './primaryPanelArtwork': { primaryPanelArtwork } });
  return { colors, controls, PanelTabs };
}

test('shared subtab render matches PerfRevMate compact styling while the primary row stays unfilled', () => {
  const options = [{ label: 'Overview', value: 'overview' }, { label: 'Budget vs actual', value: 'comparison' }];
  let chosen;
  const props = { label: 'Section', options, value: 'overview', onChange: (value) => { chosen = value; } };
  for (const themeMode of ['light', 'dark']) {
    const { colors, controls, PanelTabs } = resolveTabs(themeMode);
    const nested = PanelTabs({ ...props, level: 'nested' }).props.children;
    const primary = PanelTabs(props).props.children;
    const rendered = nested.type(nested.props);
    assert.equal(JSON.stringify(rendered), JSON.stringify(controls.ScrollableTabs({ ...props, compact: true })));
    assert.equal(Object.assign({}, ...rendered.props.style).backgroundColor, colors.surfaceRaised);
    assert.equal(Object.assign({}, ...rendered.props.style).borderWidth, 1);
    assert.equal(Object.assign({}, ...primary.type(primary.props).props.style).backgroundColor, 'transparent');
    const scroll = rendered.props.children;
    assert.equal(scroll.props.horizontal, true);
    const [first, second] = scroll.props.children;
    assert.equal(first.props.accessibilityState.selected, true);
    assert.equal(second.props.accessibilityState.selected, false);
    assert.equal(second.props.children[0].props.children, 'Budget vs actual');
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
