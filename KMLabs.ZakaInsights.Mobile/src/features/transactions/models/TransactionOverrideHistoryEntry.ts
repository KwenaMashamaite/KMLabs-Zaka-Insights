export interface TransactionOverrideHistoryEntry {
  id: number;
  field: string;
  previousValue?: string | null;
  newValue?: string | null;
  changedAtUtc: string;
}
