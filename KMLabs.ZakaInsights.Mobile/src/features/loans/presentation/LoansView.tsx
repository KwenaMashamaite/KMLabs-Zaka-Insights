import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { ChartTrack } from '../../../shared/charts/ChartTrack';
import { LoanCreditCardsView, loanTabs } from './LoanCreditCardsView';
import type { LoansTab } from './LoanCreditCardsView';
import { ActionButton } from '../../../shared/components/ActionButton';
import { useCallback } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { LoansClient } from '../services/LoansClient';

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percent = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 });

export function LoansView({ client, onBack, onUploads }: { client: LoansClient; onBack?: () => void; onUploads: () => void }) {
  const { colors } = useAppTheme();
  const [tab, setTab] = useWorkspacePosition<LoansTab>('loansPanel', 'overview');
  const load = useCallback((signal: AbortSignal) => tab === 'overview' ? client.getOverview(signal) : Promise.resolve(null), [client, tab]);
  const state = useLoadBoundary('loan-overview', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  if (tab === 'cards') return <LoanCreditCardsView client={client} onBack={onBack} onTab={setTab} />;
  return <Screen backdrop="home" header={<ScreenHeader title="Loans & credit" description={tab === 'car' ? 'See what loan information is available in the app.' : 'See what you owe across your loans and credit cards.'} onBack={onBack} />}
    refreshControl={tab === 'overview' ? refreshControl : undefined}>
    <View style={{ gap: spacing.md }}>
      <PanelTabs<LoansTab> label="Loans views" value={tab} onChange={setTab}
        options={loanTabs} />
      {tab === 'car' ? <><FeedbackNotice title="Car finance isn’t available" message="ZakaInsights doesn’t show car finance balances at present."
        tone="info" variant="panel" /><ActionButton label="View credit cards" variant="secondary" onPress={() => setTab('cards')} /></> : <LoadBoundary state={state} loadingLabel="Loading debt overview" failureTitle="Couldn’t load your overview"
        empty={state.data?.categories.length === 0} emptyTitle="No debt information yet"
        emptyMessage="No debt balances to show yet."
        emptyActionLabel="Go to Uploads" onEmptyAction={onUploads} onRetry={refresh}>
        {state.data ? <View style={{ gap: spacing.md }}>
          <Panel>
            <Text style={[typography.caption, { color: colors.muted }]}>Total debt</Text>
            <Text style={[typography.display, { color: colors.text }]}>{money.format(state.data.totalDebt)}</Text>
          </Panel>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Debt breakdown</Text>
          {state.data.categories.map((row) => <Panel key={row.category} style={{ gap: spacing.xs }}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{row.displayName}</Text>
            <Text style={[typography.body, { color: colors.text }]}>{money.format(row.amountOwed)} · {percent.format(row.percentage)}% of total debt</Text>
            <DebtShareTrack value={row.percentage} />
          </Panel>)}
        </View> : null}
      </LoadBoundary>}
    </View>
  </Screen>;
}

function DebtShareTrack({ value }: { value: number }) {
  const { colors } = useAppTheme();
  return <View>
    <ChartTrack percent={value} color={colors.informationText} />
    <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.axis}>
      {[0, 50, 100].map((mark, index) => (
        <View key={mark} style={[styles.axisCell, index === 0 ? styles.start : index === 2 ? styles.end : styles.middle]}>
          <View style={[styles.tick, { backgroundColor: colors.border }]} />
          <Text style={[typography.caption, { color: colors.muted }]}>{mark}%</Text>
        </View>
      ))}
    </View>
  </View>;
}

const styles = StyleSheet.create({
  axis: { flexDirection: 'row' },
  axisCell: { flex: 1, minWidth: 0 },
  start: { alignItems: 'flex-start' },
  middle: { alignItems: 'center' },
  end: { alignItems: 'flex-end' },
  tick: { width: StyleSheet.hairlineWidth, height: 4 },
});
