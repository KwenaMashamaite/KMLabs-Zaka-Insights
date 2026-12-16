import { useCallback, useState } from 'react';
import { View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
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
  return <Screen backdrop="home" header={<ScreenHeader eyebrow="Settings" title="Document security"
    description="Manage the password that protects your financial documents." onBack={onBack} />} refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Checking document protection" failureTitle="Couldn’t check document protection"
      empty={false} emptyTitle="No document protection data" emptyMessage="" onRetry={refresh}>
      {state.data ? <View style={{ gap: spacing.md }}>
        {saved ? <FeedbackNotice title="Document password saved" tone="success" /> : null}
        <FeedbackNotice title={state.data.isSet ? 'Password configured' : 'Protect your financial documents'}
          message={state.data.isSet ? 'This password is separate from your sign-in password.' : 'Set a password to open protected financial documents.'}
          tone="info" variant="panel" />
        <SheetAction icon="lock" label={state.data.isSet ? 'Reset document password' : 'Set document password'}
          hint={state.data.isSet ? 'Use your current password or request a one-time email code.' : 'Protect financial documents with a separate password.'}
          onPress={() => { setSaved(false); setMode(state.data?.isSet ? 'reset' : 'set'); }} />
      </View> : null}
    </LoadBoundary>
    {mode ? <DocumentPasswordDialog required={mode === 'set'} visible client={client}
      onCancel={() => setMode(undefined)} onSaved={() => {
        setMode(undefined);
        state.updateData(() => ({ isSet: true }));
        setSaved(true);
      }} /> : null}
  </Screen>;
}
