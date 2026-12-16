import { StructuredChatAnswer } from './StructuredChatAnswer';
import type { FinancialDestination } from '../models/FinancialChatAnswer';
import { useCallback, useEffect, useMemo, useRef, useState, useSyncExternalStore } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { FinancialChatClient } from '../services/FinancialChatClient';
import { FinancialConversation } from '../viewmodels/FinancialConversation';

const prompts = ['Where did my money go last month?', 'How is my budget doing?', 'Compare my last two months of spending.'];

export function FinancialChatView({ client, onBack, onRelated }: { client: FinancialChatClient; onBack: () => void; onRelated: (destination: FinancialDestination) => void }) {
  const { colors } = useAppTheme();
  const conversation = useMemo(() => new FinancialConversation((prompt, session, signal) => client.send(prompt, session, signal)), [client]);
  const turns = useSyncExternalStore(conversation.subscribe, conversation.snapshot, conversation.snapshot);
  const [draft, setDraft] = useState('');
  const [newChat, setNewChat] = useState(false);
  const scroll = useRef<ScrollView>(null);
  const last = turns[turns.length - 1];
  const waiting = last?.state === 'waiting';
  const needsAction = last?.state === 'failed' || last?.state === 'stopped';
  const getSettings = useCallback((signal: AbortSignal) => client.getHistoryAvailability(signal), [client]);
  const settings = useLoadBoundary('chat-preferences', getSettings);
  const refresh = () => { void settings.refresh(); };
  const refreshControl = useLoadRefreshControl(settings.activity, refresh);
  useEffect(() => () => { conversation.stop(); }, [conversation]);

  function send() {
    if (!draft.trim() || waiting || needsAction) return;
    const message = draft;
    setDraft('');
    void conversation.submit(message);
  }

  return (
    <Screen backdrop="home" scroll={false} header={<ScreenHeader title="Financial chat"
      subtitle="Ask about your ZakaInsights data" onBack={onBack}
      action={turns.length || draft ? <ActionButton label="New chat" variant="secondary" onPress={() => setNewChat(true)} /> : undefined} />}
      footer={<View style={styles.composer}>
        <View style={styles.input}><TextField label="Message" placeholder="Ask about your finances" value={draft} multiline
          disabled={waiting || needsAction} onChangeText={setDraft} inputStyle={styles.textInput} /></View>
        <ActionButton label={waiting ? 'Stop' : 'Send'} icon={waiting ? 'close' : undefined} disabled={!waiting && (!draft.trim() || needsAction)}
          onPress={waiting ? conversation.stop : send} />
      </View>}>
      <ScrollView ref={scroll} refreshControl={refreshControl} contentContainerStyle={styles.stack}
        keyboardShouldPersistTaps="handled" onContentSizeChange={() => { if (turns.length) scroll.current?.scrollToEnd(); }}>
        {settings.data === false ? <FeedbackNotice title="Chat history is not retained" tone="info"
          message="This conversation is available in the current chat." /> : null}
        {settings.failure ? <FeedbackNotice title="Couldn’t check chat history settings" tone="info"
          actionLabel="Try again" onAction={refresh} /> : null}
        {!turns.length ? <Panel style={styles.stack}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>What would you like to know?</Text>
          {prompts.map((prompt) => <SheetAction key={prompt} label={prompt} icon="info" onPress={() => setDraft(prompt)} />)}
        </Panel> : null}
        {turns.map((turn) => <View key={turn.id} style={styles.stack}>
          <Panel style={styles.user}><Text style={[typography.caption, { color: colors.muted }]}>You</Text>
            <Text selectable style={[typography.body, { color: colors.text }]}>{turn.message}</Text></Panel>
          {turn.state === 'answered' && turn.response ? <StructuredChatAnswer answer={turn.response} onOpen={onRelated} /> : null}
          {turn.state === 'waiting' ? <FeedbackNotice title="Waiting for a response…" tone="info" /> : null}
          {turn.state === 'failed' || turn.state === 'stopped' ? <>
            <FeedbackNotice title={turn.state === 'stopped' ? 'Stopped waiting' : turn.statusCode === 403 || turn.statusCode === 401
              ? 'Financial chat is unavailable for this account' : turn.statusCode === 0 ? 'Connection unavailable' : 'Couldn’t get a response'}
              message={turn.state === 'stopped' || turn.statusCode === 0 || turn.statusCode == null
                ? 'No reply was received. Retrying sends this message again.' : 'Your message is still here.'} />
            <View style={styles.actions}>
              <ActionButton label="Retry" variant="secondary" onPress={() => void conversation.retry()} />
              <ActionButton label="Edit message" variant="secondary" onPress={() => setDraft(conversation.edit() ?? draft)} />
            </View>
          </> : null}
        </View>)}
      </ScrollView>
      <ConfirmationSheet visible={newChat} title="Start a new chat?" subtitle="The current conversation and any unsent draft will be cleared from this view."
        confirmLabel="New chat" onCancel={() => setNewChat(false)} onConfirm={() => { conversation.newChat(); setDraft(''); setNewChat(false); }} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md, paddingBottom: spacing.sm }, composer: { flexDirection: 'row', gap: spacing.sm, alignItems: 'center' },
  input: { flexGrow: 1, flexShrink: 1, minWidth: 0 }, textInput: { minHeight: 40, maxHeight: 96 },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm }, user: { alignSelf: 'flex-end', gap: spacing.xs, maxWidth: '92%' },
});
