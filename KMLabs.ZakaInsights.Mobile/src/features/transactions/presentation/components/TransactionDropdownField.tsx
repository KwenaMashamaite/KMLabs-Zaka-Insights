import { ReactNode, useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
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
            <Text style={styles.fieldValue}>{value}</Text>
            {trailing ?? <Text style={styles.fieldIcon}>⌄</Text>}
          </Pressable>
        </View>
      )}
      <BottomSheet visible={isVisible} title={label} onClose={close}
        subtitle={multiple ? selectedValues.length + ' selected' : undefined}
        footer={multiple ? <ActionButton label="Done" onPress={close} /> : undefined}>
        {searchable ? (
          <View style={{ marginBottom: spacing.sm }}>
            <SearchField accessibilityLabel={searchPlaceholder} onChangeText={setSearch} placeholder={searchPlaceholder} value={search} />
          </View>
        ) : null}
        {visibleOptions.length ? visibleOptions.map((option) => {
          const selected = selectedValues.includes(option.value);
          return sharedControls ? (
            <SelectablePanel key={option.value} label={option.label} multiple={multiple} onPress={() => select(option)} selected={selected} />
          ) : (
            <Pressable key={option.value} accessibilityRole={multiple ? 'checkbox' : 'radio'}
              accessibilityState={{ checked: selected }} onPress={() => select(option)} style={styles.dropdownOption}>
              <Text style={styles.dropdownOptionText}>{option.label}</Text>
              <SelectionMark selected={selected} multiple={multiple} />
            </Pressable>
          );
        }) : <Text style={styles.stateCopy}>{search.trim() ? 'No matching options' : emptyLabel}</Text>}
      </BottomSheet>
    </>
  );
}
