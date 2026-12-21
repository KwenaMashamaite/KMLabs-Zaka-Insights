import assert from 'node:assert/strict';
import test from 'node:test';
import { numberTransferMatches, transferMatchNumber, transferMatchPresentation as match } from '../src/features/transactions/viewmodels/transferMatchPresentation.ts';

test('the two authoritative match types retain their Web labels and surfaces in both themes', () => {
  const interAccount = { isMatchedInternalTransfer: true, isMatchedCrossBankTransfer: false };
  const crossBank = { isMatchedInternalTransfer: true, isMatchedCrossBankTransfer: true };
  assert.deepEqual(match(interAccount, 'light'), { label: 'Matched inter-account transfer', foreground: '#35564b',
    style: { backgroundColor: '#eef3f0', borderStartColor: '#7d9187', borderStartWidth: 3 } });
  assert.deepEqual(match(crossBank, 'light'), { label: 'Matched cross-bank transfer', foreground: '#594873',
    style: { backgroundColor: '#f2f0f7', borderStartColor: '#8a7ca8', borderStartWidth: 3 } });
  assert.deepEqual(match(interAccount, 'dark'), { label: 'Matched inter-account transfer', foreground: '#acd2c2',
    style: { backgroundColor: '#1d2722', borderStartColor: '#74887e', borderStartWidth: 3 } });
  assert.deepEqual(match(crossBank, 'dark'), { label: 'Matched cross-bank transfer', foreground: '#d2bfe9',
    style: { backgroundColor: '#252230', borderStartColor: '#8f7fb6', borderStartWidth: 3 } });
});

test('unmatched records are unchanged and older records without match kind are not guessed', () => {
  for (const theme of ['light', 'dark']) {
    assert.equal(match({ isMatchedInternalTransfer: false, isMatchedCrossBankTransfer: false }, theme), null);
    assert.equal(match({ isMatchedInternalTransfer: false, isMatchedCrossBankTransfer: true }, theme), null);
    assert.deepEqual(match({ isMatchedInternalTransfer: true }, theme), { label: 'Matched transfer' });
  }
});

test('both ends get the same plain number and separate matches get different numbers', () => {
  const sameBank = { isMatchedInternalTransfer: true, isMatchedCrossBankTransfer: false, transferMatchId: 'capitec:1' };
  const crossBank = { isMatchedInternalTransfer: true, isMatchedCrossBankTransfer: true, transferMatchId: 'capitec:2' };
  const sameBankIncoming = { ...sameBank };
  const crossBankIncoming = { ...crossBank };
  const records = [crossBank, sameBank, crossBankIncoming, sameBankIncoming];
  const numbers = numberTransferMatches(records);

  assert.equal(transferMatchNumber(sameBank, numbers), 1);
  assert.equal(transferMatchNumber(sameBankIncoming, numbers), 1);
  assert.equal(transferMatchNumber(crossBank, numbers), 2);
  assert.equal(transferMatchNumber(crossBankIncoming, numbers), 2);
  assert.deepEqual(numberTransferMatches([...records].reverse()), numbers);
  assert.equal(transferMatchNumber(records.filter(record => !record.isMatchedCrossBankTransfer)[0], numbers), 1);
});

test('unmatched and legacy rows never get a match number', () => {
  const records = [
    { isMatchedInternalTransfer: false, transferMatchId: 'capitec:1' },
    { isMatchedInternalTransfer: true },
    { isMatchedInternalTransfer: true, transferMatchId: null },
  ];
  const numbers = numberTransferMatches(records);
  assert.equal(numbers.size, 0);
  for (const record of records) assert.equal(transferMatchNumber(record, numbers), undefined);
});
