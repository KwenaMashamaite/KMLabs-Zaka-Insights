import { EmptyState } from '../../../../shared/feedback/EmptyState';
import { useEffect, useRef, useState } from 'react';
import { SearchField } from '../../../../shared/components/SearchField';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import type { LoadSnapshot } from '../../../../shared/feedback/LoadController';
import { categoryPickerKey, type FilterCategoryChoices } from '../../viewmodels/transactionFilterCategories';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { FilterChoiceRow } from './FilterChoiceRow';
import { UnderlineTabs } from 'kmlabs.components.reactnative';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

interface TransactionCategoryPickerContentProps {
  selected?: string;
  choices?: FilterCategoryChoices;
  state?: LoadSnapshot<FilterCategoryChoices> & { refresh: () => Promise<void> };
  allowAny?: boolean;
  bankGuidance: string;
  customGuidance?: string;
  onSelect: (category: string) => void;
}

const tabs = [{ value: 'bank', label: 'Bank categories' }, { value: 'custom', label: 'Custom categories' }] as const;
const equals = (a: string, b?: string) => b !== undefined && categoryPickerKey(a) === categoryPickerKey(b);

/** One category-choice design for transaction filters, edits, split lines and matching rules. */
export function TransactionCategoryPickerContent({ selected, choices, state, allowAny = false, bankGuidance, customGuidance = 'Your own categories are available across all banks.', onSelect }: TransactionCategoryPickerContentProps) {
  const { colors } = useAppTheme();
  const data = choices ?? state?.data;
  const [tab, setTab] = useState<'bank' | 'custom'>(() => data?.custom.some(({ name }) => equals(name, selected)) ? 'custom' : 'bank');
  const initialTabResolved = useRef(Boolean(data));
  useEffect(() => {
    if (!initialTabResolved.current && data) {
      initialTabResolved.current = true;
      if (data.custom.some(({ name }) => equals(name, selected))) setTab('custom');
    }
  }, [data, selected]);
  const [search, setSearch] = useState('');
  const { iconFor } = useCategoryIconPreferences();
  const options = data?.[tab] ?? [];
  const matches = options.filter(({ name }) => categoryPickerKey(name).includes(categoryPickerKey(search)));
  return <>
    <UnderlineTabs appearance="unfilled" options={tabs.map((option) => ({
      ...option, panel: { tone: 'info' as const, message: option.value === 'bank' ? bankGuidance : customGuidance,
        palette: { backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border, color: colors.feedback.info.foreground } },
    }))} value={tab} onChange={(value) => { initialTabResolved.current = true; setTab(value); setSearch(''); }} />
    <SearchField accessibilityLabel={'Search ' + tab + ' categories'} placeholder={'Search ' + tab + ' categories'} value={search} onChangeText={setSearch} />
    {allowAny ? <FilterChoiceRow label="Any category" leading={<TransactionCategoryArtwork category="Any category" size={30} />}
      selected={selected === ''} onPress={() => onSelect('')} /> : null}
    {state?.failure ? <ErrorState error={state.failure} title="Couldn’t load categories" busy={state.activity !== 'idle'}
      onRetry={() => void state.refresh()} /> : !data ? <LoadingSkeleton label="Loading categories" rows={3} />
      : options.length === 0 ? <EmptyState icon="category" title={tab === 'custom' ? 'No custom categories yet' : 'No categories for this selection'} compact />
      : matches.length === 0 ? <EmptyState icon="search" title="No matching categories" compact />
      : matches.map(({ name, icon }) => <FilterChoiceRow key={name} label={name}
        leading={<TransactionCategoryArtwork category={name} icon={icon ?? iconFor(name)} size={30} />}
        selected={equals(name, selected)} onPress={() => onSelect(name)} />)}
  </>;
}
