import { AppError } from '../../../shared/errors/AppError';
import { isDeviceOffline } from '../../../shared/connectivity/deviceNetwork';
import { requestFailureToAppError } from '../../../shared/errors/errors';
import { financialChatFollowUpMode, type FinancialChatFollowUpMode } from '../models/financialChatFollowUp';
import type { FinancialChatTurnStatus } from '../models/FinancialChatTurnStatus';
import { financialChatProductName, readFinancialChatIdentity } from '../models/financialChatIdentity';
import { financialWriteDestinations } from '../viewmodels/structuredAnswer';
import { savedChatTitle, validSavedSummary } from '../viewmodels/savedFinancialChat';
import type { SavedFinancialChat, SavedFinancialChatSummary } from '../models/SavedFinancialChat';
import type { ChatAttachment } from '../models/ChatAttachment';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError, validChatTraceReference } from '../../../shared/http/ApiHttpError';
import { financialChatActivityLabel } from '../models/chatActivity';
import type { FinancialChatReply } from '../models/FinancialChatReply';
import type { FinancialWriteApproval } from '../models/FinancialWriteApproval';
import type { GroupDecisionResult } from '../models/FinancialWriteApprovalGroup';

export class FinancialChatClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request' | 'requestJsonLines' | 'requestAudio'>) {}

  public async getFollowUpMode(signal: AbortSignal): Promise<FinancialChatFollowUpMode> {
    const result = await this.http.request('/api/settings/ai/follow-up', 'GET', undefined, signal);
    if (!result.ok) throw new ApiHttpError('Could not load the follow-up preference.', result.status);
    return financialChatFollowUpMode(JSON.parse(result.body)?.data?.mode);
  }

  public async interruptTurn(turnId: string, signal: AbortSignal): Promise<FinancialChatTurnStatus> {
    const result = await this.http.request('/api/agent/turns/' + encodeURIComponent(turnId) + '/interrupt', 'POST', undefined, signal);
    if (!result.ok) return { state: 'unknown' };
    const status = JSON.parse(result.body) as FinancialChatTurnStatus;
    if (!['running', 'completed', 'interrupted', 'failed', 'unknown'].includes(status?.state)) return { state: 'unknown' };
    if (status.state === 'completed' && status.reply) status.reply = this.validateReply(status.reply);
    return { ...status, confirmedWrites: financialWriteDestinations(status.confirmedWrites) };
  }

  public async getIdentity(signal: AbortSignal): Promise<string> {
    const result = await this.http.request('/api/agent/identity', 'GET', undefined, signal);
    if (!result.ok) return financialChatProductName;
    try {
      return readFinancialChatIdentity(JSON.parse(result.body.replace(/^\uFEFF/, '')));
    } catch {
      return financialChatProductName;
    }
  }

  public async send(message: string, sessionId: string | null, signal: AbortSignal, images: ChatAttachment[] = [], turnId?: string): Promise<FinancialChatReply> {
    const result = await this.http.request('/api/agent/chat', 'POST', { message, sessionId, images, turnId }, signal);
    if (!result.ok) throw new ApiHttpError('Financial chat could not respond.', result.status, result.traceReference);
    try {
      return this.validateReply(JSON.parse(result.body.replace(/^\uFEFF/, '')));
    } catch {
      throw new ApiHttpError('Financial chat returned an invalid reply.', result.status, result.traceReference);
    }
  }

  private validateReply(response: FinancialChatReply): FinancialChatReply {
    if (typeof response?.sessionId !== 'string' || !response.sessionId.trim() || typeof response.response?.summary !== 'string'
      || !response.response.summary.trim()) throw new Error('Financial chat did not return a readable response.');
    const { approval, approvalGroup } = response;
    const item = (value: FinancialWriteApproval) => value != null && value.sessionId === response.sessionId &&
      typeof value.id === 'string' && /^[a-f0-9]{32}$/.test(value.id) && typeof value.operation === 'string' &&
      typeof value.target === 'string' && Array.isArray(value.changes) && value.changes.length <= 12 &&
      value.changes.every(change => typeof change === 'string') &&
      typeof value.expiresAt === 'string' && Number.isFinite(Date.parse(value.expiresAt));
    const validGroup = approvalGroup != null && approvalGroup.sessionId === response.sessionId &&
      typeof approvalGroup.id === 'string' && /^[a-f0-9]{32}$/.test(approvalGroup.id) &&
      Array.isArray(approvalGroup.items) && approvalGroup.items.length >= 1 && approvalGroup.items.length <= 12 &&
      approvalGroup.items.every(item) && new Set(approvalGroup.items.map(value => value.id)).size === approvalGroup.items.length;
    return { ...response, approval: !approvalGroup && approval && item(approval) ? approval : undefined,
      approvalGroup: validGroup ? approvalGroup : undefined };
  }

  public async decideWriteGroup(id: string, sessionId: string, itemIds: string[], approve: boolean,
    signal: AbortSignal): Promise<GroupDecisionResult> {
    if (!/^[a-f0-9]{32}$/.test(id)) return { decision: 'unavailable', items: [] };
    const response = await this.http.request('/api/agent/approval-groups/' + id + '/decision', 'POST', { sessionId, itemIds, approve }, signal);
    if (!response.ok) throw new ApiHttpError('Write group decision could not be confirmed.', response.status);
    const result = JSON.parse(response.body) as GroupDecisionResult;
    if (!['accepted', 'rejected', 'unavailable'].includes(result?.decision) || !Array.isArray(result.items)
      || result.items.some(value => !itemIds.includes(value.id) || !['applied', 'rejected', 'unavailable', 'unknown'].includes(value.status))
      || (result.decision !== 'unavailable' && (result.items.length !== itemIds.length ||
        new Set(result.items.map(value => value.id)).size !== itemIds.length))) {
      throw new Error('The write group outcome was not confirmed.');
    }
    return { ...result, items: result.items.map(item => ({ ...item,
      destination: item.status === 'applied' ? financialWriteDestinations([item.destination])[0] : undefined })) };
  }

  public async decideWrite(id: string, sessionId: string, approve: boolean, signal: AbortSignal): Promise<'applied' | 'rejected' | 'unavailable'> {
    return (await this.decideWriteWithDestination(id, sessionId, approve, signal)).status;
  }

  public async decideWriteWithDestination(id: string, sessionId: string, approve: boolean, signal: AbortSignal): Promise<{
    status: 'applied' | 'rejected' | 'unavailable';
    destination?: import('../models/FinancialChatAnswer').FinancialChatRecordDestination;
  }> {
    if (!/^[a-f0-9]{32}$/.test(id)) return { status: 'unavailable' as const };
    const response = await this.http.request('/api/agent/approvals/' + id + '/decision', 'POST', { sessionId, approve }, signal);
    if (!response.ok) throw new ApiHttpError('Write decision could not be confirmed.', response.status);
    const result = JSON.parse(response.body) as { status?: string; destination?: unknown };
    if (result.status !== 'applied' && result.status !== 'rejected' && result.status !== 'unavailable') {
      throw new Error('The write decision was not confirmed.');
    }
    return { status: result.status, destination: result.status === 'applied' ? financialWriteDestinations([result.destination])[0] : undefined };
  }

  public async sendWithActivity(
    message: string,
    sessionId: string | null,
    signal: AbortSignal,
    images: ChatAttachment[],
    onActivity: (label: string) => void,
    turnId?: string,
  ): Promise<FinancialChatReply> {
    const response = await this.http.requestJsonLines('/api/agent/chat/stream', { message, sessionId, images, turnId }, signal);
    if (response.status === 404 || response.status === 405) {
      return this.send(message, sessionId, signal, images, turnId);
    }
    if (!response.ok) throw new ApiHttpError('Financial chat could not respond.', response.status, response.headers.get('X-Zaka-Chat-Ref'));
    const trace = validChatTraceReference(response.headers.get('X-Zaka-Chat-Ref'));
    if (!response.body || !response.headers.get('content-type')?.startsWith('application/x-ndjson')) {
      throw new ApiHttpError('Financial chat did not open an activity stream.', 500, trace);
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder();
    let pending = '';
    try {
      while (!signal.aborted) {
        const chunk = await reader.read();
        pending += chunk.done ? decoder.decode() : decoder.decode(chunk.value, { stream: true });
        if (pending.length > 4 * 1024 * 1024) throw new Error('Financial chat returned too much data.');
        const lines = pending.split('\n');
        pending = lines.pop() ?? '';
        if (chunk.done) lines.push(pending);

        for (const line of lines) {
          if (signal.aborted) break;
          if (!line.trim()) continue;
          const item = JSON.parse(line) as { kind?: unknown; stage?: unknown; reply?: FinancialChatReply; statusCode?: number; traceReference?: unknown };
          if (item.kind === 'activity') {
            const label = financialChatActivityLabel(item.stage);
            if (label) onActivity(label);
          } else if (item.kind === 'reply' && item.reply) {
            return this.validateReply(item.reply);
          } else if (item.kind === 'error') {
            throw new ApiHttpError('Financial chat could not respond.', item.statusCode === 403 ? 403 : 500,
              validChatTraceReference(item.traceReference) ?? trace);
          }
        }
        if (chunk.done) break;
      }
      throw new ApiHttpError('Financial chat ended before a reply arrived.', 500, trace);
    } catch (error) {
      if (error instanceof ApiHttpError || error instanceof AppError || signal.aborted) throw error;
      const failure = requestFailureToAppError(error, await isDeviceOffline());
      throw new AppError(failure.kind, { referenceId: trace });
    } finally {
      try { await reader.cancel(); } catch { /* Already disconnected. */ }
      reader.releaseLock();
    }
  }

  public async getDictationCapabilities(signal: AbortSignal): Promise<{ maximumSeconds: number; autoSend: boolean } | null> {
    const result = await this.http.request('/api/agent/transcriptions/capabilities', 'GET', undefined, signal);
    if (!result.ok) return null;
    const state = JSON.parse(result.body) as { enabled?: unknown; maximumSeconds?: unknown; autoSend?: unknown };
    return state.enabled === true && typeof state.maximumSeconds === 'number'
      && Number.isInteger(state.maximumSeconds) && state.maximumSeconds > 0 && state.maximumSeconds <= 60
      ? { maximumSeconds: state.maximumSeconds, autoSend: state.autoSend === true } : null;
  }

  public async getDictationMaximumSeconds(signal: AbortSignal): Promise<number | null> {
    return (await this.getDictationCapabilities(signal))?.maximumSeconds ?? null;
  }

  public async transcribeAudio(wave: ArrayBuffer, signal: AbortSignal): Promise<string> {
    const result = await this.http.requestAudio('/api/agent/transcriptions', wave, signal);
    if (!result.ok) throw new ApiHttpError('Financial chat could not transcribe the recording.', result.status);
    const response = JSON.parse(result.body) as { text?: unknown };
    if (typeof response.text !== 'string' || !response.text.trim()) throw new ApiHttpError('No speech was detected.', 422);
    return response.text.trim();
  }

  public async getChatOpeningPreference(signal: AbortSignal): Promise<{ mode: string; persistentHistoryEnabled: boolean }> {
    const result = await this.http.request('/api/settings/ai/opening', 'GET', undefined, signal);
    if (result.status === 404) return { mode: 'default', persistentHistoryEnabled: false };
    if (!result.ok) throw new ApiHttpError('Chat opening preference could not be checked.', result.status);
    const payload = JSON.parse(result.body) as { success?: boolean; data?: { mode?: unknown; persistentHistoryEnabled?: unknown } };
    const mode = payload.data?.mode;
    if (!payload.success || typeof mode !== 'string' || typeof payload.data?.persistentHistoryEnabled !== 'boolean') {
      throw new Error('Chat opening preference was not readable.');
    }
    return { mode, persistentHistoryEnabled: payload.data.persistentHistoryEnabled };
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

  public async deleteSavedRange(startDate: string, endDate: string, timeZoneId: string, signal: AbortSignal): Promise<number> {
    const response = await this.http.request('/api/agent/sessions/delete-range', 'POST',
      { startDate, endDate, timeZoneId, confirmed: true }, signal);
    if (!response.ok) throw new ApiHttpError('Date-range deletion could not be confirmed.', response.status);
    const data = JSON.parse(response.body.replace(/^\uFEFF/, '')) as { deletedCount?: unknown };
    if (typeof data.deletedCount !== 'number' || !Number.isSafeInteger(data.deletedCount) || data.deletedCount < 0) {
      throw new Error('The saved chat deletion count was not confirmed.');
    }
    return data.deletedCount;
  }

  public async listSaved(signal: AbortSignal) {
    const response = await this.http.request('/api/agent/sessions', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Saved conversations could not be loaded.', response.status);
    const data: { persistentStorageEnabled?: boolean; sessions?: SavedFinancialChatSummary[] } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (typeof data?.persistentStorageEnabled !== 'boolean' || !Array.isArray(data.sessions) || data.sessions.some((item) => !validSavedSummary(item))) {
      throw new Error('Saved conversations were not returned.');
    }
    return { enabled: data.persistentStorageEnabled, sessions: data.persistentStorageEnabled ? data.sessions : [] };
  }

  public async openSaved(id: string, signal: AbortSignal): Promise<SavedFinancialChat> {
    const response = await this.http.request(this.sessionPath(id), 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('This conversation could not be opened.', response.status);
    const data: SavedFinancialChat = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (!validSavedSummary(data) || data.sessionId !== id || !Array.isArray(data.messages)
      || data.messages.some((entry) => !entry || typeof entry.isUser !== 'boolean' || typeof entry.text !== 'string')) {
      throw new Error('Conversation identity was not confirmed.');
    }
    return data;
  }

  public async renameSaved(id: string, draft: string, signal: AbortSignal): Promise<void> {
    const title = savedChatTitle(draft);
    if (!title) throw new Error('Invalid conversation title.');
    const response = await this.http.request(this.sessionPath(id) + '/title', 'PUT', { title }, signal);
    if (!response.ok || response.status !== 204) throw new ApiHttpError('The title change was not confirmed.', response.status);
  }

  public async deleteSaved(id: string, signal: AbortSignal): Promise<void> {
    const response = await this.http.request(this.sessionPath(id), 'DELETE', undefined, signal);
    if (!response.ok || response.status !== 204) throw new ApiHttpError('The deletion was not confirmed.', response.status);
  }

  private sessionPath(id: string): string {
    if (!id.trim()) throw new Error('A conversation must be selected.');
    return '/api/agent/sessions/' + encodeURIComponent(id);
  }

}
