import { EmptyState } from '../../../shared/feedback/EmptyState';
import { useState } from 'react';
import { sourceCitationUrl } from '../viewmodels/sourceCitation';
import { Linking, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { FinancialChatAnswer, FinancialChatRecordDestination, FinancialDestination } from '../models/FinancialChatAnswer';
import { chatDestination, financialWriteDestinations, tableRows } from '../viewmodels/structuredAnswer';

const relatedLabels = { transactions: 'View referenced transactions', budgets: 'Open Budgets', savings: 'Open Savings', accounts: 'Open Accounts',
  loans: 'Open Loans & credit', reports: 'Open Reports' } as const;

export function StructuredChatAnswer({ assistantName, answer, onOpen, onOpenRecord }: { assistantName: string; answer: FinancialChatAnswer; onOpen: (destination: FinancialDestination) => void;
  onOpenRecord?: (destination: FinancialChatRecordDestination) => Promise<boolean> }) {
  const [openingRecord, setOpeningRecord] = useState(false);
  const [recordError, setRecordError] = useState(false);
  const records = financialWriteDestinations(answer.writeDestinations);
  const [sourceError, setSourceError] = useState(false);
  const { colors } = useAppTheme();
  const related = answer.relatedPage && chatDestination(answer.relatedPage.page, answer.relatedPage.transactionReferences);
  const rows = tableRows(answer.table?.columns, answer.table?.rows);
  return <View style={{ gap: spacing.sm }}>
    <Panel style={{ gap: spacing.sm }}>
      <Text style={[typography.caption, { color: colors.muted }]}>{assistantName}</Text>
      <Text selectable style={[typography.body, { color: colors.text }]}>{answer.summary}</Text>
    </Panel>
    {Array.isArray(answer.metrics) && answer.metrics.length ? <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm }}>
      {answer.metrics.filter((item) => typeof item?.label === 'string' && typeof item.value === 'string').slice(0, 3).map((item, i) =>
        <Panel key={i} style={{ flexBasis: 125, flexGrow: 1, flexShrink: 1, gap: spacing.xs }}>
          <Text style={[typography.caption, { color: colors.muted }]}>{item.label}</Text>
          <Text selectable style={[typography.contentHeading, { color: item.tone === 1 || item.tone === 'Positive' ? colors.positive
            : item.tone === 2 || item.tone === 'Warning' ? colors.error : colors.text }]}>{item.value}</Text>
          {typeof item.context === 'string' && item.context ? <Text style={[typography.caption, { color: colors.muted }]}>{item.context}</Text> : null}
        </Panel>)}
    </View> : null}
    {answer.table && rows.length ? <Panel style={{ gap: spacing.md }}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>
        {typeof answer.table.title === 'string' && answer.table.title ? answer.table.title : 'Breakdown'}</Text>
      {rows.map((row, i) => <View key={i} style={{ gap: spacing.xs, borderBottomWidth: i === rows.length - 1 ? 0 : 1,
        borderBottomColor: colors.border, paddingBottom: spacing.xs }}>
        {row.map((value, column) => <View key={column} style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs, justifyContent: 'space-between' }}>
          <Text style={[typography.caption, { color: colors.muted }]}>{answer.table?.columns[column]}</Text>
          <Text selectable style={[typography.body, { color: colors.text, flexShrink: 1 }]}>{value}</Text>
        </View>)}
      </View>)}
    </Panel> : null}
    {Array.isArray(answer.highlights) ? answer.highlights.filter((item) => typeof item?.title === 'string' && typeof item.detail === 'string')
      .slice(0, 3).map((item, i) => <FeedbackNotice key={i} title={item.title} message={item.detail} tone={
        item.tone === 1 || item.tone === 'Positive' ? 'success' : item.tone === 2 || item.tone === 'Warning' ? 'warning' : 'info'} />) : null}
    {Array.isArray(answer.details) ? answer.details.filter((item) => typeof item === 'string' && item.trim()).slice(0, 12).map((item, i) =>
      <Text selectable key={i} style={[typography.body, { color: colors.text }]}>{item}</Text>) : null}
    {Array.isArray(answer.sources) && answer.sources.length ? <Panel style={{ gap: spacing.sm }}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Sources</Text>
      {answer.sources.filter((item) => typeof item?.title === 'string').slice(0, 12).map((item, i) => {
        const url = sourceCitationUrl(item.url);
        return <View key={i} style={{ gap: spacing.xs }}>
          {url ? <ActionButton label={item.title} variant="secondary" onPress={() => {
            setSourceError(false);
            void Linking.openURL(url).catch(() => setSourceError(true));
          }} /> : <Text selectable style={[typography.body, { color: colors.text }]}>{item.title}</Text>}
          <Text selectable style={[typography.caption, { color: colors.muted }]}>{[item.publisher, item.publishedDate]
            .filter((value) => typeof value === 'string' && value.trim()).join(' · ')}</Text>
        </View>;
      })}
      {sourceError ? <FeedbackNotice title="Couldn’t open this source" message="Your chat is unchanged. Try again in a moment." /> : null}
    </Panel> : null}
    {onOpenRecord ? records.map(record => <ActionButton key={`${record.kind}-${record.recordId}-${record.period}-${record.provider ?? ''}`}
      label={record.kind === 2 ? 'Open budget item' : record.kind === 3 ? 'Open transaction' : record.kind === 4 ? 'Open savings goal' : record.kind === 5 ? 'Open savings target' : 'Open budget period'} variant="secondary" disabled={openingRecord} onPress={() => {
        setOpeningRecord(true);
        setRecordError(false);
        void onOpenRecord(record).then(opened => setRecordError(!opened)).catch(() => setRecordError(true))
          .finally(() => setOpeningRecord(false));
      }} />) : null}
    {recordError ? <FeedbackNotice title="This exact record could not be opened" tone="warning" /> : null}
    {related ? <ActionButton label={relatedLabels[related.page]} variant="secondary" onPress={() => onOpen(related)} /> :
      answer.relatedPage ? <EmptyState icon="search" compact title="Related records aren’t available" /> : null}
  </View>;
}
