import { useCallback, useState } from 'react';
import type { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import { documentPasswordGate } from '../../uploads/viewmodels/documentPasswordRules';
import { verifyDocumentAccess } from '../services/documentAccess';

interface DocumentAccessViewProps {
  client: IUploadsApiClient;
  onBack: () => void;
  children?: ReactNode;
}

/** Protected child views are only mounted after a successful live password-status check. */
export function DocumentAccessView({ client, onBack, children }: DocumentAccessViewProps) {
  const [open, setOpen] = useState(false);
  const load = useCallback((signal: AbortSignal) => verifyDocumentAccess(client, signal), [client]);
  const state = useLoadBoundary('document-access', load);
  const gate = documentPasswordGate(state);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  return (
    <Screen backdrop="home" header={<ScreenHeader title="Documents" description="Set a document password before opening protected files." onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        {gate === 'checking' ? <LoadingSkeleton label="Checking document security" /> : null}
        {gate === 'unavailable' ? <FeedbackNotice title="Couldn’t verify document access" variant="panel"
          message={state.failure ? loadFailureCopy(state.failure, false) : 'Try again before opening protected documents.'}
          actionLabel="Try again" onAction={refresh} /> : null}
        {gate === 'required' ? <FeedbackNotice title="Set a document password" variant="panel" tone="info"
          message="This separate password protects your stored PDFs." actionLabel="Set password" onAction={() => setOpen(true)} /> : null}
        {gate === 'ready' ? children ?? <>
          <FeedbackNotice title="Document password is set" variant="panel" tone="success"
            message="Your protected documents use this password." />
          <ActionButton label="Back" variant="secondary" onPress={onBack} />
        </> : null}
      </View>
      {open && gate === 'required' ? <DocumentPasswordDialog required visible client={client} onCancel={() => setOpen(false)}
        onSaved={() => { setOpen(false); refresh(); }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
