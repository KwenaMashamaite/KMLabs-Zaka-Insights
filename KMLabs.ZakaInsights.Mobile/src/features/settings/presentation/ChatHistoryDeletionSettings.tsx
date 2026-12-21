import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { usePreventRemove } from '@react-navigation/native';
import { ActionButton, SettingRow } from 'kmlabs.components.reactnative';
import { useEffect, useRef, useState } from 'react';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { CalendarDatePicker } from '../../../shared/components/CalendarDatePicker';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useChatHistoryChanges } from '../../chat/presentation/ChatHistoryChangesProvider';
import type { FinancialChatClient } from '../../chat/services/FinancialChatClient';
import { SettingsPanelFrame } from './SettingsPanelFrame';

const firstDay = '2000-01-01';
function localDate(date: Date) {
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'),
    String(date.getDate()).padStart(2, '0')].join('-');
}

export function ChatHistoryDeletionSettings({ client }: { client: FinancialChatClient }) {
  const changes = useChatHistoryChanges();
  const today = localDate(new Date());
  const [startDate, setStartDate] = useState(today);
  const [endDate, setEndDate] = useState(today);
  const [stage, setStage] = useState<'dates' | 'confirm' | 'start' | 'end'>();
  const [timeZone, setTimeZone] = useState('UTC');
  const [result, setResult] = useState<{ message: string; deleted: boolean }>();
  const [error, setError] = useState<string>();
  const [checkFailed, setCheckFailed] = useState(() => changes.needsReconciliation());
  const [busy, setBusy] = useState(false);
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), [client]);
  usePreventRemove(busy, () => {});

  async function readRemaining(signal: AbortSignal) {
    const history = await client.listSaved(signal);
    if (signal.aborted) return;
    if (!history.enabled) throw new Error('Saved history is unavailable.');
    changes.reconcile(history.sessions.map(({ sessionId }) => sessionId));
    setCheckFailed(changes.needsReconciliation());
  }

  async function retryCheck() {
    if (request.current) return;
    const controller = new AbortController();
    request.current = controller;
    setBusy(true);
    setError(undefined);
    try {
      await readRemaining(controller.signal);
    } catch {
      if (!controller.signal.aborted) setCheckFailed(true);
    } finally {
      request.current = null;
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  async function deleteRange() {
    if (request.current || changes.needsReconciliation() || stage !== 'confirm' || startDate > endDate) return;
    const controller = new AbortController();
    const { signal } = controller;
    request.current = controller;
    setBusy(true);
    setError(undefined);
    try {
      const before = await client.listSaved(signal);
      if (signal.aborted) return;
      if (!before.enabled) throw new Error('Saved history is unavailable.');
      changes.begin(before.sessions.map(({ sessionId }) => sessionId));
      let count: number;
      try {
        count = await client.deleteSavedRange(startDate, endDate, timeZone, signal);
      } finally {
        changes.finish();
      }
      if (signal.aborted) return;
      setStage(undefined);
      setResult({ deleted: count > 0, message: count === 0 ? 'No saved chats matched these dates.'
        : count === 1 ? 'Deleted 1 saved chat.' : `Deleted ${count} saved chats.` });
      if (count === 0) changes.discard();
      else {
        try {
          await readRemaining(signal);
        } catch {
          if (!signal.aborted) setCheckFailed(true);
        }
      }
    } catch {
      if (!signal.aborted) {
        const uncertain = changes.needsReconciliation();
        setError(uncertain ? 'Couldn’t confirm deletion. Check saved chats before trying again.' : 'Couldn’t check your saved chats. No deletion was requested.');
        setCheckFailed(uncertain);
        if (uncertain) setStage(undefined);
      }
    } finally {
      request.current = null;
      if (!signal.aborted) setBusy(false);
    }
  }

  function open() {
    if (request.current || checkFailed || changes.needsReconciliation()) return;
    let zone = 'UTC';
    try { zone = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'; } catch { /* UTC fallback. */ }
    const currentDate = zone === 'UTC' ? new Date().toISOString().slice(0, 10) : today;
    setTimeZone(zone);
    setStartDate(currentDate);
    setEndDate(currentDate);
    setResult(undefined);
    setError(undefined);
    setStage('dates');
  }

  return <SettingsPanelFrame title="Delete saved chats" description="Permanently delete saved conversations from a chosen date range."
    icon="calendar" blocked={busy} refresh={busy || !checkFailed ? undefined : retryCheck}>
    <SettingRow label="Delete chats by date" hint="Dates match each chat’s latest activity, not when it was started." stacked>
      <ActionButton label="Delete chats by date" icon="trash" variant="danger" disabled={busy || checkFailed} onPress={open} />
    </SettingRow>
    {result ? result.deleted ? <SuccessFeedback title={result.message} onShown={() => setResult(undefined)} />
      : <FeedbackNotice title={result.message} tone="info" /> : null}
    {checkFailed ? <FeedbackNotice title={error ?? 'Saved chats need checking'} tone="warning" busy={busy}
      actionLabel="Check saved chats" onAction={() => { void retryCheck(); }} /> : null}
    {stage === 'dates' ? <BottomSheet visible title="Delete saved chats by date"
      subtitle={`Dates match each chat’s latest activity in ${timeZone}. Both dates are included.`}
      onClose={() => setStage(undefined)}
      footer={<SheetConfirmationAction confirmLabel="Review deletion" confirmDisabled={startDate > endDate}
        onConfirm={() => setStage('confirm')} />}>
      <SheetAction label="Start date" hint={startDate} icon="calendar" onPress={() => setStage('start')} />
      <SheetAction label="End date" hint={endDate} icon="calendar" onPress={() => setStage('end')} />
      {startDate > endDate ? <FeedbackNotice title="End date must be on or after the start date" tone="warning" /> : null}
    </BottomSheet> : null}
    {stage === 'start' || stage === 'end' ? <CalendarDatePicker
      value={stage === 'start' ? startDate : endDate} start={firstDay} end={today > endDate ? today : endDate}
      onClose={() => setStage('dates')} onSelect={stage === 'start' ? setStartDate : setEndDate} /> : null}
    {stage === 'confirm' ? <ConfirmationSheet visible danger title="Permanently delete saved chats?"
      subtitle={`${startDate === endDate ? startDate : `${startDate} to ${endDate}`} (inclusive, ${timeZone}).`}
      confirmLabel="Delete saved chats" busy={busy}
      onCancel={() => { if (!request.current) { setError(undefined); setStage('dates'); } }}
      onConfirm={() => { void deleteRange(); }}>
      <FeedbackNotice title="Matches latest activity, not creation date" tone="warning"
        message="Other chats, unsent drafts and your retention setting are unchanged." />
      {error ? <FeedbackNotice title={error} /> : null}
    </ConfirmationSheet> : null}
  </SettingsPanelFrame>;
}
