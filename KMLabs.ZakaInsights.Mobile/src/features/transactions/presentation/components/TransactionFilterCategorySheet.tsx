import { UnderlineTabs } from 'kmlabs.components.reactnative';
import { useEffect, useRef, useState } from 'react';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import type { LoadSnapshot } from '../../../../shared/feedback/LoadController';
import type { FilterCategoryChoices } from '../../viewmodels/transactionFilterCategories';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { FilterChoiceRow } from './FilterChoiceRow';
import { GroupingHint } from './GroupingCategoryFields';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

interface TransactionFilterCategorySheetProps {
  selected: string;
  state: LoadSnapshot<FilterCategoryChoices> & { refresh: () => Promise<void> };
  onClose: () => void;
  onSelect: (category: string) => void;
}
const tabs = [{ value: 'bank', label: 'Bank categories' }, { value: 'custom', label: 'Custom categories' }] as const;
const equals = (a: string, b: string) => a.trim().toLowerCase() === b.trim().toLowerCase();

export function TransactionFilterCategorySheet({ selected, state, onClose, onSelect }: TransactionFilterCategorySheetProps) {
  const [tab, setTab] = useState<'bank' | 'custom'>(() => state.data?.custom.some(({ name }) => equals(name, selected)) ? 'custom' : 'bank');
  const [pending, setPending] = useState(selected);
  const initialTabResolved = useRef(Boolean(state.data));
  useEffect(() => {
    if (!initialTabResolved.current && state.data) {
      initialTabResolved.current = true;
      if (state.data.custom.some(({ name }) => equals(name, selected))) setTab('custom');
    }
  }, [state.data, selected]);
  const [search, setSearch] = useState('');
  const { iconFor } = useCategoryIconPreferences();
  const options = state.data?.[tab] ?? [];
  const matches = options.filter(({ name }) => name.toLowerCase().includes(search.trim().toLowerCase()));
  const valid = !pending || Boolean(state.data && [...state.data.bank, ...state.data.custom].some(({ name }) => equals(name, pending)));
  return (
    <BottomSheet visible title="Choose a category" onClose={onClose}
      footer={<SheetActionFooter><ActionButton label="Apply" disabled={!valid} onPress={() => onSelect(pending)} /></SheetActionFooter>}>
      <UnderlineTabs appearance="unfilled" options={tabs} value={tab} onChange={(value) => { initialTabResolved.current = true; setTab(value); setSearch(''); }} />
      <GroupingHint>{tab === 'bank' ? 'Categories from your banks used on the selected accounts during this period.'
        : 'Your own categories used across the selected accounts during this period.'}</GroupingHint>
      <SearchField accessibilityLabel={'Search ' + tab + ' categories'} placeholder={'Search ' + tab + ' categories'} value={search} onChangeText={setSearch} />
      <FilterChoiceRow label="Any category" leading={<TransactionCategoryArtwork category="Any category" size={30} />}
        selected={!pending} onPress={() => setPending('')} />
      {state.failure ? <ErrorState error={state.failure} title="Couldn’t load categories" busy={state.activity !== 'idle'}
        onRetry={() => void state.refresh()} /> : !state.data ? <LoadingSkeleton label="Loading categories" rows={3} />
        : options.length === 0 ? <FeedbackNotice title="No categories for this selection" tone="info" compact />
        : matches.length === 0 ? <FeedbackNotice title="No matching categories" tone="info" compact />
        : matches.map(({ name, icon }) => <FilterChoiceRow key={name} label={name}
          leading={<TransactionCategoryArtwork category={name} icon={icon ?? iconFor(name)} size={30} />}
          selected={equals(name, pending)} onPress={() => setPending(name)} />)}
    </BottomSheet>
  );
}
