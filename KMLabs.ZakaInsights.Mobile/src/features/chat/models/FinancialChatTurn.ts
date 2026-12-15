import type { FinancialChatReply } from './FinancialChatReply';

export interface FinancialChatTurn {
  id: number;
  message: string;
  state: 'waiting' | 'answered' | 'failed' | 'stopped';
  response?: FinancialChatReply['response'];
  statusCode?: number;
}
