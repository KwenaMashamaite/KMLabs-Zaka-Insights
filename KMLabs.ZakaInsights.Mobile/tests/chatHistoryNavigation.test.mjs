import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { ChatHistoryChanges } from '../src/features/chat/viewmodels/chatHistoryChanges.ts';
import { formatSavedChatDate } from '../src/features/chat/viewmodels/formatSavedChatDate.ts';

const source = (file) => readFileSync(new URL('../src/features/' + file, import.meta.url), 'utf8');

test('chat opens a shared picker without replacing the workspace or exposing range deletion', () => {
  const workspace = source('chat/presentation/FinancialChatView.tsx');
  const picker = source('chat/presentation/SavedConversationsView.tsx');
  assert.match(workspace, /<ChatTopBar title=\{chatTitle\} onNewChat=\{openNewChat\} onOpenList=\{openSavedChats\}/);
  assert.match(workspace, /\{historyOpen \? <SavedConversationsView/);
  assert.doesNotMatch(workspace, /if \(historyOpen\) return/);
  assert.match(picker, /<ChatSessionSheet activeId=/);
  assert.match(picker, /<ConfirmationSheet visible title="Delete saved conversation\?"/);
  assert.doesNotMatch(picker, /deleteSavedRange|Delete chats by date|label="New chat"/);
});

test('Settings places the date range alongside retention and requires a confirmation before writing', () => {
  const settings = source('settings/presentation/SettingsWorkspace.tsx');
  const range = source('settings/presentation/ChatHistoryDeletionSettings.tsx');
  assert.match(settings, /child === 'history' && !features.has\('PersistentChatHistory'\)/);
  assert.match(settings, /show\('chatRetention'\).*<ChatHistoryDeletionSettings/);
  assert.match(range, /stage !== 'confirm' \|\| startDate > endDate/);
  assert.match(range, /client.deleteSavedRange\(startDate, endDate, timeZone, signal\)/);
  assert.doesNotMatch(range.slice(range.indexOf('async function retryCheck'), range.indexOf('async function deleteRange')), /deleteSavedRange/);
});

test('reconciliation only reports confirmed removals for the same authenticated workspace', () => {
  const changes = new ChatHistoryChanges();
  const isolated = new ChatHistoryChanges();
  const updates = [];
  const off = changes.subscribe((ids) => updates.push([...ids]));
  changes.begin(['deleted', 'kept']);
  changes.reconcile([]); // Ignore a read while the write is in flight.
  assert.deepEqual(updates, []);
  assert.equal(changes.needsReconciliation('deleted'), true);
  assert.equal(changes.needsReconciliation('unrelated'), false);
  assert.equal(isolated.needsReconciliation(), false);
  changes.finish();
  changes.reconcile(['kept', 'new']);
  assert.deepEqual(updates, [['deleted']]);
  assert.equal(changes.needsReconciliation(), false);
  changes.reconcile([]);
  assert.deepEqual(updates, [['deleted']]);
  off();
});

test('saved chat dates distinguish today and yesterday from older days', () => {
  const now = new Date(2026, 11, 17, 10, 30);
  assert.match(formatSavedChatDate(new Date(2026, 11, 17, 8, 20).toISOString(), now), /^Today, 08:20$/);
  assert.match(formatSavedChatDate(new Date(2026, 11, 16, 8, 20).toISOString(), now), /^Yesterday, 08:20$/);
  assert.match(formatSavedChatDate(new Date(2026, 11, 10, 8, 20).toISOString(), now), /10.*Dec.*2026/);
  assert.equal(formatSavedChatDate('invalid', now), '');
});
