import { BudgetDeliveryValidationError } from '../services/SettingsReadClient';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectField } from '../../../shared/components/SelectField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { Toggle } from '../../../shared/components/Toggle';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { PreferenceField, PreferenceValues, SettingsEditorDefinition } from '../models/SettingsEditorDefinition';
import type { SettingsReadClient } from '../services/SettingsReadClient';
import { applyPreferenceDraft, preferenceChoice, preferenceValue, preferenceValueError } from '../viewmodels/preferenceDraft';

export function SettingsEditor({ client, definition, onBack, onReportSections }: {
  client: SettingsReadClient; definition: SettingsEditorDefinition; onBack: () => void; onReportSections?: () => void;
}) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState<PreferenceValues>({});
  const [timeDraft, setTimeDraft] = useState<{ field: PreferenceField; hour: string; minute: string; part: 'hour' | 'minute' }>();
  const [picker, setPicker] = useState<PreferenceField>();
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState<string>();
  const [saved, setSaved] = useState<string>();
  const flight = useRef(false);
  const { path } = definition;
  const load = useCallback((signal: AbortSignal) => client.getPreferences(path, signal), [client, path]);
  const state = useLoadBoundary('settings-editor:' + path, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const values = applyPreferenceDraft(state.data ?? {}, draft);
  const fields = (definition.resolveFields?.(values) ?? definition.fields).filter((field) => !field.visible || field.visible(values));
  const dirty = Object.keys(draft).length > 0;
  const locked = state.data ? definition.locked?.(state.data) : undefined;
  const invalid = fields.some((field) => preferenceValueError(field, preferenceValue(values, field.key)) !== undefined);
  usePreventRemove(busy, () => {});

  function change(field: PreferenceField, value: unknown) {
    if (flight.current || locked) return;
    setSaved(undefined);
    setFailure(undefined);
    setDraft((previous) => {
      const next = { ...previous };
      if (preferenceValue(state.data ?? {}, field.key) === value) delete next[field.key];
      else next[field.key] = value;
      return next;
    });
  }

  async function save() {
    if (flight.current || !dirty || locked || invalid || state.activity !== 'idle') return;
    flight.current = true;
    setBusy(true);
    setFailure(undefined);
    const signal = new AbortController().signal;
    try {
      const fresh = await client.getPreferences(path, signal);
      if (definition.locked?.(fresh)) throw new Error('The selected preference is no longer editable.');
      const changed = applyPreferenceDraft(fresh, draft);
      if ((definition.resolveFields?.(changed) ?? definition.fields).filter((field) => !field.visible || field.visible(changed))
        .some((field) => preferenceValueError(field, preferenceValue(changed, field.key)))) throw new Error('Invalid settings.');
      const result = await client.savePreferences(path, definition.toRequest ? definition.toRequest(changed) : changed, signal);
      state.updateData(() => path === 'budget-document-delivery' ? { ...result, generatedReportEmailsEnabled: fresh.generatedReportEmailsEnabled } : result);
      setDraft({});
      setSaved(definition.savedMessage?.(result) ?? 'Preferences saved');
    } catch (error) {
      setFailure(error instanceof BudgetDeliveryValidationError ? error.message : loadFailureCopy(classifyLoadFailure(error), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return <Screen header={<ScreenHeader eyebrow="Settings" title={definition.title} description={definition.description} onBack={busy ? undefined : onBack} />}
    refreshControl={busy ? undefined : refreshControl}
    footer={<ActionButton label="Save preferences" onPress={() => void save()} busy={busy}
      disabled={!state.data || !!locked || !dirty || invalid || state.activity !== 'idle'} />}>
    <LoadBoundary state={state} empty={false} loadingLabel="Loading preferences" failureTitle="Couldn’t load preferences"
      emptyTitle="No preferences" emptyMessage="" onRetry={refresh}>
      <View style={styles.stack}>
        {path === 'budget-document-delivery' && typeof values.generatedReportEmailsEnabled === 'boolean' ? <FeedbackNotice
          title={values.generatedReportEmailsEnabled ? 'Automatic budget report emails are enabled' : 'Automatic budget report emails are off'}
          message={values.generatedReportEmailsEnabled ? 'This schedule doesn’t affect manually requested reports.' : 'You can set a schedule now. Turn on generated report emails under Email preferences before reports can be sent automatically.'}
          tone="info" /> : null}
        {definition.showTimeZone && typeof values.timeZoneId === 'string' ? <FeedbackNotice title={'Schedule time zone: ' + values.timeZoneId} tone="info" /> : null}
        {state.data && definition.stateNotice ? <FeedbackNotice title={definition.stateNotice(state.data)} tone="info" /> : null}
        {definition.notice ? <FeedbackNotice title={definition.notice} tone="info" /> : null}
        {locked ? <FeedbackNotice title={locked} tone="info" /> : null}
        {saved ? <FeedbackNotice title={saved} tone="success" /> : null}
        {failure ? <FeedbackNotice title="Couldn’t save preferences" message={failure} /> : null}
        {fields.map((field) => {
          const value = preferenceValue(values, field.key);
          const disabled = busy || !!locked || !!field.readOnly || value === undefined;
          if (field.kind === 'boolean') return <Panel key={field.key} style={styles.row}>
            <View style={styles.copy}>
              <Text style={[typography.body, { color: colors.text }]}>{field.label}</Text>
              {field.description ? <Text style={[typography.caption, { color: colors.muted }]}>{field.description}</Text> : null}
            </View>
            <Toggle accessibilityLabel={field.label} accessibilityHint={field.description} disabled={disabled || typeof value !== 'boolean'}
              value={value === true} onValueChange={(next) => change(field, next)} />
          </Panel>;
          if (field.kind === 'choice') return <SelectField key={field.key} label={field.label} disabled={disabled}
            value={preferenceChoice(field, value)?.label ?? 'Not set'} onPress={() => setPicker(field)} />;
          if (field.kind === 'time') return <SelectField key={field.key} label={field.label} disabled={disabled}
            value={String(value ?? '').slice(0, 5)} onPress={() => {
              const [hour = '00', minute = '00'] = String(value ?? '00:00').slice(0, 5).split(':');
              setTimeDraft({ field, hour, minute, part: 'hour' });
            }} />;
          return <TextField key={field.key} label={field.label} keyboardType="number-pad" value={String(value ?? '')}
            error={preferenceValueError(field, value)} disabled={disabled} onChangeText={(next) => change(field, next)} />;
        })}
        {onReportSections ? <SheetAction icon="receipt" label="Included report sections" onPress={onReportSections} /> : null}
      </View>
    </LoadBoundary>
    {timeDraft ? <BottomSheet visible title={timeDraft.part === 'hour' ? 'Choose hour' : 'Choose minute'}
      onClose={() => setTimeDraft(undefined)}>
      {Array.from({ length: timeDraft.part === 'hour' ? 24 : 60 }, (_, index) => String(index).padStart(2, '0')).map((value) =>
        <SheetAction key={value} icon="check" label={timeDraft.part === 'hour' ? value + ':00' : timeDraft.hour + ':' + value}
          onPress={() => {
            if (timeDraft.part === 'hour') setTimeDraft({ ...timeDraft, hour: value, part: 'minute' });
            else { change(timeDraft.field, timeDraft.hour + ':' + value); setTimeDraft(undefined); }
          }} />)}
    </BottomSheet> : null}
    {picker ? <BottomSheet visible title={picker.label} onClose={() => setPicker(undefined)}>
      {picker.choices?.map((option) => <SheetAction key={option.value} icon="check" label={option.label} onPress={() => {
        change(picker, option.value); setPicker(undefined);
      }} />)}
    </BottomSheet> : null}
  </Screen>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', gap: spacing.md, alignItems: 'center' },
  copy: { flex: 1, gap: spacing.xs },
});
