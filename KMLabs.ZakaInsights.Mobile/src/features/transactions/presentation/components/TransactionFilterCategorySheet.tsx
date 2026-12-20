import { useState } from 'react';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import type { LoadSnapshot } from '../../../../shared/feedback/LoadController';
import { categoryPickerHasSelection, type FilterCategoryChoices } from '../../viewmodels/transactionFilterCategories';
import { TransactionCategoryPickerContent } from './TransactionCategoryPickerContent';

interface TransactionFilterCategorySheetProps {
  selected: string;
  state: LoadSnapshot<FilterCategoryChoices> & { refresh: () => Promise<void> };
  onClose: () => void;
  onSelect: (category: string) => void;
}
export function TransactionFilterCategorySheet({ selected, state, onClose, onSelect }: TransactionFilterCategorySheetProps) {
  const [pending, setPending] = useState(selected);
  const valid = categoryPickerHasSelection(state.data, pending, true);
  return <BottomSheet visible title="Choose a category" onClose={onClose}
    footer={<SheetActionFooter><ActionButton label="Apply" disabled={!valid} onPress={() => { if (valid) onSelect(pending); }} /></SheetActionFooter>}>
    <TransactionCategoryPickerContent selected={pending} state={state} allowAny
      bankGuidance="Categories from your banks used on the selected accounts during this period." onSelect={setPending} />
  </BottomSheet>;
}
