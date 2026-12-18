import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { homeBalanceTone } from '../src/features/home/viewmodels/homeBalanceTones.ts';
import { getAppColors } from '../src/theme/appTheme.ts';

const source = readFileSync(new URL('../src/features/home/presentation/HomeBalanceBreakdown.tsx', import.meta.url), 'utf8');
const js = ts.transpileModule(source, { compilerOptions: {
  module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
} }).outputText;
const jsx = (type, props) => ({ type, props });
const testColors = { text: 'text', muted: 'muted', softBorder: 'divider', feedback: {
  success: { surface: 'greenSurface', border: 'greenBorder', foreground: 'green' },
  error: { surface: 'redSurface', border: 'redBorder', foreground: 'red' },
  warning: { surface: 'goldSurface', border: 'goldBorder', foreground: 'gold' },
} };
const sample = { groups: [
  { kind: 'transactional', total: 42, providers: [{ provider: 'Capitec', total: 42, reportedCount: 1, accountCount: 1 }] },
  { kind: 'credit', total: -11, providers: [{ provider: 'Discovery', total: null, reportedCount: 0, accountCount: 1 }] },
  { kind: 'savings', total: null, providers: [] },
], mixedDates: true, missingCount: 1, unclassifiedCount: 1 };
function harness({ width = 420, fontScale = 1, themeMode = 'dark' } = {}) {
  let expanded = false;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native-svg': { __esModule: true, default: 'Svg', Path: 'Path' },
    react: { useState: () => [expanded, (set) => { expanded = set(expanded); }] },
    'react-native': { Pressable: 'Pressable', View: 'View', Text: 'Text',
      useWindowDimensions: () => ({ width, fontScale }), StyleSheet: { create: (styles) => styles, hairlineWidth: 1 } },
    '../../../shared/components/AppArtwork': { AppArtwork: 'AppArtwork' },
    '../../../shared/components/BankProviderIcon': { BankProviderIcon: 'BankProviderIcon' },
    '../../../shared/components/bankProviderPresentation': { bankProviderPresentation: (provider) => ({ label: provider }) },
    '../../../shared/components/ControlIcon': { ControlIcon: 'ControlIcon' },
    '../../../shared/interaction/SessionActivity': { useSessionInteraction: () => () => {} },
    '../../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: testColors, themeMode }) },
    '../../../theme/layoutTokens': { radius: {}, spacing: {}, typography: {} },
    '../viewmodels/homeBalanceTones': { homeBalanceTone },
    '../../transactions/viewmodels/transactionFormatting': { formatMoney: (n) => `R ${n}` },
  };
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((name) => {
    assert.ok(name in modules, name);
    return modules[name];
  }, module, module.exports);
  return (balance = sample) => module.exports.HomeBalanceBreakdown({ balance });
}

function* nodes(node) {
  if (Array.isArray(node)) {
    for (const item of node) yield* nodes(item);
  } else if (node && typeof node === 'object') {
    if (typeof node.type === 'function') yield* nodes(node.type(node.props));
    else {
      yield node;
      yield* nodes(node.props?.children);
    }
  }
}
const pick = (root, type) => [...nodes(root)].filter((node) => node.type === type);
const strings = (root) => pick(root, 'Text').flatMap((node) => node.props.children);

test('breakdown starts collapsed, has one disclosure with a ring icon, and reveals all three data-driven category cards', () => {
  const render = harness();
  const closed = render();
  assert.equal(pick(closed, 'InformationHelp').length, 0);
  assert.equal(pick(closed, 'Pressable').length, 1);
  assert.equal(pick(closed, 'Path').length, 4);
  const toggle = pick(closed, 'Pressable')[0];
  assert.equal(toggle.props.accessibilityState.expanded, false);
  assert.equal(toggle.props.accessibilityLabel, 'Account balance breakdown');
  assert.equal(pick(toggle, 'ControlIcon')[0].props.name, 'chevron-down');
  assert.equal(pick(closed, 'AppArtwork').length, 0);
  toggle.props.onPress();
  const open = render();
  assert.equal(pick(open, 'Pressable')[0].props.accessibilityState.expanded, true);
  assert.deepEqual(pick(open, 'AppArtwork').map((node) => node.props.name), ['wallet', 'creditCard', 'savings']);
  assert.deepEqual(pick(open, 'BankProviderIcon').map((node) => node.props.provider), ['Capitec', 'Discovery']);
  for (const text of ['Transactional', 'R 42', 'Credit', 'R -11', 'Savings', 'Unavailable', '0 of 1 reported',
    'Statement dates differ across accounts.', '1 account is excluded from totals because a balance or statement date is missing.',
    'Accounts without a recognized account type are not included in the breakdown.']) {
    assert.ok(strings(open).includes(text), text);
  }
  pick(open, 'Pressable')[0].props.onPress();
  assert.equal(pick(render(), 'AppArtwork').length, 0);
});

test('narrow layout keeps small header artwork and empty groups do not invent totals', () => {
  const render = harness({ width: 340, fontScale: 1.6 });
  pick(render(), 'Pressable')[0].props.onPress();
  assert.deepEqual(pick(render(), 'AppArtwork').map((node) => node.props.size), [32, 32, 32]);
  const empty = render({ groups: [], missingCount: 0, unclassifiedCount: 0, mixedDates: false });
  assert.ok(strings(empty).includes('No accounts can be grouped yet.'));
  assert.equal(pick(empty, 'AppArtwork').length, 0);
});


test('category artwork sits inside the header while full-width bank rows keep their amounts intact', () => {
  const render = harness();
  pick(render(), 'Pressable')[0].props.onPress();
  const tree = render();
  const credit = pick(tree, 'View').find((n) => Array.isArray(n.props.style) &&
    n.props.style.some((s) => s?.backgroundColor === homeBalanceTone('dark', 'credit').surface));
  const [header, providers] = credit.props.children;
  assert.equal(pick(header, 'AppArtwork')[0].props.name, 'creditCard');
  assert.equal(pick(providers, 'AppArtwork').length, 0);
  assert.equal(pick(providers, 'BankProviderIcon')[0].props.provider, 'Discovery');
  const amount = pick(providers, 'Text').find(({ props }) => props.children === 'Unavailable').props;
  assert.equal(amount.numberOfLines, 1);
  assert.equal(amount.adjustsFontSizeToFit, true);
  assert.equal(amount.style[1].textAlign, 'right');
});

const luminance = (hex) => hex.slice(1).match(/../g).map((x) => parseInt(x, 16) / 255)
  .map((n) => n <= .04045 ? n / 12.92 : ((n + .055) / 1.055) ** 2.4)
  .reduce((total, ch, i) => total + ch * [.2126, .7152, .0722][i], 0);
const contrast = (a, b) => (Math.max(luminance(a), luminance(b)) + .05) / (Math.min(luminance(a), luminance(b)) + .05);

test('distinct muted card tints keep text, subtotals and captions readable in both themes', () => {
  for (const mode of ['dark', 'light']) {
    const colors = getAppColors(mode);
    const tints = ['transactional', 'credit', 'savings'].map((kind) => homeBalanceTone(mode, kind));
    assert.equal(new Set(tints.map(({ surface }) => surface)).size, 3);
    for (const tint of tints) {
      assert.ok(contrast(tint.foreground, tint.surface) >= 4.5);
      assert.ok(contrast(colors.text, tint.surface) >= 4.5);
      assert.ok(contrast(colors.muted, tint.surface) >= 4.5);
    }
  }
});
