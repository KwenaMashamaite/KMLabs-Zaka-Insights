import type { ChatAttachment } from './ChatAttachment';
import type { FinancialChatReply } from './FinancialChatReply';

export interface FinancialChatTurn {
  id: number;
  message: string;
  images?: ChatAttachment[];
  imageNames?: string[];
  state: 'waiting' | 'answered' | 'failed' | 'stopped';
  response?: FinancialChatReply['response'];
  statusCode?: number;
}
