import { useState } from 'react';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { SelectField } from '../../../../shared/components/SelectField';
import { categoryPickerHasSelection, type FilterCategoryChoices } from '../../viewmodels/transactionFilterCategories';
import { TransactionCategoryPickerContent } from './TransactionCategoryPickerContent';

interface ProviderCategorySelectorProps {
  provider: string;
  label?: string;
  choices: FilterCategoryChoices;
  category?: string;
  disabled: boolean;
  valueWhenEmpty: string;
  error?: string;
  onChange: (category: string) => void;
}

export function ProviderCategorySelector({
  provider, choices, category, disabled, valueWhenEmpty, error, onChange, label = 'New category',
}: ProviderCategorySelectorProps) {
  const [open, setOpen] = useState(false);
  const [pending, setPending] = useState<string>();
  const canConfirm = pending !== undefined && categoryPickerHasSelection(choices, pending);

  function close() {
    setOpen(false);
    setPending(undefined);
  }

  return <>
    <SelectField label={label} value={category ?? valueWhenEmpty} disabled={disabled} expanded={open} error={error}
      onPress={() => { setPending(category); setOpen(true); }} />
    {open ? <BottomSheet visible title="Choose a category" onClose={close}
      footer={<SheetActionFooter>
        <ActionButton label="Use category" disabled={!canConfirm} variant="primary" onPress={() => {
          if (!canConfirm) return;
          onChange(pending);
          close();
        }} />
      </SheetActionFooter>}>
      <TransactionCategoryPickerContent selected={pending} choices={choices}
        bankGuidance={'Categories available from ' + bankProviderPresentation(provider).label + '.'} onSelect={setPending} />
    </BottomSheet> : null}
  </>;
}
