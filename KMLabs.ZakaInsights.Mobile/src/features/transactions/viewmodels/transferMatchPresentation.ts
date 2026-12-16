import type { ThemeMode } from '../../../theme/ThemeMode';
import type { TransactionRecord } from '../models/TransactionRecord';

const matchPalette = {
  light: {
    'inter-account': { backgroundColor: '#eef3f0', borderStartColor: '#7d9187' },
    'cross-bank': { backgroundColor: '#f2f0f7', borderStartColor: '#8a7ca8' },
  },
  dark: {
    'inter-account': { backgroundColor: '#1d2722', borderStartColor: '#74887e' },
    'cross-bank': { backgroundColor: '#252230', borderStartColor: '#8f7fb6' },
  },
} as const;

type TransferMatch = Pick<TransactionRecord, 'isMatchedInternalTransfer' | 'isMatchedCrossBankTransfer'>;

export function transferMatchPresentation(record: TransferMatch, theme: ThemeMode) {
  if (!record.isMatchedInternalTransfer) {
    return null;
  }
  if (typeof record.isMatchedCrossBankTransfer !== 'boolean') {
    return { label: 'Matched transfer' };
  }
  const type = record.isMatchedCrossBankTransfer ? 'cross-bank' : 'inter-account';
  return { label: `Matched ${type} transfer`, style: { ...matchPalette[theme][type], borderStartWidth: 3 } };
}
