import type { FinancialChatAnswer } from './FinancialChatAnswer';

export interface FinancialChatReply {
  sessionId: string;
  response: FinancialChatAnswer;
}
