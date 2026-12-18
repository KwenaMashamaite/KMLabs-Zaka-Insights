import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const js = ts.transpileModule(readFileSync(new URL(
  '../src/features/home/presentation/HomeAccountBalanceCard.tsx', import.meta.url), 'utf8'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
const account = { provider: 'Capitec', accountNumber: '20345678', accountType: 'Current', name: 'Transaction Account',
  kind: 'transactional', amount: 423.19, date: '2026-11-02' };

function render(accounts, width = 410, fontScale = 1) {
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'kmlabs.components.reactnative': { HorizontalCardPager: 'Pager' },
    'react-native': { StyleSheet: { create: (s) => s }, Text: 'Text', View: 'View',
      useWindowDimensions: () => ({ width, fontScale }) },
    '../../../shared/components/AppArtwork': { AppArtwork: 'Artwork' },
    '../../../shared/components/BankProviderIcon': { BankProviderIcon: 'ProviderIcon' },
    '../../../shared/components/bankProviderPresentation': { bankProviderPresentation: (s) => ({ label: s + ' Bank' }) },
    '../../../shared/components/ControlIcon': { ControlIcon: 'ControlIcon' },
    '../../../shared/components/Panel': { Panel: 'Panel' },
    '../../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: { text: 'text', muted: 'muted' } }) },
    '../../../theme/layoutTokens': { radius: {}, spacing: { screen: 16 }, typography: { contentHeading: { fontSize: 17 } } },
    '../../accounts/viewmodels/accountPortfolio': { maskedPortfolioNumber: (value) => '•••• ' + value.slice(-4) },
    '../../transactions/viewmodels/transactionFormatting': { formatMoney: (n) => 'R ' + n },
    './homeEmptyPanels': { homeEmptyPanels: { balance: { title: 'No balance yet', description: 'Import a statement.' } } },
    './HomeBalanceBreakdown': { HomeBalanceBreakdown: 'Breakdown' },
  };
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((name) => {
    assert.ok(name in modules, name);
    return modules[name];
  }, module, module.exports);
  return module.exports.HomeAccountBalanceCard({ balance: { accounts } });
}

function* walk(node) {
  if (Array.isArray(node)) {
    for (const item of node) yield* walk(item);
  } else if (node && typeof node === 'object') {
    if (typeof node.type === 'function') yield* walk(node.type(node.props));
    else {
      yield node;
      yield* walk(node.props?.children);
    }
  }
}
const pick = (root, type) => [...walk(root)].filter((node) => node.type === type);
const copy = (root) => pick(root, 'Text').flatMap((node) => node.props.children).join(' ');

test('hero shows the account first and leaves the shared pager instructions and arrows intact', () => {
  const accounts = [account, { ...account, kind: 'credit', name: 'Credit account' }];
  const root = render(accounts);
  const pager = pick(root, 'Pager')[0];
  assert.equal(pager.props.items, accounts);
  assert.equal(pager.props.previousLabel, 'Previous account');
  assert.equal(pager.props.nextLabel, 'Next account');
  assert.equal(pager.props.pageLabel(1, 2), 'Account 1 of 2');
  assert.equal(pick(pager.props.renderArrow(true, 'muted'), 'ControlIcon')[0].props.name, 'chevron-right');
  assert.equal(pick(root, 'Breakdown').length, 1);
  const first = pager.props.renderItem(accounts[0]);
  assert.match(copy(first), /Transaction Account .*Capitec Bank.*•••• 5678 Latest reported balance R 423.19 Statement: /);
  assert.equal(pick(first, 'ProviderIcon')[0].props.provider, 'Capitec');
  assert.deepEqual(pick(first, 'ControlIcon').map((x) => x.props.name), ['calendar']);
  assert.deepEqual(pick(first, 'Artwork')[0].props, { name: 'wallet', size: 88 });
  assert.equal(pick(pager.props.renderItem(accounts[1]), 'Artwork')[0].props.name, 'creditCard');
});

test('narrow or enlarged text stacks the hero without dropping balance and date fallbacks', () => {
  const row = { ...account, kind: 'savings', amount: null, date: null };
  for (const [width, scale] of [[350, 1], [410, 1.5]]) {
    const page = pick(render([row], width, scale), 'Pager')[0].props.renderItem(row);
    assert.equal(pick(page, 'Artwork')[0].props.size, 64);
    assert.equal(pick(page, 'Artwork')[0].props.name, 'savings');
    assert.match(copy(page), /Balance unavailable Statement date unavailable/);
  }
  assert.match(copy(render([])), /Latest reported balance No balance yet/);
  assert.equal(pick(render([]), 'Pager').length, 0);
});

test('only a card with a disclosure removes the unused bottom inset', () => {
  const cardStyle = (accounts) => Object.assign({}, ...pick(render(accounts), 'Panel')[0].props.style.filter(Boolean));
  assert.equal(cardStyle([account]).paddingBottom, 0);
  assert.equal(cardStyle([account]).padding, 16);
  assert.equal(cardStyle([]).paddingBottom, undefined);
});


test('short and long account pages reserve the same identity space and fit exact amounts on one line', () => {
  const credit = { ...account, key: 'long', name: 'Anytime Access Emergency Savings Account', amount: -22967.64, kind: 'credit' };
  const root = render([account, credit]);
  const pager = pick(root, 'Pager')[0];
  const rows = [account, credit].map((item) => pager.props.renderItem(item));
  const height = (row) => pick(row, 'View').map((v) => v.props.style?.minHeight).find(Boolean);
  assert.ok(height(rows[0]) > 0);
  assert.equal(height(rows[0]), height(rows[1]));
  assert.equal(pick(rows[0], 'Artwork')[0].props.size, pick(rows[1], 'Artwork')[0].props.size);
  const title = pick(rows[1], 'Text').find((node) => node.props.children === credit.name).props;
  assert.equal(title.numberOfLines, 2);
  assert.equal(title.accessibilityLabel, credit.name);
  const amount = pick(rows[1], 'Text').find((node) => node.props.children === 'R -22967.64').props;
  assert.equal(amount.numberOfLines, 1);
  assert.equal(amount.adjustsFontSizeToFit, true);
  assert.equal(amount.accessibilityLabel, 'R -22967.64');
});

test('the bank logo centers beside both identity lines across widths and text sizes', () => {
  for (const [width, scale] of [[410, 1], [350, 1], [350, 1.5]]) {
    const page = pick(render([account], width, scale), 'Pager')[0].props.renderItem(account);
    const row = pick(page, 'View').find(({ props }) =>
      Array.isArray(props.children) && props.children[0]?.type === 'ProviderIcon');
    assert.ok(row, 'the logo and account identity share one row');
    assert.equal(row.props.style.flexDirection, 'row');
    assert.equal(row.props.style.alignItems, 'center');
    const [, identity] = row.props.children;
    assert.match(copy(identity), /Transaction Account .*Capitec Bank.*•••• 5678/);
  }
});
