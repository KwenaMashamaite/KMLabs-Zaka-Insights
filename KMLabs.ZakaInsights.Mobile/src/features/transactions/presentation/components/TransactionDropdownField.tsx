import { ReactNode, useState } from 'react';
import { Modal, Pressable, ScrollView, Text, View } from 'react-native';
import { TransactionStyles } from '../transactionStyles';

export interface TransactionDropdownOption {
  label: string;
  value: string;
}

interface TransactionDropdownFieldProps {
  styles: TransactionStyles;
  label: string;
  value: string;
  options: TransactionDropdownOption[];
  selectedValues: string[];
  multiple?: boolean;
  onChange: (values: string[]) => void;
  emptyLabel?: string;
  trailing?: ReactNode;
}

export function TransactionDropdownField({ styles, label, value, options, selectedValues, multiple = false, onChange, emptyLabel = 'No options available', trailing }: TransactionDropdownFieldProps) {
  const [isVisible, setVisible] = useState(false);

  const select = (option: TransactionDropdownOption) => {
    if (multiple) {
      const next = selectedValues.includes(option.value) ? selectedValues.filter((valueItem) => valueItem !== option.value) : [...selectedValues, option.value];
      onChange(next);
      return;
    }

    onChange([option.value]);
    setVisible(false);
  };

  return <>
    <View style={styles.fieldGroup}><Text style={styles.fieldLabel}>{label}</Text><Pressable accessibilityRole="button" onPress={() => setVisible(true)} style={styles.fieldShell}><Text numberOfLines={1} style={styles.fieldValue}>{value}</Text>{trailing ?? <Text style={styles.fieldIcon}>⌄</Text>}</Pressable></View>
    <Modal animationType="slide" onRequestClose={() => setVisible(false)} transparent visible={isVisible}>
      <Pressable onPress={() => setVisible(false)} style={styles.modalBackdrop}>
        <Pressable onPress={(event) => event.stopPropagation()} style={styles.dropdownSheet}>
          <View style={styles.dropdownHeader}><Text style={styles.dropdownTitle}>{label}</Text>{multiple ? <Pressable onPress={() => setVisible(false)}><Text style={styles.headerActionText}>Done</Text></Pressable> : <Text style={styles.sectionCaption}>{selectedValues.length} selected</Text>}</View>
          <ScrollView keyboardShouldPersistTaps="handled" showsVerticalScrollIndicator={false}>{options.length ? options.map((option) => { const selected = selectedValues.includes(option.value); return <Pressable key={option.value} onPress={() => select(option)} style={styles.dropdownOption}><Text style={styles.dropdownOptionText}>{option.label}</Text>{selected ? <Text style={styles.dropdownOptionSelected}>✓</Text> : null}</Pressable>; }) : <Text style={styles.stateCopy}>{emptyLabel}</Text>}</ScrollView>
        </Pressable>
      </Pressable>
    </Modal>
  </>;
}
