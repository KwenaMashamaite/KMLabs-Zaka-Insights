import type { ThemeMode } from '../../../theme/ThemeMode';
import type { TransactionRecord } from '../models/TransactionRecord';

const matchPalette = {
  light: {
    'inter-account': { backgroundColor: '#eef3f0', borderStartColor: '#7d9187', foreground: '#35564b' },
    'cross-bank': { backgroundColor: '#f2f0f7', borderStartColor: '#8a7ca8', foreground: '#594873' },
  },
  dark: {
    'inter-account': { backgroundColor: '#1d2722', borderStartColor: '#74887e', foreground: '#acd2c2' },
    'cross-bank': { backgroundColor: '#252230', borderStartColor: '#8f7fb6', foreground: '#d2bfe9' },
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
  const { foreground, ...surface } = matchPalette[theme][type];
  return { label: `Matched ${type} transfer`, foreground, style: { ...surface, borderStartWidth: 3 } };
}
