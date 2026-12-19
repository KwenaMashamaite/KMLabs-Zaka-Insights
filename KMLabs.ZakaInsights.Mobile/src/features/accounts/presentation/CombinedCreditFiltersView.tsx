import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { CalendarDatePicker } from '../../../shared/components/CalendarDatePicker';
import { FilterChoiceSheet } from '../../../shared/components/FilterChoiceSheet';
import { FilterPage } from '../../../shared/components/FilterPage';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { spacing } from '../../../theme/layoutTokens';
import { portfolioProviderLabel } from '../viewmodels/accountPortfolio';
import { creditDateLabel, creditPreset, validCreditRange, type CreditDateRange } from '../viewmodels/creditPeriods';

export type CreditPeriod = '3' | '6' | '12' | 'custom';
export interface CombinedCreditFilters {
  provider: string | null;
  period: CreditPeriod;
  range: CreditDateRange;
}

const periodOptions = [
  { value: '3', label: 'Last 3 months' }, { value: '6', label: 'Last 6 months' },
  { value: '12', label: 'Last 12 months' }, { value: 'custom', label: 'Custom date range' },
] as const;

export const defaultCombinedCreditFilters = (): CombinedCreditFilters => ({
  provider: null, period: '6', range: creditPreset(6),
});
export const combinedCreditRange = ({ period, range }: CombinedCreditFilters) =>
  period === 'custom' ? range : creditPreset(period === '3' ? 3 : period === '12' ? 12 : 6);

interface CombinedCreditFiltersViewProps {
  applied: CombinedCreditFilters;
  providers: string[];
  earliest: string;
  onBack: () => void;
  onApply: (filters: CombinedCreditFilters) => void;
}

export function CombinedCreditFiltersView({ applied, providers, earliest, onApply, onBack }: CombinedCreditFiltersViewProps) {
  const [draft, setDraft] = useState(applied);
  const [picker, setPicker] = useState<'provider' | 'period' | keyof CreditDateRange>();
  const date = picker === 'from' || picker === 'to' ? picker : undefined;
  const valid = draft.period !== 'custom' || validCreditRange(draft.range);
  const closePicker = () => setPicker(undefined);

  return (
    <FilterPage title="Credit utilisation filters" onBack={onBack}
      footer={<ActionButton label="Apply filters" disabled={!valid} onPress={() => onApply(draft)} />}>
      <View style={styles.stack}>
        <View style={styles.field}>
          <AppArtwork name="calendar" size={24} />
          <View style={styles.control}>
            <SelectField label="Period" expanded={picker === 'period'}
              value={periodOptions.find(({ value }) => value === draft.period)?.label ?? 'Last 6 months'}
              onPress={() => setPicker('period')} />
          </View>
        </View>
        {draft.period === 'custom' ? <View style={styles.stack}>
          <SelectField label="From" value={creditDateLabel(draft.range.from)} onPress={() => setPicker('from')} />
          <SelectField label="To" value={creditDateLabel(draft.range.to)} onPress={() => setPicker('to')} />
          {!valid ? <FeedbackNotice title="Choose a valid date range"
            message="The end date must be on or after the start date and no later than today." /> : null}
        </View> : null}
        <View style={styles.field}>
          <AppArtwork name="accounts" size={24} />
          <View style={styles.control}>
            <SelectField label="Provider" value={draft.provider ? portfolioProviderLabel(draft.provider) : 'All providers'}
              expanded={picker === 'provider'} onPress={() => setPicker('provider')} />
          </View>
        </View>
        <ActionButton label="Reset filters" variant="secondary" onPress={() => setDraft(defaultCombinedCreditFilters())} />
      </View>
      {picker === 'period' ? <FilterChoiceSheet title="Choose a period" options={periodOptions} value={draft.period}
        onChange={(period) => setDraft((current) => ({
          ...current, period, range: period === 'custom' ? combinedCreditRange(current) : current.range,
        }))} onClose={closePicker} /> : null}
      {picker === 'provider' ? <FilterChoiceSheet title="Choose a provider" value={draft.provider}
        options={[null, ...new Set([...providers, ...(draft.provider ? [draft.provider] : [])])].map((value) => ({
          value, label: value ? portfolioProviderLabel(value) : 'All providers',
        }))} onChange={(provider) => setDraft((current) => ({ ...current, provider }))} onClose={closePicker} /> : null}
      {date ? <CalendarDatePicker value={draft.range[date]} start={[earliest, draft.range.from, draft.range.to].sort()[0]}
        end={creditPreset(6).to} onClose={closePicker} onSelect={(value) => setDraft((current) => ({
          ...current, range: { ...current.range, [date]: value },
        }))} /> : null}
    </FilterPage>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  field: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  control: { flex: 1, minWidth: 0 },
});
