import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { BudgetReportEmailAction } from './BudgetReportEmailAction';
import type { BudgetReportEmailClient } from '../services/BudgetReportEmailClient';
import type { DocumentPdfClient } from '../services/DocumentPdfClient';
import { documentPdfPath } from '../viewmodels/documentPdf';
import { useCallback, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { DocumentPasswordDialog } from '../../uploads/presentation/components/DocumentPasswordDialog';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { LibraryDocument, LibraryDocumentGroup } from '../models/LibraryDocument';
import type { DocumentLibraryClient } from '../services/DocumentLibraryClient';
import { libraryStorageNotice } from '../services/documentStorageNotice';
import { verifyDocumentAccess } from '../services/documentAccess';
import { filterDocumentLibrary, groupDocumentLibrary } from '../viewmodels/filterDocumentLibrary';
import { DocumentRow } from './DocumentRow';
import { DocumentActionSheet } from './DocumentActionSheet';

interface DocumentLibraryViewProps {
  client: DocumentLibraryClient;
  passwordClient: IUploadsApiClient;
  emailClient: BudgetReportEmailClient;
  pdf: DocumentPdfClient;
  onBack?: () => void;
}

type LibraryState = { kind: 'password' } | { kind: 'ready'; documents: LibraryDocument[] };

const groups: { value: LibraryDocumentGroup; label: string; empty: string; search: string }[] = [
  { value: 'budgets', label: 'Budget reports', empty: 'No budget reports available', search: 'Search budget reports' },
  { value: 'payslips', label: 'Payslips', empty: 'No payslips available', search: 'Search payslips' },
  { value: 'carFinance', label: 'Car finance', empty: 'No car finance statements available', search: 'Search car finance statements' },
  { value: 'statements', label: 'Statements', empty: 'No statements available', search: 'Search statements' },
];

export function DocumentLibraryView({ client, passwordClient, onBack, pdf, emailClient }: DocumentLibraryViewProps) {
  const { colors } = useAppTheme();
  const [group, setGroup] = useWorkspacePosition<LibraryDocumentGroup>('documentGroup', 'budgets');
  const [query, setQuery] = useWorkspacePosition('documentSearch', '');
  const [setup, setSetup] = useState(false);
  const [selected, setSelected] = useState<LibraryDocument>();
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const load = useCallback(async (signal: AbortSignal): Promise<LibraryState> => {
    if (!(await verifyDocumentAccess(passwordClient, signal)).isSet) return { kind: 'password' };
    return { kind: 'ready', documents: await client.list(signal) };
  }, [client, passwordClient]);
  const state = useLoadBoundary('document-library', load);
  const loadStorage = useCallback((signal: AbortSignal) => client.storageFeatures(signal), [client]);
  const storage = useLoadBoundary('library-document-storage', loadStorage);
  const notice = libraryStorageNotice(group, storage.data, Boolean(storage.failure));
  const refresh = () => { void state.refresh(); void storage.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const data = state.data;
  const results = data?.kind === 'ready' ? filterDocumentLibrary(data.documents, group, query) : [];
  const sections = groupDocumentLibrary(results, group);
  const option = groups.find(({ value }) => value === group);
  const ready = data?.kind === 'ready' && state.failure?.kind !== 'forbidden' && state.failure?.kind !== 'sessionExpired';

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Documents" description="Find and open your financial PDFs." onBack={onBack} />}
      refreshControl={refreshControl}>
      <LoadBoundary state={state} empty={false} loadingLabel="Checking document access" failureTitle="Couldn’t load documents"
        emptyTitle="No documents" emptyMessage="Available documents will appear here." onRetry={refresh}>
        <View style={styles.stack}>
          {data?.kind === 'password' ? <Panel><EmptyState icon="lock" title="Protect your documents"
            message="Set a separate password to open your protected PDFs." actionLabel="Set document password" onAction={() => setSetup(true)} /></Panel> : null}
          {ready ? <>
            <PanelTabs label="Document type" value={group} options={groups.map(({ value, label }) => ({
              value, label, panel: value === group && notice ? { ...notice, tone: 'info' as const } : undefined,
            }))} onChange={(value) => { setGroup(value); setQuery(''); }} />
            <SearchField placeholder={option?.search ?? 'Search documents'} value={query} onChangeText={setQuery} />
            {group === 'budgets' ? <BudgetReportEmailAction client={emailClient} /> : null}
            {!results.length && !state.failure ? <EmptyState icon="search" title={query.trim() ? 'No matching documents' : option?.empty ?? 'No documents'}
              message={query.trim() ? 'Try another name, file name or description.' : 'Documents of this type will appear when available.'} actionLabel={query.trim() ? 'Clear search' : undefined} onAction={() => setQuery('')} /> : null}
            {sections.map((section, index) => {
              const key = group + ':' + section.key;
              const open = expanded[key] ?? (Boolean(query.trim()) || index < ((group === 'statements' || group === 'carFinance') ? 2 : 1));
              return <View key={key} style={styles.section}>
                <Pressable accessibilityRole="button" accessibilityLabel={section.label + ', ' + section.documents.length + ' documents'} accessibilityState={{ expanded: open }}
                  onPress={() => setExpanded((old) => ({ ...old, [key]: !open }))} style={styles.sectionHeading}>
                  <Text style={[typography.contentHeading, { color: colors.text }]}>{section.label}</Text>
                  <View style={[styles.count, { backgroundColor: colors.surfaceRaised }]}>
                    <Text style={[typography.caption, { color: colors.text }]}>{section.documents.length}</Text>
                  </View>
                  <View style={styles.spacer} />
                  <View style={open ? styles.up : undefined}><ControlIcon name="chevron-down" color={colors.muted} size={18} /></View>
                </Pressable>
                {open ? <Panel>{section.documents.map((document, rowIndex) => (
                  <DocumentRow key={String(document.kind) + ':' + document.id} document={document}
                    style={rowIndex < section.documents.length - 1 ? { borderBottomWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder } : undefined}
                    onPress={documentPdfPath(document) ? () => setSelected(document) : undefined} />
                ))}</Panel> : null}
              </View>;
            })}
          </> : null}
        </View>
      </LoadBoundary>
      {selected && ready ? <DocumentActionSheet document={selected} client={client} pdf={pdf} passwordClient={passwordClient} emailClient={emailClient}
        onClose={() => setSelected(undefined)} onPasswordRequired={() => { setSelected(undefined); setSetup(true); refresh(); }} /> : null}
      {setup && data?.kind === 'password' ? <DocumentPasswordDialog required visible client={passwordClient} onCancel={() => setSetup(false)}
        onSaved={() => { setSetup(false); refresh(); }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  section: { gap: spacing.sm },
  sectionHeading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 44 },
  count: { minWidth: 24, borderRadius: radius.sm, alignItems: 'center', paddingHorizontal: spacing.xs, paddingVertical: 4 },
  spacer: { flex: 1 },
  up: { transform: [{ rotate: '180deg' }] },
});
