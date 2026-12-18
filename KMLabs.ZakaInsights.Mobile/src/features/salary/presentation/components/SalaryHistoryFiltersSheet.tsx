import { useState, type ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { CalendarDatePicker } from '../../../../shared/components/CalendarDatePicker';
import { SelectField } from '../../../../shared/components/SelectField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { spacing } from '../../../../theme/layoutTokens';
import {
  initialSalaryHistoryFilters, salaryHistoryPeriods, validateHistoryDates, type SalaryHistoryFilters,
} from '../../viewmodels/salaryHistorySeries';
import { salaryOverviewMetrics } from '../../viewmodels/salaryHistoryOverview';

interface SalaryHistoryFiltersSheetProps {
  filters: SalaryHistoryFilters;
  mode?: 'history' | 'increase';
  providers: string[];
  start: string;
  end: string;
  onApply: (filters: SalaryHistoryFilters) => void;
  onClose: () => void;
}

const providerLabel = (value: string) => value === 'All' ? 'All providers' : value;
const metricOptions = [{ id: 'all', label: 'All metrics' }, ...salaryOverviewMetrics('all')] as const;
export const overviewMetricLabel = (metric: SalaryHistoryFilters['metric']) =>
  metricOptions.find(({ id }) => id === metric)?.label ?? 'All metrics';
const dateLabel = (value: string) => new Date(value + 'T00:00:00Z').toLocaleDateString('en-ZA', {
  day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
});
const changed = (a: SalaryHistoryFilters, b: SalaryHistoryFilters) =>
  a.provider !== b.provider || a.period !== b.period || a.metric !== b.metric
  || (a.period === 'custom' && (a.from !== b.from || a.to !== b.to));

export function SalaryHistoryFiltersSheet({ filters, providers, start, end, onApply, onClose, mode = 'history' }: SalaryHistoryFiltersSheetProps) {
  const [draft, setDraft] = useState(filters);
  const [expanded, setExpanded] = useState<'provider' | 'period' | 'metric' | null>(null);
  const [calendar, setCalendar] = useState<'from' | 'to' | null>(null);
  const defaults = initialSalaryHistoryFilters();
  const error = draft.period === 'custom' ? validateHistoryDates(draft.from, draft.to) : undefined;
  const choose = (update: Partial<SalaryHistoryFilters>) => { setDraft({ ...draft, ...update }); setExpanded(null); };

  if (calendar) {
    return <CalendarDatePicker value={draft[calendar]} start={[start, draft.from, draft.to].sort()[0]}
      end={[end, draft.from, draft.to].sort().at(-1) ?? end} onClose={() => setCalendar(null)}
      onSelect={(value) => { choose({ [calendar]: value }); setCalendar(null); }} />;
  }

  function selector(id: NonNullable<typeof expanded>, title: string, value: string, art: AppArtworkName, options: ReactNode) {
    return (
      <View style={styles.stack}>
        <View style={styles.field}>
          <AppArtwork name={art} size={24} />
          <View style={styles.control}>
            <SelectField label={title} value={value} onPress={() => setExpanded(expanded === id ? null : id)}
              expanded={expanded === id} />
          </View>
        </View>
        {expanded === id ? <View accessibilityRole="radiogroup" accessibilityLabel={title}>{options}</View> : null}
      </View>
    );
  }

  const reset = <ActionButton label="Reset" variant="secondary" disabled={!changed(draft, defaults)}
    onPress={() => { setDraft(defaults); setExpanded(null); }} />;
  const increasing = mode === 'increase';

  return (
    <BottomSheet visible title={increasing ? 'Salary increase filters' : 'Salary history filters'} onClose={onClose}
      footer={<SheetActionFooter>
        {increasing ? null : reset}
        <ActionButton label="Apply filters" disabled={!!error || !changed(draft, filters)} onPress={() => { onApply(draft); onClose(); }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {selector('provider', 'Provider', providerLabel(draft.provider), 'accounts',
          [...new Set([...providers, draft.provider])].map((provider) =>
            <SelectablePanel key={provider} label={providerLabel(provider)} selected={provider === draft.provider}
              onPress={() => choose({ provider })} />))}
        {selector('period', 'Period', salaryHistoryPeriods.find(({ id }) => id === draft.period)?.label ?? draft.period, 'calendar',
          salaryHistoryPeriods.map(({ id, label }) => <SelectablePanel key={id} label={label} selected={draft.period === id}
            onPress={() => choose({ period: id })} />))}
        {draft.period === 'custom' ? (
          <View style={styles.stack}>
            <SelectField label="From" value={dateLabel(draft.from)} onPress={() => setCalendar('from')} />
            <SelectField label="To" value={dateLabel(draft.to)} onPress={() => setCalendar('to')} />
            {error ? <FeedbackNotice title={error} compact /> : null}
          </View>
        ) : null}
        {selector('metric', 'Metric', overviewMetricLabel(draft.metric), 'chart', metricOptions.map(({ id, label }) =>
          <SelectablePanel key={id} label={label} selected={draft.metric === id} onPress={() => choose({ metric: id })} />))}
        {increasing ? <View style={styles.reset}>{reset}</View> : null}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  field: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  control: { flex: 1, minWidth: 0 },
  reset: { alignSelf: 'flex-start', paddingTop: spacing.xs },
});
