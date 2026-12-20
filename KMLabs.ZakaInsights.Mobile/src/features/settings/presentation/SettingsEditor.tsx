import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { StateText } from '../../../shared/feedback/StateText';
import { ActionButton, BackLink, FloatingField, SettingRow, SettingsNotice, SelectField, TimeField, Toggle } from 'kmlabs.components.reactnative';
import { SettingsPanelFrame } from './SettingsPanelFrame';
import { settingHelp } from './SettingsInformation';
import { preferenceInformation } from './FieldInformation';
import { BudgetDeliveryValidationError } from '../services/SettingsReadClient';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useRef, useState, type ReactNode } from 'react';
import { loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import type { PreferenceField, PreferenceValues, SettingsEditorDefinition } from '../models/SettingsEditorDefinition';
import type { SettingsReadClient } from '../services/SettingsReadClient';
import { applyPreferenceDraft, preferenceValue, preferenceValueError } from '../viewmodels/preferenceDraft';

export function SettingsEditor({ client, definition, onBack, onReportSections, additionalSettings }: {
  client: SettingsReadClient; definition: SettingsEditorDefinition; onBack: () => void; onReportSections?: () => void;
  additionalSettings?: ReactNode;
}) {
  const [draft, setDraft] = useState<PreferenceValues>({});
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

  return <SettingsPanelFrame blocked={busy} title={definition.title} description={definition.description} icon="sliders"
    information={definition.notice?.length ? settingHelp(definition.title, definition.description, definition.notice) : undefined}
    status={busy ? 'Saving…' : undefined} onBack={busy ? undefined : onBack}
    refresh={busy ? undefined : state.refresh} refreshControl={busy ? undefined : refreshControl}
    footer={<ActionButton label="Save preferences" onPress={() => void save()} loading={busy}
      disabled={!state.data || !!locked || !dirty || invalid || state.activity !== 'idle'} />}>
    {additionalSettings}
    <LoadBoundary state={state} empty={false} loadingLabel="Loading preferences" failureTitle="Couldn’t load preferences"
      emptyTitle="No preferences" emptyMessage="" onRetry={refresh}>
      {path === 'budget-document-delivery' && typeof values.generatedReportEmailsEnabled === 'boolean' ? <StateText>{values.generatedReportEmailsEnabled ? 'Automatic budget report emails are enabled. This schedule does not affect manually requested reports.'
          : 'Automatic budget report emails are off. You can set a schedule now and enable delivery under Email preferences.'}</StateText> : null}
      {definition.showTimeZone && typeof values.timeZoneId === 'string' ? <StateText>{'Schedule time zone: ' + values.timeZoneId}</StateText> : null}
      <StateText>{state.data ? definition.stateNotice?.(state.data) : undefined}</StateText>
      {saved ? <SuccessFeedback title={saved} onShown={() => setSaved(undefined)} /> : null}
      <SettingsNotice text={definition.notice?.join(' ') ?? ''} />
      <StateText>{locked}</StateText>
      <SettingsNotice error text={failure ?? ''} />
      {fields.map((field) => {
        const value = preferenceValue(values, field.key);
        const disabled = busy || !!locked || !!field.readOnly || value === undefined;
        const error = preferenceValueError(field, value);
        return <SettingRow key={field.key} label={field.label} hint={field.description} information={preferenceInformation(path, field)}
          stacked={field.kind !== 'boolean'}>
          {field.kind === 'boolean' ? <Toggle accessibilityLabel={field.label} disabled={disabled || typeof value !== 'boolean'}
            value={value === true} onValueChange={(next) => change(field, next)} />
            : field.kind === 'choice' ? <SelectField label={field.label} disabled={disabled} placeholder="Not set"
              value={typeof value === 'string' || typeof value === 'number' ? value : null}
              options={field.choices ?? []} onChange={(next) => change(field, next)} />
            : field.kind === 'time' ? <TimeField label={field.label} disabled={disabled}
              value={String(value ?? '').slice(0, 5)} onChange={(next) => change(field, next)} error={error} />
            : <><FloatingField label={field.label} accessibilityLabel={field.label} keyboardType="number-pad" value={String(value ?? '')}
                editable={!disabled} onChangeText={(next) => change(field, next)} /><SettingsNotice error text={error ?? ''} /></>}
        </SettingRow>;
      })}
      {onReportSections ? <BackLink label="Included report sections" onPress={onReportSections} /> : null}
    </LoadBoundary>
  </SettingsPanelFrame>;
}
