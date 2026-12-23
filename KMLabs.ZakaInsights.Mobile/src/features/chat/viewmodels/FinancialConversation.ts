import { toAppError } from '../../../shared/errors/errors.ts';
import { financialChatTurnId, type FinancialChatFollowUpMode } from '../models/financialChatFollowUp';
import type { FinancialChatTurnStatus } from '../models/FinancialChatTurnStatus';
import { validChatTraceReference } from '../../../shared/http/ApiHttpError';
import type { FinancialChatRecordDestination } from '../models/FinancialChatAnswer';
import type { ChatAttachment } from '../models/ChatAttachment';
import type { FinancialChatReply } from '../models/FinancialChatReply';
import type { FinancialChatTurn } from '../models/FinancialChatTurn';

type Send = (prompt: string, sessionId: string | null, signal: AbortSignal, images?: ChatAttachment[], onActivity?: (label: string) => void, requestId?: string) => Promise<FinancialChatReply>;

export class FinancialConversation {
  private nextId = 1;
  private sessionId: string | null = null;
  private controller: AbortController | undefined;
  private turns: FinancialChatTurn[] = [];
  private pending: FinancialChatTurn[] = [];
  private mode: FinancialChatFollowUpMode = 'queue';
  private interruptFlight: Promise<void> | undefined;
  private pauseQueue = false;
  private epoch = 0;
  private unresolvedTurn: FinancialChatTurn | undefined;
  private readonly listeners = new Set<() => void>();

  private readonly send: Send;
  private readonly interruptRemote?: (requestId: string, signal: AbortSignal) => Promise<FinancialChatTurnStatus>;

  public constructor(send: Send, interruptRemote?: (requestId: string, signal: AbortSignal) => Promise<FinancialChatTurnStatus>) {
    this.send = send;
    this.interruptRemote = interruptRemote;
  }

  public snapshot = () => this.turns;
  public activeSessionId = () => this.sessionId;
  public pendingSnapshot = () => this.pending;
  public followUpMode = (mode: FinancialChatFollowUpMode) => { this.mode = mode; };
  public canSubmit = () => !this.unresolvedTurn && (this.pending.length < 5 ||
    (this.pauseQueue && !this.controller && !this.interruptFlight && !this.turns.at(-1)?.approval && !this.turns.at(-1)?.approvalGroup));
  public needsReconciliation = () => !!this.unresolvedTurn;

  public subscribe = (listener: () => void) => {
    this.listeners.add(listener);
    return () => { this.listeners.delete(listener); };
  };

  public submit = async (value: string, images?: ChatAttachment[]) => {
    const message = value.trim();
    const last = this.turns.at(-1);
    if ((!message && !images?.length) || !this.canSubmit()) return false;

    const turn: FinancialChatTurn = { id: this.nextId++, requestId: financialChatTurnId(), message,
      state: 'queued', ...(images?.length ? { images: [...images] } : {}) };
    // A fresh explicit message may proceed independently of a paused queue.
    // Previously queued messages stay paused until the user deliberately resumes them.
    if (this.controller || this.interruptFlight || (this.pending.length && !this.pauseQueue) || last?.approval || last?.approvalGroup) {
      this.pending = [...this.pending, turn];
      this.notify();
      if (this.mode === 'immediate' && this.controller && !this.pauseQueue) await this.interrupt(true);
      else this.drain();
      return true;
    }

    if (!this.pending.length) this.pauseQueue = false;
    await this.run({ ...turn, state: 'waiting' }, [...this.turns, { ...turn, state: 'waiting' }]);
    return true;
  };

  public removePending = (id: number) => {
    this.pending = this.pending.filter((turn) => turn.id !== id);
    this.notify();
  };

  public resumePending = () => {
    this.pauseQueue = false;
    this.drain();
  };

  private drain() {
    const last = this.turns.at(-1);
    if (this.pauseQueue || this.interruptFlight || this.unresolvedTurn || this.controller || !this.pending.length ||
        last?.approval || last?.approvalGroup) return;
    const first = { ...this.pending[0], state: 'waiting' as const };
    this.pending = this.pending.slice(1);
    void this.run(first, [...this.turns, first]);
  }

  /** Retry the current turn in-place rather than adding a duplicate message. */
  public retry = async () => {
    const last = this.turns[this.turns.length - 1];
    if (!last || last.writeRetryBlocked || this.controller || this.interruptFlight || this.unresolvedTurn || (last.state !== 'failed' && last.state !== 'stopped' && last.state !== 'interrupted')) return;
    const turn: FinancialChatTurn = { ...last, requestId: financialChatTurnId(), activityText: undefined, state: 'waiting' };
    await this.run(turn, [...this.turns.slice(0, -1), turn]);
  };

  public stop = () => {
    this.pauseQueue = true;
    if (this.interruptRemote) {
      void this.interrupt(false);
      return;
    }
    this.controller?.abort();
    this.controller = undefined;
    const last = this.turns.at(-1);
    if (last?.state === 'waiting') this.publish([...this.turns.slice(0, -1), { ...last, state: 'stopped' }]);
  };

  private interrupt(resume: boolean): Promise<void> {
    if (this.interruptFlight) return this.interruptFlight;
    const turn = this.turns.at(-1);
    if ((!this.controller && !this.unresolvedTurn) || !turn?.requestId || !this.interruptRemote) return Promise.resolve();
    const request = this.interruptRemote;
    const requestId = turn.requestId;
    const stamp = this.epoch;
    const target = this.controller;
    const task = Promise.resolve().then(async () => {
      const check = new AbortController();
      const timeout = setTimeout(() => check.abort(), 12_000);
      let result: FinancialChatTurnStatus = { state: 'unknown' };
      try {
        for (let attempt = 0; attempt < 3; attempt++) {
          result = await request(requestId, check.signal);
          if (result.state !== 'unknown') break;
          await new Promise<void>((resolve) => setTimeout(resolve, 100 * (attempt + 1)));
        }
      } catch {
        // Unknown does not authorize a retry or a replacement turn.
      } finally {
        clearTimeout(timeout);
      }
      if (this.epoch !== stamp) return;
      if (result.state === 'unknown' || result.state === 'running') {
        if (this.turns.at(-1)?.state === 'answered') return;
        this.unresolvedTurn = turn;
        this.pauseQueue = true;
        this.publish(this.turns.map((item) => item.id === turn.id
          ? { ...item, approvalStatus: 'Could not confirm that the prior request stopped. Check its status before sending again.' }
          : item));
        return;
      }
      this.unresolvedTurn = undefined;
      if (this.controller === target) {
        target?.abort();
        this.controller = undefined;
      }
      this.sessionId = result.sessionId ?? result.reply?.sessionId ?? this.sessionId;
      if (result.state === 'completed' && result.reply) {
        this.complete(turn, result.reply);
        return;
      }
      const review = result.writeOutcomeUnknown
        ? 'A write may have completed. Check its result before continuing.'
        : result.confirmedWrites?.length ? 'Confirmed changes were kept. Interrupting did not undo them.' : undefined;
      if (result.writeOutcomeUnknown) this.pauseQueue = true;
      this.publish(this.turns.map((item) => item.id === turn.id ? { ...turn, state: result.state === 'failed' ? 'failed' : resume ? 'interrupted' : 'stopped',
        approval: undefined, approvalGroup: undefined, approvalStatus: review,
        writeRetryBlocked: result.writeOutcomeUnknown || !!result.confirmedWrites?.length,
        ...(result.confirmedWrites?.length ? { response: { summary: review!, writeDestinations: result.confirmedWrites } } : {})
      } : item));
    }).finally(() => {
      if (this.epoch !== stamp) return;
      this.interruptFlight = undefined;
      this.drain();
    });
    this.interruptFlight = task;
    return task;
  }

  /** Explicitly leave an unconfirmed turn behind without replaying or removing it. */
  public continueAfterUnconfirmed = () => {
    const last = this.turns.at(-1);
    if (!this.unresolvedTurn || !last || last.id !== this.unresolvedTurn.id) return false;
    // Ignore a late local response or status check from the abandoned turn.
    ++this.epoch;
    const active = this.controller;
    this.controller = undefined;
    this.interruptFlight = undefined;
    this.unresolvedTurn = undefined;
    this.pauseQueue = true;
    active?.abort();
    this.publish([...this.turns.slice(0, -1), { ...last, state: 'unconfirmed', writeRetryBlocked: true,
      approval: undefined, approvalGroup: undefined, approvalStatus: undefined, activityText: undefined }]);
    return true;
  };

  public edit = () => {
    const last = this.turns[this.turns.length - 1];
    if (!last || last.writeRetryBlocked || this.unresolvedTurn || (last.state !== 'failed' && last.state !== 'stopped' && last.state !== 'interrupted')) return;
    this.publish(this.turns.slice(0, -1));
    return last.message;
  };

  public resume = (sessionId: string, turns: FinancialChatTurn[]) => {
    if (!sessionId.trim() || this.controller || this.interruptFlight || this.pending.length || this.unresolvedTurn) return false;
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
    this.epoch++;
    this.controller?.abort();
    this.controller = undefined;
    this.interruptFlight = undefined;
    this.unresolvedTurn = undefined;
    this.pauseQueue = false;
    this.pending = [];
    this.sessionId = null;
    this.publish([]);
  };

  public finishApproval = (id: string, status: string, records: FinancialChatRecordDestination[] = []) => {
    const last = this.turns[this.turns.length - 1];
    if (last?.approval?.id === id) this.publish([...this.turns.slice(0, -1), { ...last, approval: undefined, approvalStatus: status,
      response: records.length ? { summary: status, writeDestinations: records } : last.response }]);
    if (status.toLowerCase().includes('couldn')) this.pauseQueue = true;
    this.drain();
  };

  public finishApprovalGroup = (id: string, status: string, results: string[] = [], records: FinancialChatRecordDestination[] = []) => {
    const last = this.turns[this.turns.length - 1];
    if (last?.approvalGroup?.id === id) this.publish([...this.turns.slice(0, -1),
      { ...last, approvalGroup: undefined, approvalStatus: status, groupApprovalResults: results,
        response: records.length ? { summary: 'Confirmed changes.', writeDestinations: records } : last.response }]);
    if (status.toLowerCase().includes('couldn') || results.some((result) => result.toLowerCase().includes('unknown'))) this.pauseQueue = true;
    this.drain();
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
      }, turn.requestId);
      if (this.controller !== controller || controller.signal.aborted) return;
      this.unresolvedTurn = undefined;
      this.complete(turn, reply);
    } catch (error) {
      if (this.controller !== controller || controller.signal.aborted || this.interruptFlight) return;
      const failure = toAppError(error);
      this.pauseQueue = true;
      if (failure.kind === 'cancelled') {
        this.publish([...this.turns.slice(0, -1), { ...turn, state: 'stopped' }]);
        return;
      }
      const statusCode = error && typeof error === 'object' && 'statusCode' in error && typeof error.statusCode === 'number'
        ? error.statusCode : undefined;
      const traceReference = error && typeof error === 'object' && 'traceReference' in error ? validChatTraceReference(error.traceReference) : undefined;
      if (this.interruptRemote && (!statusCode || statusCode >= 500 || statusCode === 409)) {
        this.unresolvedTurn = turn;
        this.pauseQueue = true;
      }
      this.publish([...this.turns.slice(0, -1), { ...turn, state: 'failed', statusCode, traceReference, error: failure }]);
    } finally {
      if (this.controller === controller) this.controller = undefined;
      this.drain();
    }
  }

  private complete(turn: FinancialChatTurn, reply: FinancialChatReply) {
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
  }

  private publish(turns: FinancialChatTurn[]) {
    this.turns = turns;
    this.notify();
  }

  private notify() { this.listeners.forEach((listener) => listener()); }
}
