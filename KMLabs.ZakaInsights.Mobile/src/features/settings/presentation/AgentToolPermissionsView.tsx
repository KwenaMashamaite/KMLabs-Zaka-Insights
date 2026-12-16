import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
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
import type { AgentSubAreaPermission } from '../models/AgentToolPermissionsSettings';
import type { SettingsReadClient } from '../services/SettingsReadClient';

export function AgentToolPermissionsView({ client, onBack }: { client: SettingsReadClient; onBack: () => void }) {
  const { colors } = useAppTheme();
  const request = useRef<AbortController | undefined>(undefined);
  const [open, setOpen] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<AppError>();
  const load = useCallback((signal: AbortSignal) => client.getAgentToolPermissions(signal), [client]);
  const state = useLoadBoundary('agent-tool-permissions', load);
  const refresh = () => { if (!request.current) { setError(undefined); void state.refresh(); } };
  useEffect(() => () => request.current?.abort(), []);

  async function save(capability: string, area: AgentSubAreaPermission,
    change: { canRead?: boolean; canWrite?: boolean; operation?: { key: string; isAllowed: boolean } }) {
    if (request.current || !state.data || state.failure) return;
    const controller = new AbortController();
    request.current = controller;
    setSaving(true);
    setError(undefined);
    try {
      const result = await client.getAgentToolPermissions(controller.signal, { capabilities: [{ key: capability, subAreas: [{
        key: area.key, canRead: change.canRead ?? area.canRead, canWrite: change.canWrite ?? area.canWrite,
        operations: change.operation ? [change.operation] : [],
      }] }] });
      if (!controller.signal.aborted) state.updateData(() => result);
    } catch (cause) {
      if (!controller.signal.aborted) setError(toAppError(cause));
    } finally {
      request.current = undefined;
      if (!controller.signal.aborted) setSaving(false);
    }
  }

  const row = (label: string, value: boolean, onChange: (value: boolean) => void, blocked = false, hint?: string) => (
    <View key={label} style={styles.row}>
      <View style={styles.label}><Text style={[typography.body, { color: colors.text }]}>{label}</Text>
        {hint ? <Text style={[typography.caption, { color: colors.muted }]}>{hint}</Text> : null}</View>
      <Toggle accessibilityLabel={label} accessibilityHint={hint} value={value}
        disabled={saving || blocked || !!state.failure || !!error} onValueChange={onChange} />
    </View>
  );

  return <Screen backdrop="home" header={<ScreenHeader eyebrow="AI preferences" title="Chat tool permissions" description="Choose what the chat assistant can see and do." onBack={onBack} />}>
    <FeedbackNotice title="Control what Financial Chat can access" message="Read and Write apply to each area. Individual operations can be turned off underneath them." tone="info" />
    {error ? <ErrorNotice error={error} title="Couldn’t save permissions" detail="Review the current permissions before trying again." /> : null}
    <LoadBoundary state={state} loadingLabel="Loading chat tool permissions" failureTitle="Tool permissions unavailable"
      empty={!state.data?.capabilities.length} emptyTitle="No tool permissions"
      emptyMessage="No financial tool controls are available." onRetry={refresh}>
      {state.data?.capabilities.map(capability => <Panel key={capability.key} style={styles.panel}>
        <SheetAction label={capability.name} icon="chevron-down" hint={capability.description}
          onPress={() => setOpen(open === capability.key ? '' : capability.key)} />
        {open === capability.key ? capability.subAreas.map(area => <View key={area.key} style={styles.group}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{area.name}</Text>
          {area.supportsRead ? row('Read ' + area.name, area.canRead, canRead => { void save(capability.key, area, { canRead }); }) : null}
          {area.supportsWrite ? row('Write ' + area.name, area.canWrite, canWrite => { void save(capability.key, area, { canWrite }); }) : null}
          {area.operations.filter(operation => operation.isSupported).map(operation => {
            const parent = operation.kind === 'read' ? area.canRead : area.canWrite;
            return row(operation.name, parent && operation.isAllowed, isAllowed => { void save(capability.key, area,
              { operation: { key: operation.key, isAllowed } }); }, !parent, operation.description);
          })}
        </View>) : null}
      </Panel>)}
    </LoadBoundary>
  </Screen>;
}

const styles = StyleSheet.create({
  panel: { gap: spacing.sm },
  group: { paddingStart: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  label: { flex: 1 },
});
