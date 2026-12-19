import assert from 'node:assert/strict';
import test from 'node:test';
import { accountBalanceFields, filteredPortfolio, maskedPortfolioNumber, portfolioKindLabel } from '../src/features/accounts/viewmodels/accountPortfolio.ts';

const rows = [{ provider: 'capitec', kind: 3, name: 'Holiday', accountType: 'Savings', accountNumber: '90001234', currentBalance: 0 },
  { provider: 'discovery', kind: 'Credit', name: 'Card', accountType: 'Credit card', accountNumber: '80001234', currentBalance: -10, availableBalance: 500 }];

test('account groups use the actual provider and kind, and search only shows masked identifiers', () => {
  assert.equal(portfolioKindLabel(1), 'Transactional');
  assert.equal(portfolioKindLabel(99), 'Other accounts');
  assert.equal(maskedPortfolioNumber('90001234'), '•••• 1234');
  assert.equal(maskedPortfolioNumber('123'), '••••');
  assert.deepEqual(filteredPortfolio(rows, null, null, '1234').map(({ label }) => label), ['Savings', 'Credit']);
  assert.deepEqual(filteredPortfolio(rows, 'Discovery', 'Credit', 'CARD')[0].accounts, [rows[1]]);
  assert.deepEqual(filteredPortfolio(rows, 'Discovery', 'Savings', ''), []);
});

test('unknown balances are not represented by zero and real zero and negatives stay visible', () => {
  assert.deepEqual(accountBalanceFields({ currentBalance: null, availableBalance: NaN }), []);
  assert.deepEqual(accountBalanceFields(rows[0]), [{ label: 'Current balance', value: 0 }]);
  assert.deepEqual(accountBalanceFields(rows[1]), [{ label: 'Current balance', value: -10 }, { label: 'Available balance', value: 500 }]);
});

test('detail and rename match the exact account across providers', async () => {
  const { sameAccount } = await import('../src/features/accounts/viewmodels/accountPortfolio.ts');
  assert.equal(sameAccount({ provider: 'Capitec', accountNumber: '001' }, { provider: 'CAPITEC', accountNumber: '001' }), true);
  assert.equal(sameAccount({ provider: 'Capitec', accountNumber: '001' }, { provider: 'Discovery', accountNumber: '001' }), false);
  assert.equal(sameAccount({ provider: 'Capitec', accountNumber: '001' }, { provider: 'Capitec', accountNumber: '01' }), false);
});

test('portfolio uses one tappable account row with official bank artwork and retains detail credit access', async () => {
  const { readFile } = await import('node:fs/promises');
  const read = (path) => readFile(new URL('../src/features/accounts/presentation/' + path, import.meta.url), 'utf8');
  const view = await read('AccountsPortfolioView.tsx');
  assert.match(view, /<Panel key=\{JSON\.stringify\(\[account.provider, account.accountNumber\]\)\}[\s\S]+onPress=\{\(\) => onAccount\(\{ provider: account.provider, accountNumber: account.accountNumber \}\)\}/);
  assert.match(view, /<BankProviderIcon provider=\{account.provider\}/);
  assert.match(view, /<ControlIcon name="chevron-right"/);
  assert.match(view, /stackBalances && styles\.balanceStacked/);
  assert.match(view, /balance < 0 \? colors\.error/);
  assert.doesNotMatch(view, /Available balance/);
  assert.doesNotMatch(view, /label="View account"/i);
  assert.match(view, /<AccountsCreditSummaryCard[\s\S]*?onOpen=\{onCombinedCredit\}/);
  assert.match(await read('AccountsCreditSummaryCard.tsx'), /Combined credit utilisation/);
  assert.match(await read('AccountDetailView.tsx'), /Credit utilisation/);
});
