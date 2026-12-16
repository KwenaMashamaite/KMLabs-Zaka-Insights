import { AudioModule, useAudioStream } from 'expo-audio';
import type { AudioStreamBuffer } from 'expo-audio';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { ActivityIndicator, AppState, Linking, Modal, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { ChatPcmCapture } from '../models/chatDictation';
import type { FinancialChatClient } from '../services/FinancialChatClient';

type Stage = 'ready' | 'starting' | 'recording' | 'paused' | 'transcribing' | 'error';

export function ChatDictationOverlay({ maximumSeconds, client, onClose, onTranscribed }: {
  maximumSeconds: number; client: FinancialChatClient; onClose: () => void; onTranscribed: (text: string, autoSend: boolean) => void;
}) {
  const { colors } = useAppTheme();
  const [stage, setStage] = useState<Stage>('ready');
  const [seconds, setSeconds] = useState(0);
  const [levels, setLevels] = useState<number[]>(Array.from({ length: 21 }, () => 0));
  const [notice, setNotice] = useState<string>();
  const [permissionBlocked, setPermissionBlocked] = useState(false);
  const [autoSend, setAutoSend] = useState(false);
  const sendMode = useRef(false);
  const settingsRequest = useRef<AbortController | null>(null);
  const phase = useRef<Stage>('ready');
  const epoch = useRef(0);
  const capture = useRef<ChatPcmCapture | null>(null);
  capture.current ??= new ChatPcmCapture(maximumSeconds);
  const upload = useRef<AbortController | null>(null);
  const pendingWave = useRef<ArrayBuffer | null>(null);
  const requestedStop = useRef(() => {});
  const failCapture = useRef(() => {});
  const started = useRef(false);

  const update = useCallback((next: Stage) => {
    phase.current = next;
    setStage(next);
  }, []);

  const onBuffer = useCallback(({ data, sampleRate, channels }: AudioStreamBuffer) => {
      if (phase.current !== 'recording') return;
      try {
        const sample = capture.current?.push(data, sampleRate, channels);
        if (!sample) return;
        setSeconds(Math.floor(sample.seconds));
        setLevels((previous) => [...previous.slice(1), Math.min(1, sample.level * 5)]);
        if (sample.full) requestedStop.current();
      } catch {
        failCapture.current();
      }
  }, []);

  const streamOptions = useMemo(() => ({ sampleRate: 16_000, channels: 1, encoding: 'int16' as const, onBuffer }), [onBuffer]);
  const { stream, isStreaming } = useAudioStream(streamOptions);

  const reset = useCallback(() => {
    ++epoch.current;
    phase.current = 'ready';
    started.current = false;
    upload.current?.abort();
    settingsRequest.current?.abort();
    settingsRequest.current = null;
    upload.current = null;
    capture.current?.clear();
    if (pendingWave.current) new Uint8Array(pendingWave.current).fill(0);
    pendingWave.current = null;
    try { stream.stop(); } catch { /* The native stream may already be closed. */ }
  }, [stream]);

  useEffect(() => {
    const subscription = AppState.addEventListener('change', (state) => {
      if (state !== 'active' && ['recording', 'paused', 'transcribing'].includes(phase.current)) {
        reset();
        setNotice('Recording was interrupted. Your draft is unchanged.');
        setSeconds(0);
        setLevels(Array.from({ length: 21 }, () => 0));
        update('error');
      }
    });
    return () => { subscription.remove(); reset(); };
  }, [reset, update]);

  useEffect(() => {
    if (isStreaming && phase.current === 'recording') started.current = true;
    else if (!isStreaming && started.current && phase.current === 'recording') {
      reset();
      setNotice('The microphone disconnected. Start another recording to try again.');
      setSeconds(0);
      setLevels(Array.from({ length: 21 }, () => 0));
      update('error');
    }
  }, [isStreaming, reset, update]);

  async function pause() {
    if (phase.current !== 'recording') return;
    started.current = false;
    update('paused');
    try { stream.stop(); } catch { /* The capture has already stopped accepting audio. */ }
  }

  requestedStop.current = () => { void pause(); };
  failCapture.current = () => {
    reset();
    setNotice('This microphone format is unsupported or changed. Try another recording.');
    setSeconds(0);
    update('error');
  };

  async function begin(resume: boolean) {
    if (!['ready', 'paused', 'error'].includes(phase.current) || pendingWave.current) return;
    if (!resume) {
      sendMode.current = false;
      setAutoSend(false);
      capture.current?.clear();
      setSeconds(0);
      setLevels(Array.from({ length: 21 }, () => 0));
    }
    const id = ++epoch.current;
    update('starting');
    setNotice(undefined);
    setPermissionBlocked(false);
    try {
      if (!resume) {
        const controller = new AbortController();
        settingsRequest.current = controller;
        const preferences = await client.getDictationCapabilities(controller.signal);
        if (id !== epoch.current || controller.signal.aborted) return;
        settingsRequest.current = null;
        if (!preferences) {
          setNotice('Chat dictation is unavailable right now. You can still type your message.');
          update('error');
          return;
        }
        sendMode.current = preferences.autoSend;
        setAutoSend(preferences.autoSend);
      }
      const permission = await AudioModule.requestRecordingPermissionsAsync();
      if (id !== epoch.current) return;
      if (!permission.granted) {
        setPermissionBlocked(!permission.canAskAgain);
        setNotice('Microphone permission was denied. Allow it to record a message.');
        update('error');
        return;
      }
      update('recording');
      await stream.start();
      if (id !== epoch.current) stream.stop();
    } catch {
      if (id !== epoch.current) return;
      reset();
      setNotice('Recording is unavailable on this device right now. You can still type your message.');
      update('error');
    }
  }

  async function transcribe() {
    if (!['recording', 'paused', 'error'].includes(phase.current) || upload.current) return;
    const clip = pendingWave.current ?? capture.current?.toWave();
    if (!clip) {
      setNotice('Record at least a quarter of a second before finishing.');
      return;
    }
    pendingWave.current = clip;
    const id = ++epoch.current;
    const controller = new AbortController();
    upload.current = controller;
    started.current = false;
    setNotice(undefined);
    update('transcribing');
    try {
      try { stream.stop(); } catch { /* The native stream may already be closed. */ }
      capture.current?.clear();
      if (controller.signal.aborted || id !== epoch.current) return;
      const text = await client.transcribeAudio(clip, controller.signal);
      if (id !== epoch.current || controller.signal.aborted) return;
      const send = sendMode.current;
      reset();
      onTranscribed(text, send);
    } catch (error) {
      if (id !== epoch.current || controller.signal.aborted) return;
      const status = error && typeof error === 'object' && 'statusCode' in error ? error.statusCode : undefined;
      if (status === 400 || status === 413 || status === 422) {
        new Uint8Array(clip).fill(0);
        pendingWave.current = null;
      }
      setNotice(status === 422 ? 'No speech was detected. Start another recording.'
        : status === 401 || status === 403 ? 'Your session cannot transcribe audio. Check that you’re signed in.'
        : status === 400 || status === 413 ? 'This recording could not be accepted. Start a shorter recording.'
        : 'Couldn’t transcribe the recording. Check your connection and retry, or discard it.');
      update('error');
    } finally {
      if (upload.current === controller) upload.current = null;
    }
  }

  function dismiss() { reset(); onClose(); }
  const busy = stage === 'starting' || stage === 'transcribing';
  const elapsed = `${String(Math.floor(seconds / 60)).padStart(2, '0')}:${String(seconds % 60).padStart(2, '0')}`;

  return <Modal visible animationType="fade" presentationStyle="fullScreen" onRequestClose={dismiss}>
    <SafeAreaView accessibilityViewIsModal style={[styles.screen, { backgroundColor: colors.surface }]}>
      <View style={styles.main}>
        <ControlIcon name="microphone" color={stage === 'recording' ? colors.action : colors.muted} size={42} />
        <Text style={[typography.contentHeading, { color: colors.text }]}>Voice message</Text>
        <Text style={[typography.body, { color: colors.muted }]}>{stage === 'transcribing' ? 'Transcribing…' :
          stage === 'recording' ? 'Recording' : stage === 'paused' ? 'Paused' : 'Speak to draft a chat message'}</Text>
        <Text accessibilityLabel={seconds + ' seconds recorded'} style={[typography.contentHeading, { color: colors.text }]}>{elapsed}</Text>
        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.wave}>
          {levels.map((level, index) => <View key={index} style={[styles.bar, { height: 5 + level * 34, backgroundColor: stage === 'recording' ? colors.action : colors.muted }]} />)}
        </View>
        {autoSend ? <Text style={[typography.caption, { color: colors.muted }]}>
          Eligible recordings send automatically. Existing text is kept for review.
        </Text> : null}
        {busy ? <ActivityIndicator color={colors.action} accessibilityLabel={stage === 'starting' ? 'Opening microphone' : 'Transcribing'} /> : null}
        {notice ? <FeedbackNotice title={notice} /> : null}
      </View>
      <View style={styles.controls}>
        {permissionBlocked ? <ActionButton label="Open device settings" onPress={() => { void Linking.openSettings().catch(() => {}); }} /> : null}
        {!busy && (stage === 'ready' || stage === 'error') && !pendingWave.current ? <ActionButton label="Start recording" onPress={() => void begin(false)} /> : null}
        {stage === 'recording' ? <ActionButton label="Pause" variant="secondary" onPress={() => void pause()} /> : null}
        {stage === 'paused' && seconds < maximumSeconds ? <ActionButton label="Resume" variant="secondary" onPress={() => void begin(true)} /> : null}
        {!busy && (stage === 'recording' || stage === 'paused' || pendingWave.current) ? <ActionButton
          label={pendingWave.current ? 'Retry transcription' : 'Finish and transcribe'} onPress={() => void transcribe()} /> : null}
        <ActionButton label="Discard" variant="secondary" onPress={dismiss} />
      </View>
    </SafeAreaView>
  </Modal>;
}

const styles = StyleSheet.create({
  screen: { flex: 1, padding: spacing.lg, justifyContent: 'space-between' },
  main: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: spacing.md },
  wave: { minHeight: 48, flexDirection: 'row', alignItems: 'center', gap: 3 },
  bar: { width: 4, borderRadius: 2 },
  controls: { gap: spacing.sm },
});
