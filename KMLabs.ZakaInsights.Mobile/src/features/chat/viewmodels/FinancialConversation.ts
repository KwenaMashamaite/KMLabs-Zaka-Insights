import { validChatTraceReference } from '../../../shared/http/ApiHttpError';
import type { FinancialChatRecordDestination } from '../models/FinancialChatAnswer';
import type { ChatAttachment } from '../models/ChatAttachment';
import type { FinancialChatReply } from '../models/FinancialChatReply';
import type { FinancialChatTurn } from '../models/FinancialChatTurn';

type Send = (prompt: string, sessionId: string | null, signal: AbortSignal, images?: ChatAttachment[], onActivity?: (label: string) => void) => Promise<FinancialChatReply>;

export class FinancialConversation {
  private nextId = 1;
  private sessionId: string | null = null;
  private controller: AbortController | undefined;
  private turns: FinancialChatTurn[] = [];
  private readonly listeners = new Set<() => void>();

  private readonly send: Send;

  public constructor(send: Send) { this.send = send; }

  public snapshot = () => this.turns;
  public activeSessionId = () => this.sessionId;

  public subscribe = (listener: () => void) => {
    this.listeners.add(listener);
    return () => { this.listeners.delete(listener); };
  };

  public submit = async (value: string, images?: ChatAttachment[]) => {
    const message = value.trim();
    const last = this.turns[this.turns.length - 1];
    if ((!message && !images?.length) || this.controller || (last && last.state !== 'answered')) return;
    const turn: FinancialChatTurn = { id: this.nextId++, message, state: 'waiting', ...(images?.length ? { images: [...images] } : {}) };
    await this.run(turn, [...this.turns, turn]);
  };

  /** Retry the current turn in-place rather than adding a duplicate message. */
  public retry = async () => {
    const last = this.turns[this.turns.length - 1];
    if (!last || this.controller || (last.state !== 'failed' && last.state !== 'stopped')) return;
    const turn: FinancialChatTurn = { ...last, activityText: undefined, state: 'waiting' };
    await this.run(turn, [...this.turns.slice(0, -1), turn]);
  };

  public stop = () => {
    if (!this.controller) return;
    this.controller.abort();
    this.controller = undefined;
    const last = this.turns[this.turns.length - 1];
    if (last?.state === 'waiting') this.publish([...this.turns.slice(0, -1), { ...last, state: 'stopped' }]);
  };

  public edit = () => {
    const last = this.turns[this.turns.length - 1];
    if (!last || (last.state !== 'failed' && last.state !== 'stopped')) return;
    this.publish(this.turns.slice(0, -1));
    return last.message;
  };

  public resume = (sessionId: string, turns: FinancialChatTurn[]) => {
    if (!sessionId.trim() || this.controller) return false;
    this.sessionId = sessionId;
    this.nextId = Math.max(0, ...turns.map(({ id }) => id)) + 1;
    this.publish([...turns]);
    return true;
  };

  public clearSentPreviews = () => {
    if (this.turns.some((turn) => turn.previewImages?.length)) {
      this.publish(this.turns.map((turn) => turn.previewImages ? { ...turn, previewImages: undefined } : turn));
    }
  };

  public newChat = () => {
    this.stop();
    this.sessionId = null;
    this.publish([]);
  };

  public finishApproval = (id: string, status: string, records: FinancialChatRecordDestination[] = []) => {
    const last = this.turns[this.turns.length - 1];
    if (last?.approval?.id === id) this.publish([...this.turns.slice(0, -1), { ...last, approval: undefined, approvalStatus: status,
      response: records.length ? { summary: status, writeDestinations: records } : last.response }]);
  };

  public finishApprovalGroup = (id: string, status: string, results: string[] = [], records: FinancialChatRecordDestination[] = []) => {
    const last = this.turns[this.turns.length - 1];
    if (last?.approvalGroup?.id === id) this.publish([...this.turns.slice(0, -1),
      { ...last, approvalGroup: undefined, approvalStatus: status, groupApprovalResults: results,
        response: records.length ? { summary: 'Confirmed changes.', writeDestinations: records } : last.response }]);
  };

  private async run(turn: FinancialChatTurn, turns: FinancialChatTurn[]) {
    const controller = new AbortController();
    this.controller = controller;
    this.publish(turns);
    try {
      const reply = await this.send(turn.message, this.sessionId, controller.signal, turn.images, (activityText) => {
        if (this.controller !== controller || controller.signal.aborted) return;
        const current = this.turns[this.turns.length - 1];
        if (current?.id !== turn.id || current.state !== 'waiting' || current.activityText === activityText) return;
        this.publish([...this.turns.slice(0, -1), { ...current, activityText }]);
      });
      if (this.controller !== controller || controller.signal.aborted) return;
      this.sessionId = reply.sessionId;
      const previous = this.turns.slice(0, -1);
      let remaining = 12 - (turn.images?.length ?? 0);
      for (let index = previous.length - 1; index >= 0; index--) {
        const images = previous[index].previewImages;
        if (!images) continue;
        if (images.length > remaining) previous[index] = { ...previous[index], previewImages: undefined };
        else remaining -= images.length;
      }
      this.publish([...previous, { ...turn, state: 'answered', response: reply.response, approval: reply.approval?.sessionId === reply.sessionId ? reply.approval : undefined,
        approvalGroup: reply.approvalGroup?.sessionId === reply.sessionId ? reply.approvalGroup : undefined, ...(turn.images?.length
        ? { images: undefined, previewImages: turn.images, imageNames: turn.images.map(({ fileName }) => fileName) } : {}) }]);
    } catch (error) {
      if (this.controller !== controller || controller.signal.aborted) return;
      const statusCode = error && typeof error === 'object' && 'statusCode' in error && typeof error.statusCode === 'number'
        ? error.statusCode : undefined;
      const traceReference = error && typeof error === 'object' && 'traceReference' in error ? validChatTraceReference(error.traceReference) : undefined;
      this.publish([...this.turns.slice(0, -1), { ...turn, state: 'failed', statusCode, traceReference }]);
    } finally {
      if (this.controller === controller) this.controller = undefined;
    }
  }

  private publish(turns: FinancialChatTurn[]) {
    this.turns = turns;
    this.listeners.forEach((listener) => listener());
  }
}
