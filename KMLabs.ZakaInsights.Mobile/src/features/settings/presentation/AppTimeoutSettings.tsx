import { StateText } from '../../../shared/feedback/StateText';
import { ActionButton as SharedButton, SettingRow } from 'kmlabs.components.reactnative';
import { SettingsPanelFrame } from './SettingsPanelFrame';
import { settingsHelp } from './SettingsInformation';
import { useRef, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { spacing } from '../../../theme/layoutTokens';
import {
  defaultInactivityTimeout, inactivityTimeoutLabel, inactivityTimeoutOptions,
  type InactivityTimeoutSeconds,
} from '../viewmodels/inactivityTimeout';
import { useInactivityTimeout } from '../viewmodels/useInactivityTimeout';

export function AppTimeoutSettings({ onBack }: { onBack: () => void }) {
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

  return <SettingsPanelFrame blocked={saving} title="App timeout" description="Choose when inactivity signs you out of this phone." icon="clock" onBack={saving ? undefined : onBack} status={saving ? 'Saving…' : undefined}>
    <SettingRow label="Inactivity timeout" hint="Applies to this phone only." information={settingsHelp.timeout} stacked>
      <SharedButton label={ready ? inactivityTimeoutLabel(seconds) : 'Loading…'} variant="secondary"
        disabled={!ready || saving} onPress={() => { setFailed(false); setDraft(seconds); }} />
    </SettingRow>
    {ready ? <StateText>{status}</StateText> : null}
    <BottomSheet visible={draft !== undefined} title="Choose inactivity timeout" dismissible={!saving} onClose={close}
      footer={<SheetConfirmationAction confirmLabel="Save timeout" onConfirm={() => { void save(); }}
        busy={saving} confirmDisabled={draft === undefined} />}>
      <View style={styles.stack}>
        {inactivityTimeoutOptions.map(({ seconds: value, label }) => <SelectablePanel key={value} label={label}
          description={value === defaultInactivityTimeout ? 'Default' : undefined} selected={draft === value}
          onPress={() => { if (!inFlight.current) { setDraft(value); setFailed(false); } }} />)}
        {failed ? <FeedbackNotice title="Couldn’t save the timeout" message="Your previous timeout is still active. Try saving again." /> : null}
      </View>
    </BottomSheet>
  </SettingsPanelFrame>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
