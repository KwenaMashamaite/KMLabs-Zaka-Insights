import { StateText } from '../../../shared/feedback/StateText';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { ChatComposerLayout, ChatImagePreview, MessageBubble } from 'kmlabs.components.reactnative';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { financialChatProductName } from '../models/financialChatIdentity';
import { canPasteChatImage, pasteChatImage } from '../services/pasteChatImage';
import { useFocusEffect } from '@react-navigation/native';
import { LegacyAssistantText } from './LegacyAssistantText';
import { ChatIconButton } from './ChatIconButton';
import { ChatDictationOverlay } from './ChatDictationOverlay';
import { appendChatDictation, planChatDictation } from '../models/chatDictation';
import { SavedConversationsView } from './SavedConversationsView';
import { useChatHistoryChanges } from './ChatHistoryChangesProvider';
import { savedTranscriptTurns } from '../viewmodels/savedFinancialChat';
import type { SavedFinancialChat } from '../models/SavedFinancialChat';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { pickChatAttachments } from '../services/pickChatAttachments';
import type { ChatAttachment } from '../models/ChatAttachment';
import { maximumChatImages } from '../viewmodels/chatAttachments';
import { StructuredChatAnswer } from './StructuredChatAnswer';
import type { FinancialChatRecordDestination, FinancialDestination } from '../models/FinancialChatAnswer';
import { useCallback, useEffect, useMemo, useRef, useState, useSyncExternalStore } from 'react';
import { ActivityIndicator, AppState, Image, ScrollView, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ChatTopBar } from './ChatTopBar';
import { readChatActivityPreference } from '../services/chatActivityPreference';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { FinancialChatClient } from '../services/FinancialChatClient';
import { financialConversationSession } from '../viewmodels/financialConversationSession';
import { resolveFinancialChatOpening } from '../viewmodels/resolveFinancialChatOpening';

export function FinancialChatView({ client, onRelated, onOpenRecord }: { client: FinancialChatClient; onRelated: (destination: FinancialDestination) => void;
  onOpenRecord?: (destination: FinancialChatRecordDestination) => Promise<boolean> }) {
  const { colors } = useAppTheme();
  const changes = useChatHistoryChanges();
  const [showActivity, setShowActivity] = useState(false);
  const [assistantName, setAssistantName] = useState(financialChatProductName);

  useEffect(() => {
    const request = new AbortController();
    setAssistantName(financialChatProductName);
    void client.getIdentity(request.signal).then((name) => {
      if (!request.signal.aborted) setAssistantName(name);
    }).catch(() => {});
    return () => request.abort();
  }, [client]);
  const { conversation, activity: showActivityRef } = useMemo(() => financialConversationSession(client), [client]);
  useFocusEffect(useCallback(() => {
    const controller = new AbortController();
    void client.getFollowUpMode(controller.signal).then((mode) => {
      if (!controller.signal.aborted) conversation.followUpMode(mode);
    }).catch(() => {});
    return () => controller.abort();
  }, [client, conversation]));

  useFocusEffect(useCallback(() => {
    let active = true;
    void readChatActivityPreference().then((value) => {
      if (!active) return;
      showActivityRef.current = value;
      setShowActivity(value);
    }).catch(() => {});
    return () => { active = false; };
  }, [showActivityRef]));

  const turns = useSyncExternalStore(conversation.subscribe, conversation.snapshot, conversation.snapshot);
  const pending = useSyncExternalStore(conversation.subscribe, conversation.pendingSnapshot, conversation.pendingSnapshot);
  const [draft, setDraft] = useState('');
  const approvalFlight = useRef<AbortController | undefined>(undefined);
  const [decidingApproval, setDecidingApproval] = useState(false);
  useEffect(() => () => approvalFlight.current?.abort(), [client]);
  const [dictationSeconds, setDictationSeconds] = useState<number | null>(null);
  const [dictationOpen, setDictationOpen] = useState(false);
  useEffect(() => {
    const controller = new AbortController();
    void client.getDictationMaximumSeconds(controller.signal).then((limit) => {
      if (!controller.signal.aborted) setDictationSeconds(limit);
    }).catch(() => { if (!controller.signal.aborted) setDictationSeconds(null); });
    return () => controller.abort();
  }, [client]);
  const [images, setImages] = useState<ChatAttachment[]>([]);
  const currentDraft = useRef(draft);
  currentDraft.current = draft;
  const currentImages = useRef(images);
  currentImages.current = images;
  const dictationStartImages = useRef<readonly ChatAttachment[] | null>(null);
  const [attachOpen, setAttachOpen] = useState(false);
  const [picking, setPicking] = useState(false);
  const [attachError, setAttachError] = useState<string>();
  const [preview, setPreview] = useState<ChatAttachment>();
  const [previewFailed, setPreviewFailed] = useState(false);
  const pickerFlight = useRef(false);
  const [historyOpen, setHistoryOpen] = useState(false);
  const currentHistoryOpen = useRef(historyOpen);
  currentHistoryOpen.current = historyOpen;
  const openingIntent = useRef(0);
  const [openingRetry, setOpeningRetry] = useState(0);
  const [openingChat, setOpeningChat] = useState(false);
  const [openingError, setOpeningError] = useState(false);
  const [activeSaved, setActiveSaved] = useState<{ id: string; title: string }>();
  const [savedPosition, rememberChat] = useWorkspacePosition<string | null | undefined>('savedChat', undefined);
  const resumeChat = useRef(savedPosition);
  const [newChat, setNewChat] = useState(false);
  const [checkingDeletedChats, setCheckingDeletedChats] = useState(false);
  const [deletedChatsCheckFailed, setDeletedChatsCheckFailed] = useState(false);
  const [deletedChatsRetry, setDeletedChatsRetry] = useState(0);
  const discardDeleted = useCallback((removed: ReadonlySet<string>) => {
    const id = conversation.activeSessionId();
    setActiveSaved((active) => active && removed.has(active.id) ? undefined : active);
    if (id && removed.has(id)) {
      ++openingIntent.current;
      conversation.newChat();
      resumeChat.current = undefined;
      rememberChat(null);
    }
  }, [conversation, rememberChat]);
  useEffect(() => changes.subscribe(discardDeleted), [changes, discardDeleted]);
  useFocusEffect(useCallback(() => {
    if (!changes.needsReconciliation()) {
      setCheckingDeletedChats(false);
      setDeletedChatsCheckFailed(false);
      return;
    }
    const controller = new AbortController();
    setCheckingDeletedChats(true);
    setDeletedChatsCheckFailed(false);
    void client.listSaved(controller.signal).then((history) => {
      if (controller.signal.aborted) return;
      if (!history.enabled) {
        setDeletedChatsCheckFailed(true);
        return;
      }
      changes.reconcile(history.sessions.map(({ sessionId }) => sessionId));
      setDeletedChatsCheckFailed(changes.needsReconciliation());
    }).catch(() => {
      if (!controller.signal.aborted) setDeletedChatsCheckFailed(true);
    }).finally(() => {
      if (!controller.signal.aborted) setCheckingDeletedChats(false);
    });
    return () => controller.abort();
  }, [changes, client, deletedChatsRetry]));
  const scroll = useRef<ScrollView>(null);
  const last = turns[turns.length - 1];
  const waiting = last?.state === 'waiting';
  const restricted = last?.state === 'failed' && (last.statusCode === 401 || last.statusCode === 403);
  const needsAction = (last?.state === 'failed' || last?.state === 'stopped') && !last.writeRetryBlocked;
  const getSettings = useCallback((signal: AbortSignal) => client.getHistoryAvailability(signal), [client]);
  const settings = useLoadBoundary('chat-preferences', getSettings);
  const refresh = () => { void settings.refresh(); };
  const refreshControl = useLoadRefreshControl(settings.activity, refresh);
  const clearPreviews = useCallback(() => { conversation.clearSentPreviews(); setPreview(undefined); }, [conversation]);
  useFocusEffect(useCallback(() => clearPreviews, [clearPreviews]));
  useFocusEffect(useCallback(() => {
    const controller = new AbortController();
    const intent = openingIntent.current;
    const safe = () => {
      const currentTurns = conversation.snapshot();
      const tail = currentTurns[currentTurns.length - 1];
      return intent === openingIntent.current && !currentDraft.current.trim() && !currentImages.current.length
        && !currentTurns.length && !conversation.pendingSnapshot().length && !currentHistoryOpen.current && !pickerFlight.current && !dictationStartImages.current && (!tail || tail.state === 'answered');
    };
    if (!safe()) return () => controller.abort();
    setOpeningChat(true);
    setOpeningError(false);
    void resolveFinancialChatOpening(client, controller.signal, safe, resumeChat.current).then((outcome) => {
      if (controller.signal.aborted || !safe()) return;
      if (outcome.type === 'new') {
        conversation.newChat();
        setActiveSaved(undefined);
        resumeChat.current = undefined;
        rememberChat(null);
      } else if (outcome.type === 'last' && conversation.resume(outcome.chat.sessionId, savedTranscriptTurns(outcome.chat))) {
        setActiveSaved({ id: outcome.chat.sessionId, title: outcome.chat.title });
        resumeChat.current = undefined;
        rememberChat(outcome.chat.sessionId);
      } else if (outcome.type === 'error') {
        setOpeningError(true);
      }
    }).finally(() => {
      if (!controller.signal.aborted) setOpeningChat(false);
    });
    return () => { controller.abort(); setOpeningChat(false); };
  }, [client, conversation, openingRetry, rememberChat]));
  useEffect(() => {
    const sub = AppState.addEventListener('change', (state) => { if (state !== 'active') clearPreviews(); });
    return () => sub.remove();
  }, [clearPreviews]);

  async function decideApproval(approve: boolean) {
    const approval = last?.approval;
    if (!approval || approvalFlight.current || approval.sessionId !== conversation.activeSessionId()) return;
    if (Date.parse(approval.expiresAt) <= Date.now()) {
      conversation.finishApproval(approval.id, 'This proposal expired. Ask again for a new proposal.');
      return;
    }
    const controller = new AbortController();
    approvalFlight.current = controller;
    setDecidingApproval(true);
    try {
      const result = await client.decideWriteWithDestination(approval.id, approval.sessionId, approve, controller.signal);
      if (!controller.signal.aborted) conversation.finishApproval(approval.id, result.status === 'applied' ? 'Change applied.'
        : result.status === 'rejected' ? 'Change rejected.' : 'This proposal is no longer available. Ask again for a new proposal.',
        result.destination ? [result.destination] : []);
    } catch {
      if (!controller.signal.aborted) conversation.finishApproval(approval.id, 'Couldn’t confirm the outcome. Check the record before trying again.');
    } finally {
      approvalFlight.current = undefined;
      if (!controller.signal.aborted) setDecidingApproval(false);
    }
  }

  async function decideGroup(approve: boolean) {
    const group = last?.approvalGroup;
    if (!group || approvalFlight.current || group.sessionId !== conversation.activeSessionId()) return;
    if (group.items.some(item => Date.parse(item.expiresAt) <= Date.now())) {
      conversation.finishApprovalGroup(group.id, 'This group expired. Ask again for a new proposal.');
      return;
    }
    const controller = new AbortController();
    approvalFlight.current = controller;
    setDecidingApproval(true);
    try {
      const outcome = await client.decideWriteGroup(group.id, group.sessionId, group.items.map(item => item.id), approve, controller.signal);
      if (controller.signal.aborted) return;
      const results = outcome.items.map(item => {
        const proposal = group.items.find(value => value.id === item.id);
        const status = item.status === 'applied' ? 'Applied' : item.status === 'rejected' ? 'Rejected'
          : item.status === 'unavailable' ? 'Not applied' : 'Outcome unknown; check record';
        return `${proposal?.operation ?? 'Operation'} (${proposal?.target ?? 'record'}): ${status}`;
      });
      conversation.finishApprovalGroup(group.id, outcome.decision === 'accepted' ? 'Group approved. Check each operation’s result.'
        : outcome.decision === 'rejected' ? 'Group rejected. No changes were applied.' : 'This group is no longer available.', results,
        outcome.items.flatMap(item => item.status === 'applied' && item.destination ? [item.destination] : []));
    } catch {
      if (!controller.signal.aborted) conversation.finishApprovalGroup(group.id, 'Couldn’t confirm the group outcome. Check the records before trying again.');
    } finally {
      approvalFlight.current = undefined;
      if (!controller.signal.aborted) setDecidingApproval(false);
    }
  }

  function send() {
    if (conversation.activeSessionId() && changes.needsReconciliation(conversation.activeSessionId())) return;
    if (approvalFlight.current) return;
    if ((!draft.trim() && !images.length) || checkingDeletedChats || (deletedChatsCheckFailed && !!conversation.activeSessionId() && changes.needsReconciliation(conversation.activeSessionId())) || !conversation.canSubmit() || needsAction || pickerFlight.current) return;
    ++openingIntent.current;
    const message = draft;
    setDraft('');
    void conversation.submit(message, images);
    setImages([]);
    setAttachError(undefined);
  }

  async function pick() {
    if (pickerFlight.current || images.length >= maximumChatImages) return;
    pickerFlight.current = true;
    setPicking(true);
    setAttachError(undefined);
    setAttachOpen(false);
    try {
      const selected = await pickChatAttachments(maximumChatImages - images.length);
      setImages((current) => [...current, ...selected.images].slice(0, maximumChatImages));
      if (selected.rejected) setAttachError(selected.rejected + ' image(s) weren’t added. Use PNG, JPEG, WebP or GIF, up to 4 MiB each and 3 per message.');
    } catch {
      setAttachError('Couldn’t open your image picker. Check that the image is available on this device.');
    } finally {
      pickerFlight.current = false;
      setPicking(false);
    }
  }

  async function paste() {
    if (pickerFlight.current || images.length >= maximumChatImages || !canPasteChatImage) return;
    pickerFlight.current = true;
    setPicking(true);
    setAttachOpen(false);
    setAttachError(undefined);
    try {
      const image = await pasteChatImage();
      if (image) setImages((current) => current.length < maximumChatImages ? [...current, image] : current);
      else setAttachError('No supported image was pasted. Copy an image up to 4 MiB and try again.');
    } catch {
      setAttachError('Couldn’t paste an image. Check clipboard permission or choose a file.');
    } finally {
      pickerFlight.current = false;
      setPicking(false);
    }
  }

  function openSaved(chat: SavedFinancialChat) {
    ++openingIntent.current;
    dictationStartImages.current = null;
    if (!conversation.resume(chat.sessionId, savedTranscriptTurns(chat))) return;
    setActiveSaved({ id: chat.sessionId, title: chat.title });
    resumeChat.current = undefined;
    rememberChat(chat.sessionId);
    setDraft('');
    setImages([]);
    setAttachError(undefined);
    setHistoryOpen(false);
  }

  function confirmNewChat() {
    conversation.newChat();
    setActiveSaved(undefined);
    resumeChat.current = undefined;
    rememberChat(null);
    setDraft('');
    setImages([]);
    setAttachError(undefined);
    setNewChat(false);
  }

  function finishDictation(text: string, autoSend: boolean) {
    const start = dictationStartImages.current;
    dictationStartImages.current = null;
    setDictationOpen(false);
    if (!start) return;
    const attachments = currentImages.current;
    const unchanged = attachments.length === start.length && attachments.every((image, index) => image === start[index]);
    const beforeTurns = conversation.snapshot();
    const lastBefore = beforeTurns[beforeTurns.length - 1];
    const eligible = (!conversation.activeSessionId() || !changes.needsReconciliation(conversation.activeSessionId())) && unchanged && (!lastBefore || lastBefore.state === 'answered') && !pickerFlight.current;
    const plan = planChatDictation(currentDraft.current, text, autoSend, eligible);
    if (!plan) return;
    if (plan.send) {
      void conversation.submit(plan.text, attachments);
      if (conversation.snapshot() !== beforeTurns) {
        setDraft('');
        setImages([]);
        setAttachError(undefined);
        return;
      }
    }
    setDraft((latest) => appendChatDictation(latest, text));
  }

  const chatTitle = activeSaved?.title || 'New chat';
  const newChatDisabled = checkingDeletedChats || picking || waiting || pending.length > 0;
  const historyDisabled = newChatDisabled || deletedChatsCheckFailed || conversation.needsReconciliation();
  const openNewChat = () => { ++openingIntent.current; setNewChat(true); };
  const openSavedChats = () => { ++openingIntent.current; setHistoryOpen(true); };
  const header = settings.data === true && !historyDisabled
    ? <View style={styles.conversationHeader}>
      <ChatTopBar title={chatTitle} onNewChat={openNewChat} onOpenList={openSavedChats} />
    </View>
    : <ChatTopBar title={chatTitle} actions={
      <ChatIconButton label="New chat" icon="plus" disabled={newChatDisabled} onPress={openNewChat} />
    } />;

  return (
    <Screen backdrop="home" scroll={false} header={header}
      footer={<View style={{ gap: spacing.xs }}>
        {attachError ? <FeedbackNotice title={attachError} compact /> : null}
        {images.length ? <ScrollView horizontal keyboardShouldPersistTaps="handled" contentContainerStyle={styles.actions}>
          {images.map((item, index) => <View key={index} style={{ gap: spacing.xs }}>
            <ActionButton label={'Preview image ' + (index + 1)} variant="secondary" onPress={() => { setPreviewFailed(false); setPreview(item); }} />
            <ActionButton label={'Remove image ' + (index + 1)} variant="secondary" disabled={picking} onPress={() => setImages((rows) => rows.filter((_, i) => index !== i))} />
          </View>)}
        </ScrollView> : null}
        <ChatComposerLayout flat style={styles.composer} rowStyle={styles.composerRow} inputStyle={styles.input}
          leading={<><ChatIconButton label="Attach images" icon="paperclip" disabled={needsAction || picking || images.length >= maximumChatImages}
            onPress={() => setAttachOpen(true)} />
          {dictationSeconds !== null ? <ChatIconButton label="Record voice message" icon="microphone" disabled={waiting || needsAction || picking}
            onPress={() => { dictationStartImages.current = [...currentImages.current]; setDictationOpen(true); }} /> : null}</>}
          input={<TextField accessibilityLabel="Message" placeholder={`Ask ${assistantName} a question…`} value={draft} multiline
            disabled={needsAction} onChangeText={(text) => { ++openingIntent.current; currentDraft.current = text; setDraft(text); }} inputStyle={styles.textInput} />}
          trailing={<>{waiting ? <ChatIconButton label="Stop response" icon="stop" onPress={conversation.stop} /> : null}
          <ChatIconButton label={waiting ? 'Send follow-up' : 'Send message'} icon="arrow-up" primary
            disabled={(!draft.trim() && !images.length) || !conversation.canSubmit() || needsAction || picking} onPress={send} /></>}
        />
      </View>}>

      <ScrollView ref={scroll} refreshControl={refreshControl} contentContainerStyle={styles.stack}
        keyboardShouldPersistTaps="handled" onContentSizeChange={() => { if (turns.length) scroll.current?.scrollToEnd(); }}>
        {conversation.needsReconciliation() ? <FeedbackNotice title="Check the previous response"
          message="Chat could not confirm that the last request stopped."
          actionLabel="Check status" onAction={conversation.stop} /> : null}
        {pending.length ? <Panel style={styles.stack}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Queued follow-ups</Text>
          {pending.map((item) => <View key={item.id} style={styles.stack}>
            <Text style={[typography.body, { color: colors.text }]}>{item.message || 'Image message'}
              {item.images?.length ? ' · ' + item.images.length + ' attachment(s)' : ''}</Text>
            <ActionButton label="Remove follow-up" variant="secondary" onPress={() => conversation.removePending(item.id)} />
          </View>)}
          {!waiting && !conversation.needsReconciliation() ? <ActionButton label="Resume queue" variant="secondary"
            onPress={conversation.resumePending} /> : null}
        </Panel> : null}
        {openingChat ? <LoadingSkeleton label="Opening chat" rows={2} /> : null}
        {openingError ? <FeedbackNotice title="Couldn’t reopen your last chat" tone="warning" actionLabel="Try again" onAction={() => setOpeningRetry((value) => value + 1)} /> : null}
        {settings.data === false ? <StateText>This chat won’t be saved to your history.</StateText> : null}
        {deletedChatsCheckFailed ? <FeedbackNotice title="Couldn’t check which saved chats remain" tone="warning"
          actionLabel="Retry check" onAction={() => setDeletedChatsRetry((count) => count + 1)} /> : null}
        {settings.failure ? <FeedbackNotice title="Couldn’t check chat history settings" tone="warning"
          actionLabel="Try again" onAction={refresh} /> : null}
        {restricted ? <EmptyState icon="lock" title="Chat is unavailable for this account"
          message="Your message is still here. You can go back to More or edit the draft." /> : null}
        {!turns.length && !openingChat && !restricted ? <MessageBubble role="assistant"
          text={`Hi, I’m ${assistantName}. Ask me about your accounts, spending, budgets or financial patterns.`}
          attachments={[]} links={[]} onOpenImage={() => {}} userName="" /> : null}
        {turns.map((turn) => <View key={turn.id} style={styles.stack}>
          {!turn.assistantOnly ? <Panel style={styles.user}><Text style={[typography.caption, { color: colors.muted }]}>You</Text>
            {turn.message ? <Text selectable style={[typography.body, { color: colors.text }]}>{turn.message}</Text> : null}
            {(turn.imageNames ?? turn.images?.map(({ fileName }) => fileName))?.map((name, i) => {
              const current = (turn.previewImages ?? turn.images)?.[i];
              return current ? <ChatImagePreview key={i} label={'Preview ' + name}
                onPress={() => { setPreviewFailed(false); setPreview(current); }}
                uri={'data:' + current.mediaType + ';base64,' + current.data} style={styles.thumbnail} /> : <Text key={i} style={[typography.caption, { color: colors.muted }]}>{name} · Preview unavailable</Text>;
            })}</Panel> : null}
          {(turn.state === 'answered' || turn.state === 'interrupted' || turn.state === 'stopped') && turn.response ? <StructuredChatAnswer assistantName={assistantName} answer={turn.response} onOpen={onRelated} onOpenRecord={onOpenRecord} /> : null}
          {turn.id === last?.id && turn.approval ? <Panel style={styles.stack}>
            <FeedbackNotice title={turn.approval.operation} message={turn.approval.target} tone="warning" />
            {turn.approval.changes.map((change, index) => <Text key={index} style={[typography.body, { color: colors.text }]}>{change}</Text>)}
            <Text style={[typography.caption, { color: colors.muted }]}>Review the exact change before approving. The proposal lasts five minutes.</Text>
            <ActionButton label="Approve change" disabled={decidingApproval} busy={decidingApproval} onPress={() => { void decideApproval(true); }} />
            <ActionButton label="Reject" variant="secondary" disabled={decidingApproval} onPress={() => { void decideApproval(false); }} />
          </Panel> : null}
          {turn.id === last?.id && turn.approvalGroup ? <Panel style={styles.stack}>
            <FeedbackNotice title={`Review all ${turn.approvalGroup.items.length} changes`}
              message="Approved operations run separately and can succeed or fail independently." tone="warning" />
            {turn.approvalGroup.items.map(item => <View key={item.id} style={styles.stack}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{item.operation} · {item.target}</Text>
              {item.changes.map((change, index) => <Text key={index} style={[typography.body, { color: colors.text }]}>{change}</Text>)}
            </View>)}
            <ActionButton label="Approve all" disabled={decidingApproval} busy={decidingApproval} onPress={() => { void decideGroup(true); }} />
            <ActionButton label="Reject all" variant="secondary" disabled={decidingApproval} onPress={() => { void decideGroup(false); }} />
          </Panel> : null}
          {turn.groupApprovalResults?.map((message, index) => <FeedbackNotice key={index} title={message} tone="info" />)}
          {turn.approvalStatus ? <FeedbackNotice title={turn.approvalStatus} tone="info" /> : null}
          {turn.legacyAssistantText ? <LegacyAssistantText value={turn.legacyAssistantText} /> : null}
          {turn.state === 'waiting' ? <Panel style={styles.stack}>
            <View style={styles.actions} accessibilityLiveRegion="polite">
              <ActivityIndicator color={colors.muted} size="small" />
              <Text style={[typography.contentHeading, { color: colors.text }]}>{(showActivity && turn.activityText) || 'Preparing your answer…'}</Text>
            </View>
            <Text style={[typography.caption, { color: colors.muted }]}>You can stop waiting for this response.</Text>
          </Panel> : null}
          {turn.state === 'interrupted' ? <StateText live>Interrupted by your follow-up.</StateText> : null}
          {turn.state === 'failed' || turn.state === 'stopped' ? <>
            {turn.state === 'stopped' ? <StateText live>Stopped waiting. No reply was received.</StateText> : <ErrorNotice error={turn.error ?? { statusCode: turn.statusCode }}
              title="Couldn’t get a response" detail="Your message is still here." />}
            {turn.state === 'failed' && turn.traceReference && !turn.error?.referenceId ? (
              <Text selectable style={[typography.caption, { color: colors.muted }]}>Support reference: {turn.traceReference}</Text>
            ) : null}
            <View style={styles.actions}>
              <ActionButton label="Retry" variant="secondary" disabled={turn.writeRetryBlocked || conversation.needsReconciliation() || turn.error?.kind === 'sessionExpired' || turn.error?.kind === 'forbidden'} onPress={() => void conversation.retry()} />
              <ActionButton label="Edit message" variant="secondary" disabled={conversation.needsReconciliation()} onPress={() => { setImages(turn.images ?? []); setDraft(conversation.edit() ?? draft); }} />
            </View>
          </> : null}
        </View>)}
      </ScrollView>
      {dictationOpen && dictationSeconds !== null ? <ChatDictationOverlay maximumSeconds={dictationSeconds} client={client}
        onClose={() => { dictationStartImages.current = null; setDictationOpen(false); }} onTranscribed={finishDictation} /> : null}
      <BottomSheet visible={attachOpen} title="Attach images" subtitle="Up to 3 images, 4 MiB each." onClose={() => setAttachOpen(false)}>
        <SheetAction icon="upload" label="Choose images" hint="PNG, JPEG, WebP or GIF" onPress={() => { void pick(); }} />
        {canPasteChatImage ? <SheetAction icon="paperclip" label="Paste image" hint="Import an image you copied" onPress={() => { void paste(); }} /> : null}
      </BottomSheet>
      {preview ? <BottomSheet visible title="Image preview" subtitle={preview.fileName} onClose={() => setPreview(undefined)}>
        {previewFailed ? <EmptyState icon="paperclip" title="Image no longer available" /> :
          <Image source={{ uri: 'data:' + preview.mediaType + ';base64,' + preview.data }} resizeMode="contain"
            accessibilityLabel={preview.fileName} style={{ width: '100%', height: 320 }} onError={() => setPreviewFailed(true)} />}
      </BottomSheet> : null}
      <ConfirmationSheet visible={newChat} title="Start a new chat?" subtitle="This clears the current view and draft. Saved conversations stay in history."
        confirmLabel="New chat" onCancel={() => setNewChat(false)} onConfirm={confirmNewChat} />
      {historyOpen ? <SavedConversationsView client={client} activeId={conversation.activeSessionId()}
        onClose={() => setHistoryOpen(false)} onOpen={openSaved}
        onRename={(id, title) => setActiveSaved((active) => active?.id === id || conversation.activeSessionId() === id ? { id, title } : active)}
        onDelete={(id) => discardDeleted(new Set([id]))} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  conversationHeader: { paddingHorizontal: spacing.screen, paddingVertical: spacing.sm },
  stack: { gap: spacing.md, paddingBottom: spacing.sm }, composer: { borderRadius: 14, padding: spacing.xs }, composerRow: { gap: spacing.xs },
  input: { flexGrow: 1, flexShrink: 1, minWidth: 0 }, textInput: { minHeight: 40, maxHeight: 96 },
  thumbnail: { width: 94, height: 76, borderRadius: 8 },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm }, user: { alignSelf: 'flex-end', gap: spacing.xs, maxWidth: '92%' },
});
