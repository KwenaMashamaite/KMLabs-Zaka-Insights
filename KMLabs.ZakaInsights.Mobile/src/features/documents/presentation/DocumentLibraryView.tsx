import { StateText } from '../../../shared/feedback/StateText';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { BudgetReportEmailAction } from './BudgetReportEmailAction';
import type { BudgetReportEmailClient } from '../services/BudgetReportEmailClient';
import { SheetAction } from '../../../shared/components/SheetAction';
import { documentPdfPath } from '../viewmodels/documentPdf';
import { useCallback, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { LibraryDocument, LibraryDocumentGroup } from '../models/LibraryDocument';
import type { DocumentLibraryClient } from '../services/DocumentLibraryClient';
import { documentStorageNotice } from '../services/documentStorageNotice';
import { verifyDocumentAccess } from '../services/documentAccess';
import { filterDocumentLibrary } from '../viewmodels/filterDocumentLibrary';

interface DocumentLibraryViewProps {
  client: DocumentLibraryClient;
  passwordClient: IUploadsApiClient;
  emailClient: BudgetReportEmailClient;
  onBack?: () => void;
  onOpen: (document: LibraryDocument) => void;
}

type LibraryState = { kind: 'password' } | { kind: 'ready'; documents: LibraryDocument[] };

const groups: { value: LibraryDocumentGroup; label: string; empty: string }[] = [
  { value: 'budgets', label: 'Budget reports', empty: 'No budget reports available' },
  { value: 'payslips', label: 'Payslips', empty: 'No retained payslips' },
  { value: 'statements', label: 'Statements', empty: 'No retained statements' },
];

export function DocumentLibraryView({ client, passwordClient, onBack, onOpen, emailClient }: DocumentLibraryViewProps) {
  const { colors } = useAppTheme();
  const [group, setGroup] = useWorkspacePosition<LibraryDocumentGroup>('documentGroup', 'budgets');
  const [query, setQuery] = useWorkspacePosition('documentSearch', '');
  const [setup, setSetup] = useState(false);
  const load = useCallback(async (signal: AbortSignal): Promise<LibraryState> => {
    if (!(await verifyDocumentAccess(passwordClient, signal)).isSet) return { kind: 'password' };
    return { kind: 'ready', documents: await client.list(signal) };
  }, [client, passwordClient]);
  const state = useLoadBoundary('document-library', load);
  const loadStorage = useCallback((signal: AbortSignal) => client.storageFeatures(signal), [client]);
  const storage = useLoadBoundary('library-document-storage', loadStorage);
  const notice = documentStorageNotice(group, storage.data, Boolean(storage.failure));
  const refresh = () => { void state.refresh(); void storage.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const data = state.data;
  const results = data?.kind === 'ready' ? filterDocumentLibrary(data.documents, group, query) : [];

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Documents" description="Find budget reports and retained financial documents." onBack={onBack} />}
      refreshControl={refreshControl}>
      <LoadBoundary state={state} empty={false} loadingLabel="Checking document access" failureTitle="Couldn’t load documents"
        emptyTitle="No documents" emptyMessage="Available documents will appear here." onRetry={refresh}>
        <View style={styles.stack}>
          {data?.kind === 'password' ? <EmptyState icon="lock" title="Set a document password"
            message="This separate password protects your stored PDFs." actionLabel="Set password" onAction={() => setSetup(true)} /> : null}
          {data?.kind === 'ready' && state.failure?.kind !== 'forbidden' && state.failure?.kind !== 'sessionExpired' ? <>
            <PanelTabs label="Document type" value={group} options={groups} onChange={setGroup} />
            {notice ? <FeedbackNotice {...notice} variant="panel" tone="info" /> : null}
            {group === 'budgets' ? <BudgetReportEmailAction client={emailClient} /> : null}
            <SearchField placeholder="Search documents" value={query} onChangeText={setQuery} />
            {!results.length && !state.failure ? <EmptyState icon="search" title={query.trim() ? 'No matching documents' : groups.find(({ value }) => value === group)?.empty ?? 'No documents'}
              message={query.trim() ? 'Try another name, file name or description.' : 'Documents of this type will appear when available.'} actionLabel={query.trim() ? 'Clear search' : undefined} onAction={() => setQuery('')} /> : null}
            {results.map((doc) => <Panel key={String(doc.kind) + ':' + doc.id} style={styles.card}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{doc.name}</Text>
              <Text style={[typography.body, { color: colors.muted }]}>{doc.description}</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>{doc.fileName}</Text>
              {documentPdfPath(doc) ? <SheetAction icon="receipt" label="Open PDF" onPress={() => onOpen(doc)} /> :
                <StateText>PDF unavailable</StateText>}
            </Panel>)}
          </> : null}
        </View>
      </LoadBoundary>
      {setup && data?.kind === 'password' ? <DocumentPasswordDialog required visible client={passwordClient} onCancel={() => setSetup(false)}
        onSaved={() => { setSetup(false); refresh(); }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, card: { gap: spacing.xs } });
