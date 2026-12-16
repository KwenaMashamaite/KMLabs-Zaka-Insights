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
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { LibraryDocument, LibraryDocumentGroup } from '../models/LibraryDocument';
import type { DocumentLibraryClient } from '../services/DocumentLibraryClient';
import { verifyDocumentAccess } from '../services/documentAccess';
import { filterDocumentLibrary } from '../viewmodels/filterDocumentLibrary';

interface DocumentLibraryViewProps {
  client: DocumentLibraryClient;
  passwordClient: IUploadsApiClient;
  emailClient: BudgetReportEmailClient;
  onBack: () => void;
  onOpen: (document: LibraryDocument) => void;
}

type LibraryState = { kind: 'password' | 'security-error' }
  | { kind: 'ready'; documents: LibraryDocument[]; error?: string };

const groups: { value: LibraryDocumentGroup; label: string; empty: string }[] = [
  { value: 'budgets', label: 'Budget reports', empty: 'No budget reports available' },
  { value: 'payslips', label: 'Payslips', empty: 'No retained payslips' },
  { value: 'statements', label: 'Statements', empty: 'No retained statements' },
];

export function DocumentLibraryView({ client, passwordClient, onBack, onOpen, emailClient }: DocumentLibraryViewProps) {
  const { colors } = useAppTheme();
  const [group, setGroup] = useState<LibraryDocumentGroup>('budgets');
  const [query, setQuery] = useState('');
  const [setup, setSetup] = useState(false);
  const load = useCallback(async (signal: AbortSignal, previous?: LibraryState): Promise<LibraryState> => {
    try {
      if (!(await verifyDocumentAccess(passwordClient, signal)).isSet) return { kind: 'password' };
    } catch (failure) {
      if (signal.aborted) throw failure;
      return { kind: 'security-error' };
    }
    try { return { kind: 'ready', documents: await client.list(signal) }; }
    catch (failure) {
      if (signal.aborted || previous?.kind !== 'ready') throw failure;
      return { kind: 'ready', documents: previous.documents, error: loadFailureCopy(classifyLoadFailure(failure), true) };
    }
  }, [client, passwordClient]);
  const state = useLoadBoundary('document-library', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const data = state.data;
  const results = data?.kind === 'ready' ? filterDocumentLibrary(data.documents, group, query) : [];

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Documents" description="Find saved budget reports and imported financial documents." onBack={onBack} />}
      refreshControl={refreshControl}>
      <LoadBoundary state={state} empty={false} loadingLabel="Checking document access" failureTitle="Couldn’t load documents"
        emptyTitle="No documents" emptyMessage="Available documents will appear here." onRetry={refresh}>
        <View style={styles.stack}>
          {data?.kind === 'security-error' ? <FeedbackNotice title="Couldn’t verify document access" variant="panel" actionLabel="Try again" onAction={refresh} /> : null}
          {data?.kind === 'password' ? <FeedbackNotice title="Set a document password" variant="panel" tone="info"
            message="This separate password protects your stored PDFs." actionLabel="Set password" onAction={() => setSetup(true)} /> : null}
          {data?.kind === 'ready' ? <>
            <SegmentedTabs label="Document type" value={group} options={groups} onChange={setGroup} />
            {group === 'budgets' ? <BudgetReportEmailAction client={emailClient} /> : null}
            <SearchField placeholder="Search documents" value={query} onChangeText={setQuery} />
            {data.error ? <FeedbackNotice title="Couldn’t refresh documents" message={data.error} tone="warning" actionLabel="Try again" onAction={refresh} /> : null}
            {!results.length ? <FeedbackNotice title={query.trim() ? 'No matching documents' : groups.find(({ value }) => value === group)?.empty ?? 'No documents'}
              message={query.trim() ? 'Try another name, file name or description.' : 'Documents of this type will appear when available.'}
              tone="info" variant="panel" actionLabel={query.trim() ? 'Clear search' : undefined} onAction={() => setQuery('')} /> : null}
            {results.map((doc) => <Panel key={String(doc.kind) + ':' + doc.id} style={styles.card}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{doc.name}</Text>
              <Text style={[typography.body, { color: colors.muted }]}>{doc.description}</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>{doc.fileName}</Text>
              {documentPdfPath(doc) ? <SheetAction icon="receipt" label="Open PDF" onPress={() => onOpen(doc)} /> :
                <FeedbackNotice title="PDF unavailable" tone="info" compact />}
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
