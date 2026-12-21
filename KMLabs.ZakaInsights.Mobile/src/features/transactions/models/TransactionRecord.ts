export interface TransactionRecord {
  provider: string;
  id: number;
  accountNumber: string;
  accountType?: string | null;
  date: string;
  description: string;
  originalDescription: string;
  descriptionOverride?: string | null;
  category: string;
  originalCategory: string;
  categoryOverride?: string | null;
  moneyIn?: number | null;
  moneyOut?: number | null;
  fee?: number | null;
  balance?: number | null;
  cardReference?: string | null;
  importSource?: string | null;
  parentTransactionId?: number | null;
  isSplitParent: boolean;
  isMatchedInternalTransfer: boolean;
  isMatchedCrossBankTransfer?: boolean;
  transferMatchId?: string | null;
  descriptionOverrideChangedAtUtc?: string | null;
  nameOverride?: string | null;
  categoryOverrideChangedAtUtc?: string | null;
}
