import { useCallback, useEffect, useRef, useState } from 'react';
import { View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import type { SavedFinancialChat } from '../models/SavedFinancialChat';
import type { FinancialChatClient } from '../services/FinancialChatClient';
import { savedChatTitle } from '../viewmodels/savedFinancialChat';

type Action = 'open' | 'rename' | 'delete';

export function SavedConversationsView({ client, onBack, onOpen, onNew, onRename, onDelete }: {
  client: FinancialChatClient; onBack: () => void; onOpen: (chat: SavedFinancialChat) => void;
  onNew: () => void; onRename: (id: string, title: string) => void; onDelete: (id: string) => void;
}) {
  const [selected, setSelected] = useState<string>();
  const [mode, setMode] = useState<'menu' | 'rename' | 'delete'>();
  const [title, setTitle] = useState('');
  const [busy, setBusy] = useState<Action>();
  const [error, setError] = useState<string>();
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), []);
  const load = useCallback((signal: AbortSignal) => client.listSaved(signal), [client]);
  const state = useLoadBoundary('financial-chat-history', load);
  const refresh = () => { if (!request.current) void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const available = state.data?.enabled === true;
  const item = available ? state.data?.sessions.find((row) => row.sessionId === selected) : undefined;
  const close = () => { if (!request.current) { setMode(undefined); setError(undefined); } };

  async function act(action: Action) {
    if (!item || request.current) return;
    const cleanTitle = savedChatTitle(title);
    if (action === 'rename' && !cleanTitle) return;
    const controller = new AbortController();
    request.current = controller;
    setBusy(action);
    setError(undefined);
    try {
      if (action === 'open') {
        const chat = await client.openSaved(item.sessionId, controller.signal);
        if (!controller.signal.aborted) onOpen(chat);
      } else if (action === 'rename' && cleanTitle) {
        await client.renameSaved(item.sessionId, cleanTitle, controller.signal);
        if (!controller.signal.aborted) {
          state.updateData((current) => ({ ...current, sessions: current.sessions.map((row) =>
            row.sessionId === item.sessionId ? { ...row, title: cleanTitle } : row) }));
          onRename(item.sessionId, cleanTitle);
          setMode(undefined);
          void state.refresh();
        }
      } else if (action === 'delete') {
        await client.deleteSaved(item.sessionId, controller.signal);
        if (!controller.signal.aborted) {
          state.updateData((current) => ({ ...current, sessions: current.sessions.filter((row) => row.sessionId !== item.sessionId) }));
          setMode(undefined);
          onDelete(item.sessionId);
          void state.refresh();
        }
      }
    } catch {
      if (!controller.signal.aborted) setError(action === 'open' ? 'Couldn’t open this conversation. It may no longer be available.'
        : action === 'rename' ? 'Couldn’t confirm the title change. Your entry is still here.' : 'Couldn’t confirm deletion. The conversation is still shown.');
    } finally {
      request.current = null;
      if (!controller.signal.aborted) setBusy(undefined);
    }
  }

  return <Screen backdrop="home" header={<ScreenHeader title="Saved conversations" onBack={busy ? undefined : onBack} />}
    refreshControl={busy ? undefined : refreshControl} footer={<ActionButton label="New chat" disabled={!!busy} onPress={onNew} />}>
    <LoadBoundary state={state} loadingLabel="Loading saved conversations" failureTitle="Couldn’t load saved conversations"
      empty={available && !state.data?.sessions.length} emptyTitle="No saved conversations" emptyMessage="Your saved conversations will appear here." onRetry={refresh}>
      {state.data?.enabled === false ? <FeedbackNotice title="Chat history isn’t retained" message="You can still continue a current chat." tone="info" /> :
        <View style={{ gap: spacing.sm }}>{state.data?.sessions.map((row) => <SheetAction key={row.sessionId} icon="history"
          label={row.title || 'Saved conversation'} hint={new Date(row.updatedAt).toLocaleDateString('en-ZA')}
          onPress={() => { if (!request.current) { setSelected(row.sessionId); setError(undefined); setMode('menu'); } }} />)}</View>}
    </LoadBoundary>
    {item && mode === 'menu' ? <BottomSheet visible title="Conversation actions" subtitle={item.title} onClose={close} dismissible={!busy}>
      <ActionButton label="Open conversation" busy={busy === 'open'} disabled={!!busy} onPress={() => { void act('open'); }} />
      <SheetAction label="Rename chat" icon="edit" onPress={() => { if (!busy) { setTitle(item.title); setError(undefined); setMode('rename'); } }} />
      <ActionButton label="Delete saved chat" variant="danger" disabled={!!busy} onPress={() => { setError(undefined); setMode('delete'); }} />
      {error ? <FeedbackNotice title={error} /> : null}
    </BottomSheet> : null}
    {item && mode === 'rename' ? <BottomSheet visible title="Rename chat" dismissible={!busy} onClose={close}
      footer={<ConfirmationActions confirmLabel="Save title" busy={!!busy} confirmDisabled={!savedChatTitle(title) || savedChatTitle(title) === item.title}
        onCancel={close} onConfirm={() => { void act('rename'); }} />}>
      <TextField label="Chat title" value={title} maxLength={70} disabled={!!busy} onChangeText={setTitle} />
      {error ? <FeedbackNotice title={error} /> : null}
    </BottomSheet> : null}
    {item && mode === 'delete' ? <ConfirmationSheet visible title="Delete saved conversation?" subtitle={item.title} confirmLabel="Delete chat"
      danger busy={!!busy} onCancel={close} onConfirm={() => { void act('delete'); }}>
      <FeedbackNotice title="This permanently deletes the saved conversation" message="It doesn’t delete other chats or drafts." tone="warning" />
      {error ? <FeedbackNotice title={error} /> : null}
    </ConfirmationSheet> : null}
  </Screen>;
}
