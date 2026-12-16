import type { FinancialChatRecordDestination } from './FinancialChatAnswer';
import type { FinancialWriteApproval } from './FinancialWriteApproval';

export interface FinancialWriteApprovalGroup {
  id: string;
  sessionId: string;
  items: FinancialWriteApproval[];
}

export interface GroupDecisionResult {
  decision: 'accepted' | 'rejected' | 'unavailable';
  items: { id: string; status: 'applied' | 'rejected' | 'unavailable' | 'unknown'; destination?: FinancialChatRecordDestination }[];
}
