import { DatePicker } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { ActionButton } from './ActionButton';
import { BottomSheet } from './BottomSheet';
import { SheetActionFooter } from './SheetActionFooter';

interface CalendarDatePickerProps {
  value: string;
  start: string;
  end: string;
  title?: string;
  subtitle?: string;
  actionLabel?: string;
  onClose: () => void;
  onSelect: (value: string) => void;
}

export function CalendarDatePicker({ value, start, end, title = "Choose a date", subtitle, actionLabel = "Use date", onClose, onSelect }: CalendarDatePickerProps) {
  const from = start.slice(0, 10);
  const until = end.slice(0, 10);
  const [draft, setDraft] = useState(value >= from && value <= until ? value : '');

  return <BottomSheet visible title={title} subtitle={subtitle} onClose={onClose}
    footer={<SheetActionFooter>
      <ActionButton label={actionLabel} disabled={!draft} onPress={() => { if (draft >= from && draft <= until) { onSelect(draft); onClose(); } }} />
    </SheetActionFooter>}>
    <DatePicker value={draft || from} selectedValue={draft} min={from} max={until} choose={(date) => { if (date >= from && date <= until) setDraft(date); }} />
  </BottomSheet>;
}
