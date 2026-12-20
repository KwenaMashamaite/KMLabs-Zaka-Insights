import { ErrorState } from '../../../shared/feedback/ErrorState';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { ChatSessionSheet, type ChatSessionListEntry } from 'kmlabs.components.reactnative';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Alert } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { SavedFinancialChat } from '../models/SavedFinancialChat';
import type { FinancialChatClient } from '../services/FinancialChatClient';
import { savedChatTitle } from '../viewmodels/savedFinancialChat';
import { formatSavedChatDate } from '../viewmodels/formatSavedChatDate';

export function SavedConversationsView({ client, activeId, onClose, onOpen, onRename, onDelete }: {
  client: FinancialChatClient;
  activeId: string | null;
  onClose: () => void;
  onOpen: (chat: SavedFinancialChat) => void;
  onRename: (id: string, title: string) => void;
  onDelete: (id: string) => void;
}) {
  const [query, setQuery] = useState('');
  const [historyKey, setHistoryKey] = useState(0);
  const [deleteTarget, setDeleteTarget] = useState<ChatSessionListEntry>();
  const [busy, setBusy] = useState(false);
  const [deleteError, setDeleteError] = useState(false);
  const flight = useRef<AbortController | null>(null);
  useEffect(() => () => flight.current?.abort(), [client]);

  const load = useCallback((signal: AbortSignal) => client.listSaved(signal), [client]);
  const state = useLoadBoundary('financial-chat-history', load);
  const rows = state.data?.sessions.map((row) => ({
    id: row.sessionId, title: row.title || 'Saved conversation', updatedAt: row.updatedAt,
  })) ?? [];
  const search = query.trim().toLocaleLowerCase();

  async function act(action: 'open' | 'rename' | 'delete', id: string, title?: string) {
    if (flight.current || !state.data?.enabled) return false;
    const controller = new AbortController();
    const { signal } = controller;
    flight.current = controller;
    setBusy(true);
    setDeleteError(false);
    try {
      if (action === 'open') {
        const chat = await client.openSaved(id, signal);
        if (signal.aborted) return false;
        onOpen(chat);
      } else if (action === 'rename' && title) {
        await client.renameSaved(id, title, signal);
        if (signal.aborted) return false;
        state.updateData((previous) => ({ ...previous, sessions: previous.sessions.map((row) =>
          row.sessionId === id ? { ...row, title } : row) }));
        onRename(id, title);
      } else if (action === 'delete') {
        await client.deleteSaved(id, signal);
        if (signal.aborted) return false;
        state.updateData((previous) => ({ ...previous, sessions: previous.sessions.filter((row) => row.sessionId !== id) }));
        setDeleteTarget(undefined);
        onDelete(id);
      }
      return true;
    } catch {
      if (!signal.aborted) {
        if (action === 'delete') setDeleteError(true);
        else Alert.alert(action === 'open' ? 'Couldn’t open this conversation' : 'Couldn’t confirm the title change',
          action === 'open' ? 'It may no longer be available. Try opening your chats again.' : 'Your saved conversation is still shown.');
      }
      return false;
    } finally {
      flight.current = null;
      if (!signal.aborted) setBusy(false);
    }
  }

  const close = () => {
    if (!flight.current) onClose();
    else setHistoryKey((key) => key + 1);
  };
  if (state.failure && !state.data) return <BottomSheet visible title="Your chats" onClose={close}>
    <ErrorState error={state.failure} title="Couldn’t load saved conversations"
      busy={state.activity !== 'idle'} onRetry={() => void state.refresh()} />
  </BottomSheet>;
  if (state.data?.enabled === false) return <BottomSheet visible title="Your chats" onClose={close}>
    <EmptyState icon="chat" title="Chat history isn’t retained" message="You can still continue your current chat." />
  </BottomSheet>;

  if (deleteTarget) return <ConfirmationSheet visible title="Delete saved conversation?" subtitle={deleteTarget.title}
      confirmLabel="Delete chat" danger busy={busy} onCancel={() => {
        if (!flight.current) { setDeleteTarget(undefined); setDeleteError(false); }
      }} onConfirm={() => { void act('delete', deleteTarget.id); }}>
      <FeedbackNotice title="This permanently deletes the saved conversation" message="It doesn’t delete other chats or drafts." tone="warning" />
      {deleteError ? <FeedbackNotice title="Couldn’t confirm deletion" message="The conversation is still shown." /> : null}
    </ConfirmationSheet>;

  return <ChatSessionSheet activeId={activeId} key={historyKey} formatDate={formatSavedChatDate} isLoading={state.data === null}
      onClose={close} onOpen={(id) => { void act('open', id); }}
      onRename={(id, draft) => {
        const title = savedChatTitle(draft);
        if (!title || title === rows.find((row) => row.id === id)?.title) return Promise.resolve(!!title);
        return act('rename', id, title);
      }}
      onDelete={(target) => { if (!flight.current) setDeleteTarget(target); }}
      onSearch={setQuery} search={query}
      sessions={rows.filter((row) => !search || row.title.toLocaleLowerCase().includes(search))} totalCount={rows.length} />;
}
