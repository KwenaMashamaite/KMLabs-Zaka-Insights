import { DatePicker } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { ActionButton } from './ActionButton';
import { BottomSheet } from './BottomSheet';
import { SheetActionFooter } from './SheetActionFooter';

interface CalendarDatePickerProps {
  value: string;
  start: string;
  end: string;
  onClose: () => void;
  onSelect: (value: string) => void;
}

export function CalendarDatePicker({ value, start, end, onClose, onSelect }: CalendarDatePickerProps) {
  const from = start.slice(0, 10);
  const until = end.slice(0, 10);
  const [draft, setDraft] = useState(value >= from && value <= until ? value : '');

  return <BottomSheet visible title="Choose a date" onClose={onClose}
    footer={<SheetActionFooter>
      <ActionButton label="Cancel" variant="secondary" onPress={onClose} />
      <ActionButton label="Use date" disabled={!draft} onPress={() => { onSelect(draft); onClose(); }} />
    </SheetActionFooter>}>
    <DatePicker value={draft || from} selectedValue={draft} min={from} max={until} choose={setDraft} />
  </BottomSheet>;
}
