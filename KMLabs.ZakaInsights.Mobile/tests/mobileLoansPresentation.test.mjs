import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import * as health from '../src/features/loans/viewmodels/loanCreditHealth.ts';

const src = new URL('../src/features/loans/presentation/', import.meta.url);
const make = (type, props) => ({ type, props });
const client = {};
function setup(name, theme, data, initial) {
  const colors = getAppColors(theme);
  const updates = [];
  let cursor = 0;
  const jsx = { jsx: make, jsxs: make, Fragment: 'Fragment' };
  const modules = {
    'react/jsx-runtime': jsx,
    'react': {
      useCallback: (f) => f,
      useState: (defaultValue) => {
        const index = cursor++;
        return [initial[index] ?? defaultValue, (value) => { updates[index] = value; }];
      },
    },
    'react-native': {
      View: 'View', Text: 'Text', Pressable: 'Pressable',
      StyleSheet: { create: (styles) => styles, hairlineWidth: 1 },
    },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
  };
  const module = { exports: {} };
  const code = ts.transpileModule(readFileSync(new URL(name + '.tsx', src), 'utf8'), {
    compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  }).outputText;
  new Function('require', 'module', 'exports', code)((path) => {
    if (modules[path]) return modules[path];
    const key = path.split('/').at(-1);
    if (key === 'useWorkspacePosition') return { useWorkspacePosition: (_, initial) => modules.react.useState(initial) };
    if (key === 'AppThemeProvider') return { useAppTheme: () => ({ colors, themeMode: theme }) };
    if (key === 'layoutTokens') return { typography: { caption: {}, body: {}, compactLabel: {}, contentHeading: {} },
      spacing: { xs: 4, sm: 8, md: 12 }, radius: { sm: 10 } };
    if (key === 'loanCreditHealth') return health;
    if (key === 'SessionActivity') return { useSessionInteraction: () => () => {} };
    if (key === 'useLoadBoundary') return { useLoadBoundary: () => ({ data, activity: 'idle', refresh() {} }) };
    if (key === 'useLoadRefreshControl') return { useLoadRefreshControl: () => undefined };
    if (key === 'ChartTrack') return { ChartTrack: 'ChartTrack', ChartProgress: 'ChartProgress' };
    if (key === 'LoanCreditCardsView') return { LoanCreditCardsView: 'LoanCreditCardsView', loanTabs: [] };
    return { [key]: key };
  }, module, module.exports);
  const tree = module.exports[name]({ client, onBack() {}, onTab() {}, onUploads() {} });
  return { tree, colors, updates };
}

function nodes(input, out = []) {
  if (Array.isArray(input)) {
    input.forEach((item) => nodes(item, out));
  } else if (input && typeof input === 'object' && 'type' in input) {
    const node = typeof input.type === 'function' ? input.type(input.props) : input;
    if (node) {
      out.push(node);
      nodes(node.props.children, out);
      nodes(node.props.header, out);
    }
  }
  return out;
}

const all = (root, type) => nodes(root).filter((node) => node.type === type);
const copy = (root) => all(root, 'Text').map((node) =>
  Array.isArray(node.props.children) ? node.props.children.join('') : node.props.children);
const row = (provider, amountOwed, utilizationPercent, maskedAccountNumber) => ({
  provider, providerName: provider + ' Bank', accountName: provider + ' card', amountOwed, utilizationPercent,
  creditLimit: 10000, availableCredit: 4000, dataThrough: '2026-04-01', maskedAccountNumber,
});
const cards = [
  row('capitec', 10, 29, '0001'),
  row('discovery', 20, 30, '0002'),
  row('standardbank', 30, 50, '0003'),
  row('example', 40, 50.001, '0004'),
  row('unknown', 50, NaN, '0005'),
];
const credit = { creditCards: cards, overallUtilizationPercent: 46, totalOwed: 150, combinedCreditLimit: 10000, availableCredit: 9850 };

for (const theme of ['light', 'dark']) {
  test(theme + ': debt share scale is attached to each track; copy and empty state are concise', () => {
    const categories = [
      { category: 'credit', displayName: 'Credit cards', amountOwed: 600, percentage: 60 },
      { category: 'loan', displayName: 'Loan', amountOwed: 400, percentage: 40 },
    ];
    for (const entries of [[], categories.slice(0, 1), categories]) {
      const { tree } = setup('LoansView', theme, { totalDebt: 1000, categories: entries }, []);
      assert.doesNotMatch(JSON.stringify(tree), /imported statements|loan categories are included/i);
      const boundary = all(tree, 'LoadBoundary')[0];
      assert.equal(boundary.props.empty, !entries.length);
      assert.equal(boundary.props.emptyActionLabel, 'Go to Uploads');
      assert.deepEqual(all(tree, 'ChartTrack').map((bar) => bar.props.percent), entries.map((e) => e.percentage));
      all(tree, 'View').filter((v) => v.props.children?.[0]?.type === 'ChartTrack').forEach((group, i) => {
        const scale = group.props.children[1];
        assert.equal(group.props.children[0].props.percent, entries[i].percentage);
        assert.deepEqual(copy(scale), ['0%', '50%', '100%']);
        assert.deepEqual(scale.props.children.map((c) => c.props.style[1].alignItems), ['flex-start', 'center', 'flex-end']);
      });
      assert.equal(copy(tree).filter((line) => line === '50%').length, entries.length);
    }
  });

  test(theme + ': each balance is on its own, coloured by its card and announced with the band', () => {
    const { tree, colors, updates } = setup('LoanCreditCardsView', theme, credit, []);
    const cardRows = all(tree, 'Pressable').filter((p) => p.props.accessibilityLabel.includes(' owed,'));
    const formatter = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
    const expected = [colors.feedback.success.foreground, colors.feedback.warning.foreground, colors.feedback.warning.foreground,
      colors.feedback.error.foreground, colors.text];
    cardRows.forEach((entry, index) => {
      const card = cards[index];
      const amount = formatter.format(card.amountOwed);
      assert.equal(copy(entry).filter((line) => line === amount).length, 1);
      assert.ok(copy(entry).includes(card.providerName + ' · ' + health.visibleCardSuffix(card.maskedAccountNumber)));
      const amountText = all(entry, 'Text').find((node) => node.props.children === amount);
      assert.equal(amountText.props.style[0].textAlign, 'right');
      assert.equal(amountText.props.style[1].color, expected[index]);
      assert.match(entry.props.accessibilityLabel, /credit utilisation/i);
      entry.props.onPress();
      assert.equal(updates[0], JSON.stringify([card.provider, card.maskedAccountNumber, card.accountName]));
    });
    assert.equal(cardRows.length, cards.length);
  });

  test(theme + ': information icon opens the existing sheet and the details separate provider and number', () => {
    const { tree, updates } = setup('LoanCreditCardsView', theme, credit, []);
    const info = all(tree, 'Pressable').find((p) => p.props.accessibilityLabel === 'Learn more about credit health');
    assert.ok(info);
    assert.equal(all(info, 'Icon')[0].props.name, 'info');
    assert.doesNotMatch(JSON.stringify(tree), /How credit health bands work/);
    assert.equal(all(tree, 'ChartProgress')[0].props.percent, 46);
    info.props.onPress();
    assert.equal(updates[1], true);
    const helpTree = setup('LoanCreditCardsView', theme, credit, [undefined, true]).tree;
    const help = all(helpTree, 'BottomSheet').find((sheet) => sheet.props.title === 'Credit health');
    assert.ok(help);
    assert.equal(copy(help).filter((line) => line === 'Moderate').length, 2); // Current band and legend.
    assert.ok(copy(help).includes('These bands describe utilisation, not a credit score.'));
    assert.doesNotMatch(JSON.stringify(help), /Based on imported statements|\bWatch\b/);

    const card = cards[0];
    const key = JSON.stringify([card.provider, card.maskedAccountNumber, card.accountName]);
    const { tree: detailTree, colors } = setup('LoanCreditCardsView', theme, credit, [key]);
    const detail = all(detailTree, 'BottomSheet')[0];
    assert.equal(all(detail, 'BankProviderIcon')[0].props.provider, card.provider);
    assert.deepEqual(copy(detail).slice(0, 4), ['Provider', card.providerName, 'Card', '•••• 0001']);
    const dividers = all(detail, 'View').filter((v) => Array.isArray(v.props.style) &&
      v.props.style.some((s) => s && s.borderTopWidth === 1 && s.borderColor === colors.softBorder));
    assert.equal(dividers.length, 6);
  });
}
