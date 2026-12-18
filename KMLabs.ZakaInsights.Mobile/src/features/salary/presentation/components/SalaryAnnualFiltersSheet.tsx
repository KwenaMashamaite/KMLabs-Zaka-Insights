import { useState, type ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SelectField } from '../../../../shared/components/SelectField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { spacing } from '../../../../theme/layoutTokens';
import {
  annualMetricFilterLabel, annualMetrics, annualSalaryFiltersChanged, defaultAnnualSalaryFilters,
  type AnnualSalaryFilters,
} from '../../viewmodels/salaryAnnualPresentation';

interface SalaryAnnualFiltersSheetProps {
  filters: AnnualSalaryFilters;
  providers: string[];
  onApply: (filters: AnnualSalaryFilters) => void;
  onClose: () => void;
}

const providerLabel = (value: string) => value === 'All' ? 'All providers' : value;
const metricOptions = [{ id: 'all', label: 'All metrics' }, ...annualMetrics] as const;

export function SalaryAnnualFiltersSheet({ filters, providers, onApply, onClose }: SalaryAnnualFiltersSheetProps) {
  const [draft, setDraft] = useState(filters);
  const [expanded, setExpanded] = useState<'provider' | 'metric' | null>(null);
  function select(update: Partial<AnnualSalaryFilters>) {
    setDraft((current) => ({ ...current, ...update }));
    setExpanded(null);
  }

  function field(id: NonNullable<typeof expanded>, label: string, value: string, icon: AppArtworkName, options: ReactNode) {
    return (
      <View style={styles.stack}>
        <View style={styles.field}>
          <AppArtwork name={icon} size={24} />
          <View style={styles.control}>
            <SelectField label={label} value={value} expanded={expanded === id}
              onPress={() => setExpanded(expanded === id ? null : id)} />
          </View>
        </View>
        {expanded === id ? <View accessibilityRole="radiogroup" accessibilityLabel={label}>{options}</View> : null}
      </View>
    );
  }

  return (
    <BottomSheet visible title="Annual salary filters" onClose={onClose}
      footer={<SheetActionFooter>
        <ActionButton label="Apply filters" disabled={!annualSalaryFiltersChanged(draft, filters)}
          onPress={() => { onApply(draft); onClose(); }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {field('provider', 'Provider', providerLabel(draft.provider), 'accounts',
          [...new Set([...providers, draft.provider])].map((provider) =>
            <SelectablePanel key={provider} label={providerLabel(provider)} selected={provider === draft.provider}
              onPress={() => select({ provider })} />))}
        {field('metric', 'Metric', annualMetricFilterLabel(draft.metric), 'chart',
          metricOptions.map(({ id, label }) =>
            <SelectablePanel key={id} label={label} selected={id === draft.metric} onPress={() => select({ metric: id })} />))}
        <View style={styles.reset}>
          <ActionButton label="Reset" variant="secondary" disabled={!annualSalaryFiltersChanged(draft, defaultAnnualSalaryFilters)}
            onPress={() => { setDraft(defaultAnnualSalaryFilters); setExpanded(null); }} />
        </View>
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
