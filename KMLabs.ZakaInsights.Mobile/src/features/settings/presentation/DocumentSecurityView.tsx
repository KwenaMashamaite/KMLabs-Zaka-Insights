import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { ActionButton, SettingRow, SettingsNotice } from 'kmlabs.components.reactnative';
import { SettingsPanelFrame } from './SettingsPanelFrame';
import { settingsHelp } from './SettingsInformation';
import { useCallback, useState } from 'react';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';

export function DocumentSecurityView({ client, onBack }: { client: IUploadsApiClient; onBack: () => void }) {
  const [mode, setMode] = useState<'set' | 'reset'>();
  const [saved, setSaved] = useState(false);
  const load = useCallback(async (signal: AbortSignal) => {
    const data = await client.getDocumentPasswordStatus(signal);
    if (typeof data?.isSet !== 'boolean') throw new Error('Document security status was unavailable.');
    return data;
  }, [client]);
  const state = useLoadBoundary('settings-document-security', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  return <SettingsPanelFrame title="Document security" description="Manage the password that protects your financial documents." icon="lock" onBack={onBack}
    refresh={state.refresh} refreshControl={refreshControl}>
    {saved ? <SuccessFeedback title="Document password saved" onShown={() => setSaved(false)} /> : null}
    <LoadBoundary state={state} loadingLabel="Checking document protection" failureTitle="Couldn’t check document protection"
      empty={false} emptyTitle="No document protection data" emptyMessage="" onRetry={refresh}>
      {state.data ? <SettingRow label="Document password" hint={state.data.isSet ? 'Password configured' : 'No password set'}
        information={settingsHelp.security} stacked>
        <ActionButton label={state.data.isSet ? 'Reset document password' : 'Set document password'} variant="secondary"
          onPress={() => { setSaved(false); setMode(state.data?.isSet ? 'reset' : 'set'); }} />
        <SettingsNotice text={state.data.isSet ? 'Use your current password or request a one-time email code.' : ''} />
      </SettingRow> : null}
    </LoadBoundary>
    {mode ? <DocumentPasswordDialog required={mode === 'set'} visible client={client}
      onCancel={() => setMode(undefined)} onSaved={() => {
        setMode(undefined);
        state.updateData(() => ({ isSet: true }));
        setSaved(true);
      }} /> : null}
  </SettingsPanelFrame>;
}
