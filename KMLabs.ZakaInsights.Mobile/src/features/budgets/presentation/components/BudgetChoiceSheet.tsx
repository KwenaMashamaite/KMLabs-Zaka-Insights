import { Modal, Pressable, ScrollView, Text, View } from 'react-native';
import { BudgetStyles } from '../budgetStyles';

interface BudgetChoiceSheetProps<T extends string | number> {
  labelFor: (value: T) => string;
  onClose: () => void;
  onSelect: (value: T) => void;
  options: T[];
  selected: T | null;
  title: string;
  styles: BudgetStyles;
  visible: boolean;
}

export function BudgetChoiceSheet<T extends string | number>({ labelFor, onClose, onSelect, options, selected, styles, title, visible }: BudgetChoiceSheetProps<T>) {
  return <Modal animationType="slide" onRequestClose={onClose} transparent visible={visible}><View style={styles.sheetBackdrop}><View style={styles.sheet}><View style={styles.sheetHandle} /><Text style={styles.sheetEyebrow}>BUDGET ITEM</Text><Text style={styles.sheetTitle}>{title}</Text><ScrollView style={styles.sheetScroll}>{options.map((value) => <Pressable key={String(value)} onPress={() => { onSelect(value); onClose(); }} style={[styles.option, selected === value && styles.optionActive]}><Text style={styles.optionText}>{labelFor(value)}</Text>{selected === value ? <Text style={styles.optionCheck}>✓</Text> : null}</Pressable>)}</ScrollView><View style={styles.sheetActions}><Pressable onPress={onClose} style={[styles.actionButton, styles.formButtonSecondary]}><Text style={styles.actionButtonText}>Cancel</Text></Pressable></View></View></View></Modal>;
}
