import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { FilterChoiceSheet } from '../../../../shared/components/FilterChoiceSheet';
import { FilterPage } from '../../../../shared/components/FilterPage';
import { CalendarDatePicker } from '../../../../shared/components/CalendarDatePicker';
import { SelectField } from '../../../../shared/components/SelectField';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { spacing } from '../../../../theme/layoutTokens';
import {
  initialSalaryHistoryFilters, salaryHistoryPeriods, validateHistoryDates, type SalaryHistoryFilters,
} from '../../viewmodels/salaryHistorySeries';
import { salaryOverviewMetrics } from '../../viewmodels/salaryHistoryOverview';

interface SalaryHistoryFiltersViewProps {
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

export function SalaryHistoryFiltersView({ filters, providers, start, end, onApply, onClose, mode = 'history' }: SalaryHistoryFiltersViewProps) {
  const [draft, setDraft] = useState(filters);
  const [picker, setPicker] = useState<'provider' | 'period' | 'metric' | 'from' | 'to' | null>(null);
  const calendar = picker === 'from' || picker === 'to' ? picker : null;
  const defaults = initialSalaryHistoryFilters();
  const error = draft.period === 'custom' ? validateHistoryDates(draft.from, draft.to) : undefined;
  const choose = (update: Partial<SalaryHistoryFilters>) => { setDraft((current) => ({ ...current, ...update })); };

  function field(id: NonNullable<typeof picker>, label: string, value: string, icon: AppArtworkName) {
    return (
      <View style={styles.field}>
        <AppArtwork name={icon} size={24} />
        <View style={styles.control}>
          <SelectField label={label} value={value} expanded={picker === id} onPress={() => setPicker(id)} />
        </View>
      </View>
    );
  }

  const providerOptions = [...new Set([...providers, draft.provider])]
    .map((provider) => ({ value: provider, label: providerLabel(provider) }));
  const metrics = metricOptions.map(({ id, label }) => ({ value: id, label }));
  const reset = <ActionButton label="Reset" variant="secondary" disabled={!changed(draft, defaults)}
    onPress={() => { setDraft(defaults); setPicker(null); }} />;
  const increasing = mode === 'increase';

  return (
    <FilterPage title={increasing ? 'Salary increase filters' : 'Salary history filters'} onBack={onClose}
      footer={<SheetActionFooter>
        {increasing ? null : reset}
        <ActionButton label="Apply filters" disabled={!!error || !changed(draft, filters)} onPress={() => { onApply(draft); onClose(); }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {field('provider', 'Provider', providerLabel(draft.provider), 'accounts')}
        {field('period', 'Period', salaryHistoryPeriods.find(({ id }) => id === draft.period)?.label ?? draft.period, 'calendar')}
        {draft.period === 'custom' ? (
          <View style={styles.stack}>
            <SelectField label="From" value={dateLabel(draft.from)} onPress={() => setPicker('from')} />
            <SelectField label="To" value={dateLabel(draft.to)} onPress={() => setPicker('to')} />
            {error ? <FeedbackNotice title={error} compact /> : null}
          </View>
        ) : null}
        {field('metric', 'Metric', overviewMetricLabel(draft.metric), 'chart')}
        {increasing ? <View style={styles.reset}>{reset}</View> : null}
      </View>
      {picker === 'provider' ? <FilterChoiceSheet title="Choose a provider" value={draft.provider} options={providerOptions}
        onChange={(provider) => choose({ provider })} onClose={() => setPicker(null)} /> : null}
      {picker === 'metric' ? <FilterChoiceSheet title="Choose a metric" value={draft.metric} options={metrics}
        onChange={(metric) => choose({ metric })} onClose={() => setPicker(null)} /> : null}
      {picker === 'period' ? <FilterChoiceSheet title="Choose a period" value={draft.period}
        options={salaryHistoryPeriods.map(({ id, label }) => ({ value: id, label }))}
        onChange={(period) => choose({ period })} onClose={() => setPicker(null)} /> : null}
      {calendar ? <CalendarDatePicker value={draft[calendar]} start={[start, draft.from, draft.to].sort()[0]}
        end={[end, draft.from, draft.to].sort().at(-1) ?? end} onClose={() => setPicker(null)}
        onSelect={(value) => choose({ [calendar]: value })} /> : null}
    </FilterPage>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  field: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  control: { flex: 1, minWidth: 0 },
  reset: { alignSelf: 'flex-start', paddingTop: spacing.xs },
});
