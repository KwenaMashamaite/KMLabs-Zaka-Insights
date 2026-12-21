import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { SearchField, StateMessage } from 'kmlabs.components.reactnative';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { SaveAgentPermissionsRequest } from '../models/AgentToolPermissionsSettings';
import type { SettingsReadClient } from '../services/SettingsReadClient';
import { matchesPermissions, operationPermissionChange, parentPermissionChange } from '../viewmodels/agentPermissionPresentation';
import { PermissionCapabilityCard } from './PermissionCapabilityCard';
import { PermissionConfigurationSheet } from './PermissionConfigurationSheet';
import { SettingsPanelFrame } from './SettingsPanelFrame';
import { settingsHelp } from './SettingsInformation';

export function AgentToolPermissionsView({ client, onBack }: { client: SettingsReadClient; onBack: () => void }) {
  const { colors } = useAppTheme();
  const request = useRef<AbortController | undefined>(undefined);
  const [configuredKey, setConfiguredKey] = useState<string>();
  const [query, setQuery] = useState('');
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<AppError>();
  const load = useCallback((signal: AbortSignal) => client.getAgentToolPermissions(signal), [client]);
  const state = useLoadBoundary('agent-tool-permissions', load);

  const refresh = async () => {
    if (request.current) return;
    setSaved(false);
    setError(undefined);
    await state.refresh();
  };
  useEffect(() => () => request.current?.abort(), [client]);

  async function save(change: SaveAgentPermissionsRequest['capabilities'][number] | undefined) {
    if (!change || request.current || !state.data || state.failure || state.activity !== 'idle') return;
    const controller = new AbortController();
    request.current = controller;
    setSaving(true);
    setSaved(false);
    setError(undefined);
    try {
      const result = await client.getAgentToolPermissions(controller.signal, { capabilities: [change] });
      if (!controller.signal.aborted) {
        state.updateData(() => result);
        setSaved(true);
      }
    } catch (cause) {
      if (!controller.signal.aborted) setError(toAppError(cause));
    } finally {
      request.current = undefined;
      if (!controller.signal.aborted) setSaving(false);
    }
  }

  const capabilities = state.data?.capabilities ?? [];
  const configured = capabilities.find(({ key }) => key === configuredKey);
  const filtered = capabilities.filter((capability) => matchesPermissions(capability, query));
  const disabled = saving || state.activity !== 'idle' || !!state.failure || !!error;
  const saveNotice = error ? <ErrorNotice error={error} title="Couldn’t save permissions" retained
    detail="Refresh to review the current permissions before trying again." onRetry={() => void refresh()} /> : null;

  return <SettingsPanelFrame blocked={saving} title="AI Chat permissions"
    description="Control what the AI assistant can view and do within the application." icon="lock"
    information={settingsHelp.permissions} status={saving ? 'Saving…' : undefined}
    onBack={saving ? undefined : onBack} refresh={refresh}
    belowSection={
      <LoadBoundary state={state} loadingLabel="Loading chat tool permissions" failureTitle="Tool permissions unavailable"
        empty={!capabilities.length} emptyTitle="No tool permissions"
        emptyMessage="No financial tool controls are available." onRetry={() => void refresh()}>
        {filtered.map((capability) => <PermissionCapabilityCard key={capability.key} capability={capability}
          disabled={disabled} onConfigure={() => setConfiguredKey(capability.key)}
          onChange={(kind, allowed) => void save(parentPermissionChange(capability, kind, allowed))} />)}
      </LoadBoundary>
    }>
    {saved ? <SuccessFeedback title="Saved" onShown={() => setSaved(false)} /> : null}
    {!configured ? saveNotice : null}
    <Text style={[typography.body, { color: colors.muted }]}>
      Permissions are granted per functionality and sub-area. Open Configure sub-areas to restrict individual operations.
    </Text>
    <View style={styles.search}>
      <SearchField placeholder="Search permissions" value={query} onChangeText={setQuery} />
      {query.trim() && capabilities.length && !filtered.length
        ? <StateMessage text={`No permissions matched “${query.trim()}”.`} /> : null}
    </View>
    {configured ? <PermissionConfigurationSheet key={configured.key} capability={configured} saving={saving}
      disabled={disabled} notice={saveNotice} onClose={() => { if (!request.current) setConfiguredKey(undefined); }}
      onParent={(areaKey, kind, allowed) => void save(parentPermissionChange(configured, kind, allowed, areaKey))}
      onOperation={(areaKey, operationKey, allowed) => void save(operationPermissionChange(configured, areaKey, operationKey, allowed))} /> : null}
  </SettingsPanelFrame>;
}

const styles = StyleSheet.create({ search: { gap: spacing.sm } });
