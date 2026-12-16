import type { FinancialTransactionReference } from '../models/FinancialChatAnswer';

export type ChatStackParamList = {
  Workspace: undefined;
  ChatTransactions: { references: FinancialTransactionReference[] };
};
