import type { FinancialChatAnswer } from './FinancialChatAnswer';

export interface SavedFinancialChatSummary {
  sessionId: string;
  title: string;
  updatedAt: string;
}

export interface SavedFinancialChat extends SavedFinancialChatSummary {
  messages: { isUser: boolean; text: string; images?: { fileName?: string }[]; response?: FinancialChatAnswer | null }[];
}
