import { SheetActionFooter } from '../../../shared/components/SheetActionFooter';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { CalendarDatePicker } from '../../../shared/components/CalendarDatePicker';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing } from '../../../theme/layoutTokens';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { buildSalaryIncrease, salaryHistoryMetrics, salaryHistoryPeriods, SalaryHistoryFilters, validateHistoryDates } from '../viewmodels/salaryHistorySeries';
import { useSalaryHistoryViewModel } from '../viewmodels/useSalaryHistoryViewModel';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryChoiceSheet } from './components/SalaryChoiceSheet';
import { SalaryIncreaseComparison } from './components/SalaryIncreaseComparison';
import { SalaryHistoryChart } from './components/SalaryHistoryChart';
import { SalaryProviderSheet } from './components/SalaryProviderSheet';
import { SalaryWorkspaceTabs } from './components/SalaryWorkspaceTabs';
import { createSalaryStyles } from './salaryStyles';

interface SalaryHistoryViewProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'History' | 'Increase'>;
  mode?: 'history' | 'increase';
  filters: SalaryHistoryFilters;
  setFilters: (value: SalaryHistoryFilters) => void;
}

export function SalaryHistoryView({ client, navigation, filters, setFilters, mode = 'history' }: SalaryHistoryViewProps) {
  const { colors } = useAppTheme();
  const model = useSalaryHistoryViewModel(client, filters);
  const [overlay, setOverlay] = useState<'provider' | 'period' | 'metric' | null>(null);
  const [range, setRange] = useState<{ from: string; to: string } | null>(null);
  const [calendar, setCalendar] = useState<'from' | 'to' | null>(null);
  const rangeError = range ? validateHistoryDates(range.from, range.to) : undefined;
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const legacyStyles = createSalaryStyles(colors);
  const closeOverlay = () => setOverlay(null);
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

  function showRange() {
    closeOverlay();
    setRange({ from: filters.from, to: filters.to });
  }

  return (
    <Screen header={<ScreenHeader title={increasing ? 'Salary increase' : 'Salary history'} eyebrow="Salary" onBack={navigation.goBack}
      description={increasing ? 'Compare pay from the earliest and latest imported months.' : 'Track how your imported pay changes over time.'} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SalaryWorkspaceTabs active="history" onChange={(value) => {
          if (value === 'payslips') navigation.popTo('Payslips');
          if (value === 'benefits') navigation.popTo('Benefits');
        }} />
        {!increasing ? <View style={styles.footer}>
          <ActionButton style={styles.fill} label="Salary increase" variant="secondary" onPress={() => navigation.navigate('Increase')} />
          <ActionButton style={styles.fill} label="Annual salary" variant="secondary" onPress={() => navigation.navigate('Annual')} />
        </View> : null}
        <SelectField label="Provider" value={filters.provider === 'All' ? 'All providers' : filters.provider}
          onPress={() => setOverlay('provider')} expanded={overlay === 'provider'} />
        <SelectField label="Period" value={salaryHistoryPeriods.find(({ id }) => id === filters.period)?.label ?? filters.period}
          onPress={() => setOverlay('period')} expanded={overlay === 'period'} />
        {filters.period === 'custom' ? <SelectField label="Date range"
          value={`${formatting(filters.from)} – ${formatting(filters.to)}`} onPress={showRange} expanded={range !== null} /> : null}
        <SelectField label="Metric" value={salaryHistoryMetrics.find(({ id }) => id === filters.metric)?.label ?? 'All'}
          onPress={() => setOverlay('metric')} expanded={overlay === 'metric'} />
        <LoadBoundary state={model.state} loadingLabel={increasing ? 'Loading salary comparison' : 'Loading salary history'}
          failureTitle={increasing ? 'Couldn’t load salary comparison' : 'Couldn’t load salary history'}
          empty={increasing ? !comparison : model.points.length === 0} emptyTitle={increasing ? 'Two salary months needed' : 'No salary history in this period'}
          emptyMessage="Choose another period or provider, or import more payslips."
          emptyActionLabel={increasing ? 'Choose period' : undefined}
          onEmptyAction={increasing ? () => setOverlay('period') : undefined} onRetry={refresh}>
          {increasing ? comparison ? <SalaryIncreaseComparison metric={filters.metric} {...comparison} /> : null
            : <SalaryHistoryChart metric={filters.metric} points={model.points} observed={model.observed} latest={model.latest} summaryLabel={model.summaryLabel} summaryValue={model.summaryValue} />}
        </LoadBoundary>
      </View>
      {overlay === 'provider' ? <SalaryProviderSheet label="Choose provider" providers={model.providers} selectedProvider={filters.provider}
        onSelect={(provider) => setFilters({ ...filters, provider })} onClose={closeOverlay} /> : null}
      <SalaryChoiceSheet title="Choose period" labelFor={(value) => salaryHistoryPeriods.find(({ id }) => id === value)?.label ?? value}
        options={salaryHistoryPeriods.map(({ id }) => id)} selected={filters.period} styles={legacyStyles} visible={overlay === 'period'}
        onClose={closeOverlay} onSelect={(value) => {
          if (value === 'custom') showRange();
          else {
            const period = salaryHistoryPeriods.find(({ id }) => id === value)?.id;
            if (period) setFilters({ ...filters, period });
          }
        }} />
      <SalaryChoiceSheet title="Choose metric" labelFor={(value) => salaryHistoryMetrics.find(({ id }) => id === value)?.label ?? value}
        options={salaryHistoryMetrics.map(({ id }) => id)} selected={filters.metric} styles={legacyStyles} visible={overlay === 'metric'}
        onClose={closeOverlay} onSelect={(value) => {
          const metric = salaryHistoryMetrics.find(({ id }) => id === value)?.id;
          if (metric) setFilters({ ...filters, metric });
        }} />
      {range && !calendar ? <BottomSheet visible title="Custom date range" onClose={() => setRange(null)}
        footer={<SheetActionFooter>
          <ActionButton label="Cancel" variant="secondary" onPress={() => setRange(null)} />
          <ActionButton label="Apply dates" disabled={!!rangeError}
            onPress={() => { setFilters({ ...filters, ...range, period: 'custom' }); setRange(null); }} />
        </SheetActionFooter>}>
        <View style={styles.stack}>
          <SelectField label="From" value={formatting(range.from)} onPress={() => setCalendar('from')} />
          <SelectField label="To" value={formatting(range.to)} onPress={() => setCalendar('to')} />
          {rangeError ? <FeedbackNotice title={rangeError} compact /> : null}
        </View>
      </BottomSheet> : null}
      {range && calendar ? <CalendarDatePicker value={range[calendar]} start={start} end={end}
        onClose={() => setCalendar(null)} onSelect={(value) => setRange({ ...range, [calendar]: value })} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, footer: { flexDirection: 'row', gap: spacing.sm }, fill: { flex: 1 } });
