import type { FinancialChatClient } from '../services/FinancialChatClient';
import { FinancialConversation } from './FinancialConversation';

type Session = { conversation: FinancialConversation; activity: { current: boolean } };
const sessions = new WeakMap<FinancialChatClient, Session>();

// The authenticated navigator owns this state, not a mounted chat screen.
export function financialConversationSession(client: FinancialChatClient): Session {
  const existing = sessions.get(client);
  if (existing) return existing;

  const activity = { current: false };
  const conversation = new FinancialConversation((prompt, session, signal, attachments, onActivity, turnId) =>
    activity.current && onActivity
      ? client.sendWithActivity(prompt, session, signal, attachments ?? [], onActivity, turnId)
      : client.send(prompt, session, signal, attachments, turnId), (turnId, signal) => client.interruptTurn(turnId, signal));
  const scope = { conversation, activity };
  sessions.set(client, scope);
  return scope;
}

export function disposeFinancialConversationSession(client: FinancialChatClient) {
  sessions.get(client)?.conversation.newChat();
  sessions.delete(client);
}
