import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { FilterChoiceSheet } from '../../../../shared/components/FilterChoiceSheet';
import { FilterPage } from '../../../../shared/components/FilterPage';
import { SelectField } from '../../../../shared/components/SelectField';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { spacing } from '../../../../theme/layoutTokens';
import {
  annualMetricFilterLabel, annualMetrics, annualSalaryFiltersChanged, defaultAnnualSalaryFilters,
  type AnnualSalaryFilters,
} from '../../viewmodels/salaryAnnualPresentation';

interface SalaryAnnualFiltersViewProps {
  filters: AnnualSalaryFilters;
  providers: string[];
  onApply: (filters: AnnualSalaryFilters) => void;
  onClose: () => void;
}

const providerLabel = (value: string) => value === 'All' ? 'All providers' : value;
const metricOptions = [{ id: 'all', label: 'All metrics' }, ...annualMetrics] as const;

export function SalaryAnnualFiltersView({ filters, providers, onApply, onClose }: SalaryAnnualFiltersViewProps) {
  const [draft, setDraft] = useState(filters);
  const [picker, setPicker] = useState<'provider' | 'metric' | null>(null);
  function select(update: Partial<AnnualSalaryFilters>) {
    setDraft((current) => ({ ...current, ...update }));
  }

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
  return (
    <FilterPage title="Annual salary filters" onBack={onClose}
      footer={<SheetActionFooter>
        <ActionButton label="Apply filters" disabled={!annualSalaryFiltersChanged(draft, filters)}
          onPress={() => { onApply(draft); onClose(); }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {field('provider', 'Provider', providerLabel(draft.provider), 'accounts')}
        {field('metric', 'Metric', annualMetricFilterLabel(draft.metric), 'chart')}
        <View style={styles.reset}>
          <ActionButton label="Reset" variant="secondary" disabled={!annualSalaryFiltersChanged(draft, defaultAnnualSalaryFilters)}
            onPress={() => { setDraft(defaultAnnualSalaryFilters); setPicker(null); }} />
        </View>
      </View>
      {picker === 'provider' ? <FilterChoiceSheet title="Choose a provider" value={draft.provider} options={providerOptions}
        onChange={(provider) => select({ provider })} onClose={() => setPicker(null)} /> : null}
      {picker === 'metric' ? <FilterChoiceSheet title="Choose a metric" value={draft.metric} options={metrics}
        onChange={(metric) => select({ metric })} onClose={() => setPicker(null)} /> : null}
    </FilterPage>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  field: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  control: { flex: 1, minWidth: 0 },
  reset: { alignSelf: 'flex-start', paddingTop: spacing.xs },
});
