import { ReactNode, useState } from 'react';
import { Modal, Pressable, ScrollView, Text, View } from 'react-native';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectField } from '../../../../shared/components/SelectField';
import { spacing } from '../../../../theme/layoutTokens';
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
  sharedControls?: boolean;
  searchable?: boolean;
  searchPlaceholder?: string;
}

export function TransactionDropdownField({
  styles, label, value, options, selectedValues, multiple = false, onChange,
  emptyLabel = 'No options available', trailing, sharedControls = false,
  searchable = false, searchPlaceholder = 'Search options',
}: TransactionDropdownFieldProps) {
  const [isVisible, setVisible] = useState(false);
  const [search, setSearch] = useState('');
  const visibleOptions = searchable
    ? options.filter((option) => option.label.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
    : options;

  const close = () => {
    setVisible(false);
    setSearch('');
  };

  const select = (option: TransactionDropdownOption) => {
    if (multiple) {
      const next = selectedValues.includes(option.value)
        ? selectedValues.filter((item) => item !== option.value)
        : [...selectedValues, option.value];
      onChange(next);
      return;
    }

    onChange([option.value]);
    close();
  };

  return (
    <>
      {sharedControls ? (
        <SelectField expanded={isVisible} label={label} onPress={() => setVisible(true)} value={value} />
      ) : (
        <View style={styles.fieldGroup}>
          <Text style={styles.fieldLabel}>{label}</Text>
          <Pressable accessibilityRole="button" onPress={() => setVisible(true)} style={styles.fieldShell}>
            <Text numberOfLines={1} style={styles.fieldValue}>{value}</Text>
            {trailing ?? <Text style={styles.fieldIcon}>⌄</Text>}
          </Pressable>
        </View>
      )}
      <Modal animationType="slide" onRequestClose={close} transparent visible={isVisible}>
        <Pressable onPress={close} style={styles.modalBackdrop}>
          <Pressable onPress={(event) => event.stopPropagation()} style={styles.dropdownSheet}>
            <View style={styles.dropdownHeader}>
              <Text style={styles.dropdownTitle}>{label}</Text>
              {multiple ? (
                <Pressable accessibilityRole="button" onPress={close}><Text style={styles.headerActionText}>Done</Text></Pressable>
              ) : <Text style={styles.sectionCaption}>{selectedValues.length} selected</Text>}
            </View>
            {searchable ? (
              <View style={{ marginBottom: spacing.sm }}>
                <SearchField accessibilityLabel={searchPlaceholder} onChangeText={setSearch} placeholder={searchPlaceholder} value={search} />
              </View>
            ) : null}
            <ScrollView keyboardShouldPersistTaps="handled" showsVerticalScrollIndicator={false}>
              {visibleOptions.length ? visibleOptions.map((option) => {
                const selected = selectedValues.includes(option.value);
                return sharedControls ? (
                  <SelectablePanel
                    key={option.value}
                    label={option.label}
                    multiple={multiple}
                    onPress={() => select(option)}
                    selected={selected}
                  />
                ) : (
                  <Pressable key={option.value} onPress={() => select(option)} style={styles.dropdownOption}>
                    <Text style={styles.dropdownOptionText}>{option.label}</Text>
                    {selected ? <Text style={styles.dropdownOptionSelected}>✓</Text> : null}
                  </Pressable>
                );
              }) : <Text style={styles.stateCopy}>{search.trim() ? 'No matching options' : emptyLabel}</Text>}
            </ScrollView>
          </Pressable>
        </Pressable>
      </Modal>
    </>
  );
}
