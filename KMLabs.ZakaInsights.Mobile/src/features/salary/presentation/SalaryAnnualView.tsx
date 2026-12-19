import { useCallback, useState, type ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { ISalaryApiClient } from '../services/ISalaryApiClient';
import { annualMetricFilterLabel, presentAnnualSalary, type AnnualSalaryFilters } from '../viewmodels/salaryAnnualPresentation';
import { annualSalaryRows } from '../viewmodels/salaryPayslipDetails';
import { formatCurrency, payslipProviders } from '../viewmodels/salaryPayslipList';
import { SalaryAnnualComparison } from './components/SalaryAnnualComparison';
import { SalaryAnnualFiltersView } from './components/SalaryAnnualFiltersView';
import { SalaryHistoryOverviewFilters } from './components/SalaryHistoryOverviewHeader';

interface SalaryAnnualViewProps {
  client: ISalaryApiClient;
  filters: AnnualSalaryFilters;
  onFiltersChange: (filters: AnnualSalaryFilters) => void;
  onBack?: () => void;
  workspaceTabs: ReactNode;
}

export function SalaryAnnualView({ client, filters, onFiltersChange, onBack, workspaceTabs }: SalaryAnnualViewProps) {
  const { colors } = useAppTheme();
  const [filtersVisible, setFiltersVisible] = useState(false);
  const load = useCallback((signal: AbortSignal) => client.getPaySlips(signal), [client]);
  const state = useLoadBoundary('salary-annual', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const paySlips = state.data ?? [];
  const rows = annualSalaryRows(paySlips, filters.provider);
  const { period, latest, headline, amount, metrics } = presentAnnualSalary(rows, filters.metric);
  const openFilters = () => setFiltersVisible(true);

  if (filtersVisible) {
    return (
      <SalaryAnnualFiltersView filters={filters} providers={payslipProviders(paySlips)}
        onApply={onFiltersChange} onClose={() => setFiltersVisible(false)} />
    );
  }

  return (
    <Screen header={<ScreenHeader title="Annual salary" eyebrow="Salary history"
      description="Compare your pay by calendar year." onBack={onBack} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        {workspaceTabs}
        <SalaryHistoryOverviewFilters period={period} provider={filters.provider === 'All' ? 'All providers' : filters.provider}
          metric={annualMetricFilterLabel(filters.metric)} onOpen={openFilters} />
        <LoadBoundary state={state} empty={rows.length === 0} loadingLabel="Loading annual salary" failureTitle="Couldn’t load annual salary"
          emptyTitle="No annual salary data" emptyMessage="Choose another provider or import payslips to see annual totals."
          emptyActionLabel="Choose filters" onEmptyAction={openFilters} onRetry={refresh}>
          {latest && amount !== undefined ? (
            <Panel style={styles.summary}>
              <View style={styles.copy}>
                <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.informationText }]}>
                  {latest.year} {headline}
                </Text>
                <Text style={[typography.display, styles.amount, { color: colors.text }]}>{formatCurrency(amount)}</Text>
                <Text style={[typography.body, { color: colors.muted }]}>{latest.months} of 12 months covered</Text>
              </View>
              <AppArtwork name="wallet" size={50} />
            </Panel>
          ) : null}
          <SalaryAnnualComparison rows={rows} metrics={metrics} />
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  summary: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  copy: { flexGrow: 1, flexShrink: 1, flexBasis: '67%', minWidth: 0, gap: spacing.xs },
  amount: { fontVariant: ['tabular-nums'] },
});
