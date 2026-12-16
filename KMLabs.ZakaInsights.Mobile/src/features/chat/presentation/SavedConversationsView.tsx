import { ChatSessionRow } from 'kmlabs.components.reactnative';
import { useCallback, useEffect, useRef, useState } from 'react';
import { View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { CalendarDatePicker } from '../../../shared/components/CalendarDatePicker';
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

type Action = 'open' | 'rename' | 'delete' | 'range';

function localDate(date: Date) {
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'),
    String(date.getDate()).padStart(2, '0')].join('-');
}

export function SavedConversationsView({ client, onBack, onOpen, onNew, onRename, onDelete, onHistoryReconciled }: {
  client: FinancialChatClient; onBack: () => void; onOpen: (chat: SavedFinancialChat) => void;
  onNew: () => void; onRename: (id: string, title: string) => void; onDelete: (id: string) => void;
  onHistoryReconciled: (removed: ReadonlySet<string>) => void;
}) {
  const today = localDate(new Date());
  const firstDay = '2000-01-01';
  const [startDate, setStartDate] = useState(today);
  const [endDate, setEndDate] = useState(today);
  const [rangeStage, setRangeStage] = useState<'dates' | 'confirm' | 'start' | 'end'>();
  const [timeZone, setTimeZone] = useState('UTC');
  const [rangeResult, setRangeResult] = useState<string>();
  const [refreshFailed, setRefreshFailed] = useState(false);
  const [selected, setSelected] = useState<string>();
  const [mode, setMode] = useState<'menu' | 'rename' | 'delete'>();
  const [title, setTitle] = useState('');
  const [busy, setBusy] = useState<Action>();
  const [error, setError] = useState<string>();
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), []);
  const load = useCallback((signal: AbortSignal) => client.listSaved(signal), [client]);
  const state = useLoadBoundary('financial-chat-history', load);
  const refresh = () => {
    if (request.current) return;
    if (refreshFailed) void reconcileRange();
    else void state.refresh();
  };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const available = state.data?.enabled === true;
  const item = available ? state.data?.sessions.find((row) => row.sessionId === selected) : undefined;
  const close = () => { if (!request.current) { setMode(undefined); setError(undefined); } };

  async function loadAfterRange(signal: AbortSignal) {
    const history = await client.listSaved(signal);
    if (signal.aborted) return;
    if (!history.enabled) throw new Error('Saved history is unavailable.');
    const remaining = new Set(history.sessions.map((row) => row.sessionId));
    const removed = new Set(state.data?.sessions.map((row) => row.sessionId).filter((id) => !remaining.has(id)));
    state.updateData(() => history);
    onHistoryReconciled(removed);
    setRefreshFailed(false);
  }

  async function reconcileRange() {
    if (request.current) return;
    const controller = new AbortController();
    request.current = controller;
    setBusy('range');
    try {
      await loadAfterRange(controller.signal);
    } catch {
      if (!controller.signal.aborted) setRefreshFailed(true);
    } finally {
      request.current = null;
      if (!controller.signal.aborted) setBusy(undefined);
    }
  }

  async function deleteRange() {
    if (!available || request.current || rangeStage !== 'confirm' || startDate > endDate) return;
    const controller = new AbortController();
    request.current = controller;
    setBusy('range');
    setError(undefined);
    try {
      const count = await client.deleteSavedRange(startDate, endDate, timeZone, controller.signal);
      if (controller.signal.aborted) return;
      setRangeStage(undefined);
      setRangeResult(count === 0 ? 'No saved chats matched these dates.'
        : count === 1 ? 'Deleted 1 saved chat.' : `Deleted ${count} saved chats.`);
      if (count > 0) {
        try {
          await loadAfterRange(controller.signal);
        } catch {
          if (!controller.signal.aborted) setRefreshFailed(true);
        }
      }
    } catch {
      if (!controller.signal.aborted) {
        setError('Couldn’t confirm deletion. Refresh history before trying again.');
        setRefreshFailed(true);
      }
    } finally {
      request.current = null;
      if (!controller.signal.aborted) setBusy(undefined);
    }
  }

  function beginRange() {
    if (!available || request.current || refreshFailed) return;
    let zone = 'UTC';
    try { zone = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'; } catch { /* Explicit UTC fallback. */ }
    const currentDate = zone === 'UTC' ? new Date().toISOString().slice(0, 10) : today;
    setTimeZone(zone);
    setStartDate(currentDate);
    setEndDate(currentDate);
    setRangeResult(undefined);
    setError(undefined);
    setRangeStage('dates');
  }

  async function act(action: Exclude<Action, 'range'>) {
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

  return <Screen backdrop="home" header={<ScreenHeader title="Saved conversations" description="Reopen, rename or remove conversations you’ve kept." onBack={busy ? undefined : onBack} />}
    refreshControl={busy ? undefined : refreshControl} footer={<ActionButton label="New chat" disabled={!!busy} onPress={onNew} />}>
    {available ? <ActionButton label="Delete chats by date" variant="secondary" disabled={!!busy || refreshFailed} onPress={beginRange} /> : null}
    {rangeResult ? <FeedbackNotice title={rangeResult} tone="info" /> : null}
    {refreshFailed ? <FeedbackNotice title="Saved chats need refreshing" tone="warning"
      actionLabel="Retry refresh" onAction={refresh} /> : null}
    <LoadBoundary state={state} loadingLabel="Loading saved conversations" failureTitle="Couldn’t load saved conversations"
      empty={available && !state.data?.sessions.length} emptyTitle="No saved conversations" emptyMessage="Your saved conversations will appear here." onRetry={refresh}>
      {state.data?.enabled === false ? <FeedbackNotice title="Chat history isn’t retained" message="You can still continue a current chat." tone="info" /> :
        <View style={{ gap: spacing.sm }}>{state.data?.sessions.map((row) => <ChatSessionRow key={row.sessionId}
          title={row.title || 'Saved conversation'} detail={new Date(row.updatedAt).toLocaleDateString('en-ZA')}
          onOpen={() => { if (!request.current && !refreshFailed) { setSelected(row.sessionId); setError(undefined); setMode('menu'); } }} />)}</View>}
    </LoadBoundary>
    {rangeStage === 'dates' ? <BottomSheet visible title="Delete saved chats by date"
      subtitle={`Dates match each chat’s latest activity in ${timeZone}. Both dates are included.`}
      onClose={() => setRangeStage(undefined)}
      footer={<ConfirmationActions confirmLabel="Review deletion" confirmDisabled={startDate > endDate}
        onCancel={() => setRangeStage(undefined)} onConfirm={() => setRangeStage('confirm')} />}>
      <SheetAction label="Start date" hint={startDate} icon="calendar" onPress={() => setRangeStage('start')} />
      <SheetAction label="End date" hint={endDate} icon="calendar" onPress={() => setRangeStage('end')} />
      {startDate > endDate ? <FeedbackNotice title="End date must be on or after the start date" tone="warning" /> : null}
      {error ? <FeedbackNotice title={error} /> : null}
    </BottomSheet> : null}
    {rangeStage === 'start' || rangeStage === 'end' ? <CalendarDatePicker
      value={rangeStage === 'start' ? startDate : endDate} start={firstDay} end={today > endDate ? today : endDate}
      onClose={() => setRangeStage('dates')} onSelect={rangeStage === 'start' ? setStartDate : setEndDate} /> : null}
    {rangeStage === 'confirm' ? <ConfirmationSheet visible danger title="Permanently delete saved chats?"
      subtitle={`${startDate === endDate ? startDate : `${startDate} to ${endDate}`} (inclusive, ${timeZone}).`}
      confirmLabel="Delete saved chats" busy={busy === 'range'} confirmDisabled={!!error}
      onCancel={() => { if (!busy) { setError(undefined); setRangeStage('dates'); } }}
      onConfirm={() => { void deleteRange(); }}>
      <FeedbackNotice title="Matches latest activity, not creation date" tone="warning"
        message="Other chats, unsent drafts and your retention setting are unchanged." />
      {error ? <FeedbackNotice title={error} /> : null}
    </ConfirmationSheet> : null}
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
