import type { FinancialChatAnswer } from './FinancialChatAnswer';

import type { FinancialWriteApproval } from './FinancialWriteApproval';

export interface FinancialChatReply {
  sessionId: string;
  response: FinancialChatAnswer;
  approval?: FinancialWriteApproval;
}
