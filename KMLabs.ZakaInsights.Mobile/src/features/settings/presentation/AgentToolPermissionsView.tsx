import { ActionButton, SettingRow, SettingsGroup, SettingsNotice, Toggle } from 'kmlabs.components.reactnative';
import { SettingsPanelFrame } from './SettingsPanelFrame';
import type { InformationDocument } from 'kmlabs.components.reactnative';
import { settingsHelp } from './SettingsInformation';
import { informationNote, toggleHelp } from './SettingsHelpFormats';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { useCallback, useEffect, useRef, useState } from 'react';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { AgentSubAreaPermission } from '../models/AgentToolPermissionsSettings';
import type { SettingsReadClient } from '../services/SettingsReadClient';

export function AgentToolPermissionsView({ client, onBack }: { client: SettingsReadClient; onBack: () => void }) {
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

  const row = (label: string, value: boolean, onChange: (value: boolean) => void, blocked = false, hint?: string, information?: InformationDocument) => (
    <SettingRow key={label} label={label} hint={hint} information={information}>
      <Toggle accessibilityLabel={label} value={value}
        disabled={saving || blocked || !!state.failure || !!error} onValueChange={onChange} />
    </SettingRow>
  );

  return <SettingsPanelFrame blocked={saving} title="Chat tool permissions" description="Choose what the chat assistant can see and do." icon="lock"
    information={settingsHelp.permissions} status={saving ? 'Saving…' : undefined} onBack={onBack}
    refresh={saving ? undefined : async () => { setError(undefined); await state.refresh(); }}>
    <SettingsNotice text="Read and Write apply to each area. You can turn off individual operations underneath them." />
    {error ? <ErrorNotice error={error} title="Couldn’t save permissions" detail="Review the current permissions before trying again." /> : null}
    <LoadBoundary state={state} loadingLabel="Loading chat tool permissions" failureTitle="Tool permissions unavailable"
      empty={!state.data?.capabilities.length} emptyTitle="No tool permissions"
      emptyMessage="No financial tool controls are available." onRetry={refresh}>
      {state.data?.capabilities.map(capability => <SettingsGroup key={capability.key} title={capability.name} description={capability.description ?? ''}>
        <ActionButton label={open === capability.key ? 'Hide permissions' : 'Show permissions'} variant="text"
          onPress={() => setOpen(open === capability.key ? '' : capability.key)} />
        {open === capability.key ? capability.subAreas.map(area => <SettingsGroup key={area.key} title={area.name} description="Choose available operations for this area.">
          {area.supportsRead ? row('Read ' + area.name, area.canRead, canRead => { void save(capability.key, area, { canRead }); },
            false, undefined, toggleHelp('read access', 'Control whether Financial Chat can view information in this area.',
              'The assistant can use permitted read operations in this area to answer questions.',
              'All read operations in this area are blocked.')) : null}
          {area.supportsWrite ? row('Write ' + area.name, area.canWrite, canWrite => { void save(capability.key, area, { canWrite }); },
            false, undefined, toggleHelp('write access', 'Control whether Financial Chat can make changes in this area.',
              'The assistant can perform permitted write operations when you ask. Any required approvals still apply.',
              'All write operations in this area are blocked.')) : null}
          {area.operations.filter(operation => operation.isSupported).map(operation => {
            const parent = operation.kind === 'read' ? area.canRead : area.canWrite;
            return row(operation.name, parent && operation.isAllowed, isAllowed => { void save(capability.key, area,
              { operation: { key: operation.key, isAllowed } }); }, !parent, operation.description,
              toggleHelp(operation.name, operation.description || 'Control access to this specific action.',
                'Allow this operation when its parent permission is enabled.',
                'Block this operation even when its parent permission is enabled.',
                [informationNote('Permission hierarchy', 'This setting cannot override a disabled parent or bypass required approvals.')]));
          })}
        </SettingsGroup>) : null}
      </SettingsGroup>)}
    </LoadBoundary>
  </SettingsPanelFrame>;
}
