import { StyleSheet, View } from 'react-native';
import { spacing } from '../../theme/layoutTokens';
import { BottomSheet } from './BottomSheet';
import { SelectablePanel } from './SelectablePanel';

interface FilterChoiceSheetProps<T> {
  title: string;
  value: T;
  options: ReadonlyArray<{ value: T; label: string }>;
  onChange: (value: T) => void;
  onClose: () => void;
}

export function FilterChoiceSheet<T extends string | null>({
  title, value, options, onChange, onClose,
}: FilterChoiceSheetProps<T>) {
  return (
    <BottomSheet visible title={title} onClose={onClose}>
      <View accessibilityRole="radiogroup" accessibilityLabel={title} style={styles.options}>
        {options.map((option) => (
          <SelectablePanel key={JSON.stringify(option.value)} label={option.label} selected={option.value === value}
            onPress={() => { onChange(option.value); onClose(); }} />
        ))}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ options: { gap: spacing.sm } });
