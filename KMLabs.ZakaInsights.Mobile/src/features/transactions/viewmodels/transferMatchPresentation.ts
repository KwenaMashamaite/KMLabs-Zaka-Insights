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

type TransferMatch = Pick<TransactionRecord, 'isMatchedInternalTransfer' | 'isMatchedCrossBankTransfer' | 'transferMatchId'>;

function matchId(record: TransferMatch): string | undefined {
  return record.isMatchedInternalTransfer && record.transferMatchId ? record.transferMatchId : undefined;
}

export function numberTransferMatches(records: readonly TransferMatch[]): ReadonlyMap<string, number> {
  const ids = new Set<string>();
  for (const record of records) {
    const id = matchId(record);
    if (id) ids.add(id);
  }

  return new Map([...ids].sort().map((id, index) => [id, index + 1]));
}

export function transferMatchNumber(record: TransferMatch, numbers: ReadonlyMap<string, number>): number | undefined {
  const id = matchId(record);
  return id ? numbers.get(id) : undefined;
}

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
