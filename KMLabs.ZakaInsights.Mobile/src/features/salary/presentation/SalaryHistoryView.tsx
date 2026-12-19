import type { ReactNode } from 'react';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { buildSalaryIncrease, salaryHistoryPeriods, SalaryHistoryFilters } from '../viewmodels/salaryHistorySeries';
import { salaryOverviewRange } from '../viewmodels/salaryHistoryOverview';
import { useSalaryHistoryViewModel } from '../viewmodels/useSalaryHistoryViewModel';
import { SalaryIncreaseComparison } from './components/SalaryIncreaseComparison';
import { SalaryHistoryFiltersView, overviewMetricLabel } from './components/SalaryHistoryFiltersView';
import { SalaryHistoryOverviewFilters, SalaryLatestPay } from './components/SalaryHistoryOverviewHeader';
import { SalaryHistoryChart } from './components/SalaryHistoryChart';

interface SalaryHistoryViewProps {
  client: ISalaryApiClient;
  onBack?: () => void;
  workspaceTabs: ReactNode;
  mode?: 'history' | 'increase';
  filters: SalaryHistoryFilters;
  setFilters: (value: SalaryHistoryFilters) => void;
}

export function SalaryHistoryView({ client, onBack, workspaceTabs, filters, setFilters, mode = 'history' }: SalaryHistoryViewProps) {
  const model = useSalaryHistoryViewModel(client, filters);
  const [filtersVisible, setFiltersVisible] = useState(false);
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const available = model.state.data ?? [];
  const increasing = mode === 'increase';
  const comparison = increasing ? buildSalaryIncrease(available, filters) : undefined;
  const firstAvailable = available.map((item) => item.salaryMonth.slice(0, 10)).sort()[0];
  const day = new Date().toISOString().slice(0, 10);
  const start = [filters.from, firstAvailable ?? day].sort()[0];
  const end = [day, filters.to, ...available.map((item) => item.salaryMonth.slice(0, 10))].sort().at(-1) ?? day;
  const formatting = (value: string) => new Date(value + 'T00:00:00Z').toLocaleDateString('en-ZA', {
    day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
  });

  const scope = increasing ? comparison ? [comparison.earlier, comparison.later] : [] : model.points;
  const periodLabel = salaryOverviewRange(scope)
    ?? (filters.period === 'custom' ? `${formatting(filters.from)} – ${formatting(filters.to)}`
      : salaryHistoryPeriods.find(({ id }) => id === filters.period)?.label ?? filters.period);

  if (filtersVisible) {
    return (
      <SalaryHistoryFiltersView filters={filters} providers={model.providers} start={start} end={end}
        mode={mode} onApply={setFilters} onClose={() => setFiltersVisible(false)} />
    );
  }

  return (
    <Screen header={<ScreenHeader title={increasing ? 'Salary increase' : 'Salary history'} eyebrow="Salary" onBack={onBack}
      description={increasing ? 'Compare pay from the earliest and latest imported months.' : 'Track how your imported pay changes over time.'} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        {workspaceTabs}
        <SalaryHistoryOverviewFilters period={periodLabel}
          provider={filters.provider === 'All' ? 'All providers' : filters.provider}
          metric={overviewMetricLabel(filters.metric)} onOpen={() => setFiltersVisible(true)} />
        <LoadBoundary state={model.state} loadingLabel={increasing ? 'Loading salary comparison' : 'Loading salary history'}
          failureTitle={increasing ? 'Couldn’t load salary comparison' : 'Couldn’t load salary history'}
          empty={increasing ? !comparison : model.points.length === 0} emptyTitle={increasing ? 'Two salary months needed' : 'No salary history in this period'}
          emptyMessage="Choose another period or provider, or import more payslips."
          emptyActionLabel={increasing ? 'Choose filters' : undefined}
          onEmptyAction={increasing ? () => setFiltersVisible(true) : undefined} onRetry={refresh}>
          {increasing ? comparison ? <SalaryIncreaseComparison metric={filters.metric} {...comparison} /> : null
            : <>
              <SalaryLatestPay observed={model.observed} />
              <SalaryHistoryChart metric={filters.metric} points={model.points} observed={model.observed} />
            </>}
        </LoadBoundary>
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
