import type { FinancialChatAnswer } from './FinancialChatAnswer';

import type { FinancialWriteApproval } from './FinancialWriteApproval';

import type { FinancialWriteApprovalGroup } from './FinancialWriteApprovalGroup';

export interface FinancialChatReply {
  sessionId: string;
  response: FinancialChatAnswer;
  approval?: FinancialWriteApproval;
  approvalGroup?: FinancialWriteApprovalGroup;
}
