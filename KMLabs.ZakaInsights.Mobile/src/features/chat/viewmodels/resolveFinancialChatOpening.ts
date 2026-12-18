import type { SavedFinancialChat } from '../models/SavedFinancialChat';

interface ChatOpeningClient {
  getChatOpeningPreference(signal: AbortSignal): Promise<{ mode: string; persistentHistoryEnabled: boolean }>;
  listSaved(signal: AbortSignal): Promise<{ enabled: boolean; sessions: { sessionId: string }[] }>;
  openSaved(sessionId: string, signal: AbortSignal): Promise<SavedFinancialChat>;
}

type Opening = { type: 'preserve' | 'new' | 'error' } | { type: 'last'; chat: SavedFinancialChat };

export async function resolveFinancialChatOpening(
  client: ChatOpeningClient, signal: AbortSignal, canApply: () => boolean, resumeSessionId?: string | null,
): Promise<Opening> {
  const current = () => !signal.aborted && canApply();
  if (!current()) return { type: 'preserve' };
  try {
    if (resumeSessionId === null) return { type: 'new' };
    if (resumeSessionId !== undefined) {
      const chat = await client.openSaved(resumeSessionId, signal);
      if (!current()) return { type: 'preserve' };
      return chat.sessionId === resumeSessionId ? { type: 'last', chat } : { type: 'new' };
    }
    const settings = await client.getChatOpeningPreference(signal);
    if (!current()) return { type: 'preserve' };
    if (settings.mode === 'new') return { type: 'new' };
    if (settings.mode !== 'last') return { type: 'preserve' };
    if (!settings.persistentHistoryEnabled) return { type: 'new' };

    // The server lists owned, unexpired conversations newest-first.
    const history = await client.listSaved(signal);
    if (!current()) return { type: 'preserve' };
    const newest = history.enabled ? history.sessions[0] : undefined;
    if (!newest) return { type: 'new' };
    const chat = await client.openSaved(newest.sessionId, signal);
    return current() && chat.sessionId === newest.sessionId ? { type: 'last', chat } : { type: 'preserve' };
  } catch (error) {
    if (!current()) return { type: 'preserve' };
    const status = error && typeof error === 'object' && 'statusCode' in error ? error.statusCode : null;
    if (status === 403 || status === 404) return { type: 'new' };
    return { type: 'error' };
  }
}
