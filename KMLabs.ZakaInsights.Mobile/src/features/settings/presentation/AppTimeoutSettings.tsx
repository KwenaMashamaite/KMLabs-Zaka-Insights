import { useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import {
  defaultInactivityTimeout, inactivityTimeoutLabel, inactivityTimeoutOptions,
  type InactivityTimeoutSeconds,
} from '../viewmodels/inactivityTimeout';
import { useInactivityTimeout } from '../viewmodels/useInactivityTimeout';

export function AppTimeoutSettings({ onBack }: { onBack: () => void }) {
  const { colors } = useAppTheme();
  const { seconds, ready, setSeconds } = useInactivityTimeout();
  const [draft, setDraft] = useState<InactivityTimeoutSeconds>();
  const [saving, setSaving] = useState(false);
  const [failed, setFailed] = useState(false);
  const inFlight = useRef(false);

  const close = () => {
    if (inFlight.current) return;
    setDraft(undefined);
    setFailed(false);
  };

  const save = async () => {
    if (inFlight.current || draft === undefined) return;
    inFlight.current = true;
    setSaving(true);
    setFailed(false);
    try {
      if (draft !== seconds) await setSeconds(draft);
      setDraft(undefined);
    } catch {
      setFailed(true);
    } finally {
      inFlight.current = false;
      setSaving(false);
    }
  };

  const status = `Your session renews while you use the app. After ${inactivityTimeoutLabel(seconds)} without activity, you’ll be signed out.`;

  return <Screen header={<ScreenHeader eyebrow="Settings" title="App timeout" description="Choose when inactivity signs you out of this phone." onBack={saving ? undefined : onBack} />}>
    <View style={styles.stack}>
      <Panel style={styles.stack}>
        <SelectField label="Inactivity timeout" value={ready ? inactivityTimeoutLabel(seconds) : 'Loading…'}
          disabled={!ready || saving} expanded={draft !== undefined}
          onPress={() => { setFailed(false); setDraft(seconds); }} />
        <Text style={[typography.caption, { color: colors.muted }]}>Applies to this phone only.</Text>
      </Panel>
      {ready ? <FeedbackNotice title="When you’ll be signed out" message={status} tone="info" /> : null}
    </View>
    <BottomSheet visible={draft !== undefined} title="Choose inactivity timeout" dismissible={!saving} onClose={close}
      footer={<ConfirmationActions confirmLabel="Save timeout" onCancel={close} onConfirm={() => { void save(); }}
        busy={saving} confirmDisabled={draft === undefined} />}>
      <View style={styles.stack}>
        {inactivityTimeoutOptions.map(({ seconds: value, label }) => <SelectablePanel key={value} label={label}
          description={value === defaultInactivityTimeout ? 'Default' : undefined} selected={draft === value}
          onPress={() => { if (!inFlight.current) { setDraft(value); setFailed(false); } }} />)}
        {failed ? <FeedbackNotice title="Couldn’t save the timeout" message="Your previous timeout is still active. Try saving again." /> : null}
      </View>
    </BottomSheet>
  </Screen>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
