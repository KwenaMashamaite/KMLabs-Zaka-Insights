import type { ChatAttachment } from '../models/ChatAttachment';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { FinancialChatReply } from '../models/FinancialChatReply';

export class FinancialChatClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async send(message: string, sessionId: string | null, signal: AbortSignal, images: ChatAttachment[] = []): Promise<FinancialChatReply> {
    const result = await this.http.request('/api/agent/chat', 'POST', { message, sessionId, images }, signal);
    if (!result.ok) throw new ApiHttpError('Financial chat could not respond.', result.status);
    const response: FinancialChatReply = JSON.parse(result.body.replace(/^\uFEFF/, ''));
    if (typeof response?.sessionId !== 'string' || !response.sessionId.trim() || typeof response.response?.summary !== 'string'
      || !response.response.summary.trim()) throw new Error('Financial chat did not return a readable response.');
    return response;
  }

  public async getHistoryAvailability(signal: AbortSignal): Promise<boolean> {
    const result = await this.http.request('/api/settings/ai', 'GET', undefined, signal);
    if (!result.ok) throw new ApiHttpError('Chat preferences could not be checked.', result.status);
    const payload = JSON.parse(result.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true || typeof payload?.data?.persistentChatHistoryEnabled !== 'boolean') {
      throw new Error('Chat preferences could not be checked.');
    }
    return payload.data.persistentChatHistoryEnabled;
  }
}
