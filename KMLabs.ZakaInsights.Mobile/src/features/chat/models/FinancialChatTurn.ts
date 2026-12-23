import type { AppError } from '../../../shared/errors/AppError';
import type { ChatAttachment } from './ChatAttachment';
import type { FinancialChatReply } from './FinancialChatReply';

export interface FinancialChatTurn {
  id: number;
  requestId?: string;
  writeRetryBlocked?: boolean;
  message: string;
  assistantOnly?: boolean;
  legacyAssistantText?: string;
  images?: ChatAttachment[];
  imageNames?: string[];
  previewImages?: ChatAttachment[];
  state: 'waiting' | 'answered' | 'failed' | 'stopped' | 'interrupted' | 'unconfirmed' | 'queued';
  response?: FinancialChatReply['response'];
  approval?: FinancialChatReply['approval'];
  approvalStatus?: string;
  approvalGroup?: FinancialChatReply['approvalGroup'];
  groupApprovalResults?: string[];
  activityText?: string;
  statusCode?: number;
  error?: AppError;
  traceReference?: string;
}
