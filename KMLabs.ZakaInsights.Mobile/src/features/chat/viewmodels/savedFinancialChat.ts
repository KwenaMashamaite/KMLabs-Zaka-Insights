import type { SavedFinancialChat, SavedFinancialChatSummary } from '../models/SavedFinancialChat';
import type { FinancialChatTurn } from '../models/FinancialChatTurn';

export function savedChatTitle(draft: string): string | undefined {
  const title = draft.trim();
  return title.length >= 1 && title.length <= 70 && !/[\r\n]/.test(title) ? title : undefined;
}

export function validSavedSummary(item: SavedFinancialChatSummary) {
  return !!item && typeof item.sessionId === 'string' && !!item.sessionId.trim()
    && typeof item.title === 'string' && Number.isFinite(Date.parse(item.updatedAt));
}

export function savedTranscriptTurns(chat: SavedFinancialChat): FinancialChatTurn[] {
  const turns: FinancialChatTurn[] = [];
  for (const message of chat.messages) {
    if (message.isUser) {
      const imageNames = Array.isArray(message.images) ? message.images.flatMap((item) =>
        typeof item?.fileName === 'string' && item.fileName.trim() ? [item.fileName] : []) : [];
      turns.push({ id: turns.length + 1, state: 'answered', message: message.text, ...(imageNames.length ? { imageNames } : {}) });
    } else {
      const response = message.response && typeof message.response.summary === 'string' && message.response.summary.trim()
        ? message.response : undefined;
      const legacy = !response && typeof message.text === 'string' && message.text.trim() ? message.text : undefined;
      if (!response && !legacy) continue;
      const answer = response ? { response } : { legacyAssistantText: legacy };
      const previous = turns.at(-1);
      if (previous && !previous.assistantOnly && !previous.response && !previous.legacyAssistantText) Object.assign(previous, answer);
      else turns.push({ id: turns.length + 1, state: 'answered', message: '', assistantOnly: true, ...answer });
    }
  }
  return turns;
}
