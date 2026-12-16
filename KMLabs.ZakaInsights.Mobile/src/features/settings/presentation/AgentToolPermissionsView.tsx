import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { Panel } from '../../../shared/components/Panel';
import { SheetAction } from '../../../shared/components/SheetAction';
import { Toggle } from '../../../shared/components/Toggle';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { AgentToolPermissionOperation } from '../models/AgentToolPermissionsSettings';
import type { SettingsReadClient } from '../services/SettingsReadClient';

export function AgentToolPermissionsView({ client, onBack }: { client: SettingsReadClient; onBack: () => void }) {
  const { colors } = useAppTheme();
  const request = useRef<AbortController | undefined>(undefined);
  const [open, setOpen] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState(false);
  const load = useCallback((signal: AbortSignal) => client.getAgentToolPermissions(signal), [client]);
  const state = useLoadBoundary('agent-tool-permissions', load);
  const refresh = () => { if (!request.current) { setError(false); void state.refresh(); } };
  useEffect(() => () => request.current?.abort(), []);
  const disabled = new Set(state.data?.disabledScopes ?? []);
  const enabledWrites = new Set(state.data?.enabledWriteOperations ?? []);
  const capabilities = group(state.data?.operations ?? [], (operation) => operation.capability);

  async function save(key: string, enabled: boolean, isWrite = false) {
    if (request.current || !state.data || state.failure) return;
    const controller = new AbortController();
    request.current = controller;
    setSaving(true);
    setError(false);
    const next = new Set(state.data.disabledScopes);
    const writes = new Set(state.data.enabledWriteOperations);
    if (enabled) {
      next.delete(key);
      if (isWrite) writes.add(key);
    } else if (isWrite) writes.delete(key);
    else next.add(key);
    try {
      const saved = await client.getAgentToolPermissions(controller.signal, [...next], [...writes]);
      if (!controller.signal.aborted) state.updateData(() => saved);
    } catch {
      if (!controller.signal.aborted) setError(true);
    } finally {
      request.current = undefined;
      if (!controller.signal.aborted) setSaving(false);
    }
  }

  const row = (label: string, key: string, parentDisabled = false, hint?: string, isWrite = false) => (
    <View key={key} style={styles.row}>
      <View style={styles.label}><Text style={[typography.body, { color: colors.text }]}>{label}</Text>
        {hint ? <Text style={[typography.caption, { color: colors.muted }]}>{hint}</Text> : null}</View>
      <Toggle accessibilityLabel={label} accessibilityHint={hint} value={!parentDisabled && !disabled.has(key) && (!isWrite || enabledWrites.has(key))}
        disabled={saving || parentDisabled || !!state.failure || error} onValueChange={(value) => { void save(key, value, isWrite); }} />
    </View>
  );

  return <Screen backdrop="home" header={<ScreenHeader eyebrow="AI preferences" title="Chat tool permissions" onBack={onBack} />}>
    <FeedbackNotice title="Control what Financial Chat can access" message="Only supported operations appear here. Create, update and delete require separate opt-ins." tone="info" />
    {error ? <FeedbackNotice title="Couldn’t save tool permissions" actionLabel="Refresh" onAction={refresh} /> : null}
    <LoadBoundary state={state} loadingLabel="Loading chat tool permissions" failureTitle="Tool permissions unavailable"
      empty={capabilities.size === 0} emptyTitle="No tool permissions"
      emptyMessage="No financial tool controls are available." onRetry={refresh}>
      {[...capabilities].map(([capability, operations]) => {
        const capabilityName = operations[0].capabilityLabel;
        const blocked = disabled.has(capability);
        return <Panel key={capability} style={styles.panel}>
          <SheetAction label={capabilityName} icon="chevron-down" hint={blocked ? 'Access off' : 'View permission controls'}
            onPress={() => setOpen(open === capability ? '' : capability)} />
          {open === capability ? <>
            {row('Allow ' + capabilityName, capability)}
            {[...group(operations, (operation) => operation.subArea)].map(([subArea, members]) => {
              const subBlocked = blocked || disabled.has(subArea);
              return <View key={subArea} style={styles.group}>
                {row(members[0].subAreaLabel, subArea, blocked)}
                {members.map((operation) => {
                  const isWrite = operation.kind !== 'read';
                  const selected = !disabled.has(operation.key) && (!isWrite || enabledWrites.has(operation.key));
                  return row(operation.label, operation.key, subBlocked,
                    !subBlocked && selected && !operation.allowed ? 'Unavailable because related tool access is off.' : undefined,
                    isWrite);
                })}
              </View>;
            })}
          </> : null}
        </Panel>;
      })}
    </LoadBoundary>
  </Screen>;
}

function group(operations: AgentToolPermissionOperation[], key: (operation: AgentToolPermissionOperation) => string) {
  const groups = new Map<string, AgentToolPermissionOperation[]>();
  for (const operation of operations) {
    const name = key(operation);
    const existing = groups.get(name);
    if (existing) existing.push(operation);
    else groups.set(name, [operation]);
  }
  return groups;
}

const styles = StyleSheet.create({
  panel: { gap: spacing.sm },
  group: { paddingStart: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  label: { flex: 1 },
});
