import { readFile } from 'node:fs/promises';
import assert from 'node:assert/strict';
import test from 'node:test';
import { bankProviderPresentation } from '../src/shared/components/bankProviderPresentation.ts';

test('mixed transaction lists resolve each bank without looking at descriptions', () => {
  const providers = [' Discovery ', 'Capitec', 'standardbank', 'Another bank', undefined];
  assert.deepEqual(providers.map((provider) => bankProviderPresentation(provider).monogram), ['D', 'C', 'SB', null, null]);
  assert.equal(bankProviderPresentation('discovery bank').label, 'Discovery Bank');
  assert.equal(bankProviderPresentation('CAPITEC BANK').label, 'Capitec Bank');
  assert.equal(bankProviderPresentation('Another bank').label, 'Another bank');
  assert.equal(bankProviderPresentation(null).label, 'Bank not specified');
  assert.equal(bankProviderPresentation('capitec-other').monogram, null);
});

test('direct transaction row implementations use the same bank badge with the record provider', async () => {
  const participants = [
    ['transactions/presentation/components/LedgerTransactionRow.tsx', 'transaction.provider'],
    ['transactions/presentation/components/TransactionRow.tsx', 'transaction.provider'],
    ['transactions/presentation/components/TransactionSheetAction.tsx', 'transaction.provider'],
    ['budgets/presentation/components/BudgetTransactionList.tsx', 'transaction.provider'],
    ['home/presentation/HomeFinancialPanels.tsx', 'item.provider'],
    ['benefits/presentation/PetrolStatementView.tsx', 'identity.provider'],
  ];
  for (const [file, provider] of participants) {
    const src = await readFile(new URL('../src/features/' + file, import.meta.url), 'utf8');
    assert.ok(src.includes('<BankProviderIcon provider={' + provider + '}'), file);
    assert.ok(src.includes('bankProviderPresentation(' + provider + ').label'), file);
  }
});

test('Home retains the provider without deriving it from the description or transaction key', async () => {
  const src = await readFile(new URL('../src/features/home/models/homeFinancialData.ts', import.meta.url), 'utf8');
  assert.ok(src.includes('provider: transaction.provider,'));
});
