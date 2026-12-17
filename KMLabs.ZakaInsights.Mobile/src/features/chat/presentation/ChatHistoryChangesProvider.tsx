import { createContext, useContext, useState, type ReactNode } from 'react';
import { ChatHistoryChanges } from '../viewmodels/chatHistoryChanges';

const HistoryChanges = createContext<ChatHistoryChanges | null>(null);

export function ChatHistoryChangesProvider({ children }: { children: ReactNode }) {
  const [changes] = useState(() => new ChatHistoryChanges());
  return <HistoryChanges.Provider value={changes}>{children}</HistoryChanges.Provider>;
}

export function useChatHistoryChanges() {
  const changes = useContext(HistoryChanges);
  if (!changes) throw new Error('Chat history requires an authenticated workspace.');
  return changes;
}
