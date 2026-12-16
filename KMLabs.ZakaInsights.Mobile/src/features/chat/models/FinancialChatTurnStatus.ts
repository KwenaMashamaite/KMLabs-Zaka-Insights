import type { FinancialChatReply } from './FinancialChatReply';
import type { FinancialChatRecordDestination } from './FinancialChatAnswer';

export type FinancialChatTurnStatus = {
  state: 'running' | 'completed' | 'interrupted' | 'failed' | 'unknown';
  sessionId?: string;
  reply?: FinancialChatReply;
  confirmedWrites?: FinancialChatRecordDestination[];
  writeOutcomeUnknown?: boolean;
};
