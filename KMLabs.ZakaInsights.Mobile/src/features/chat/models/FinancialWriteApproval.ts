export interface FinancialWriteApproval {
  id: string;
  sessionId: string;
  operation: string;
  target: string;
  changes: string[];
  expiresAt: string;
}
