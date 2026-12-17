import { useState } from 'react';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import type { LoadSnapshot } from '../../../../shared/feedback/LoadController';
import { searchTransactionCategories } from '../../viewmodels/transactionFormatting';

interface TransactionFilterCategorySheetProps {
  selected: string;
  state: LoadSnapshot<string[]> & { refresh: () => Promise<void> };
  onClose: () => void;
  onSelect: (category: string) => void;
}

export function TransactionFilterCategorySheet({ selected, state, onClose, onSelect }: TransactionFilterCategorySheetProps) {
  const [search, setSearch] = useState('');
  const options = state.data ?? [];
  const matches = searchTransactionCategories(options, search);
  return (
    <BottomSheet visible title="Choose a category" subtitle="Categories available for the selected accounts and period." onClose={onClose}>
      <SearchField accessibilityLabel="Search categories" placeholder="Search categories" value={search} onChangeText={setSearch} />
      <SelectablePanel label="Any category" selected={!selected} onPress={() => onSelect('')} />
      {state.failure ? <ErrorState error={state.failure} title="Couldn’t load categories" busy={state.activity !== 'idle'}
        onRetry={() => void state.refresh()} /> : !state.data ? <LoadingSkeleton label="Loading categories" rows={3} />
        : options.length === 0 ? <FeedbackNotice title="No categories for this selection" tone="info" compact />
        : matches.length === 0 ? <FeedbackNotice title="No matching categories" tone="info" compact />
        : matches.map((category) => <SelectablePanel key={category} label={category}
          selected={category.toLowerCase() === selected.trim().toLowerCase()} onPress={() => onSelect(category)} />)}
    </BottomSheet>
  );
}
