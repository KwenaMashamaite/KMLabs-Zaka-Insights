import { Pressable, StyleSheet, TextInputProps } from 'react-native';
import { useSessionInteraction } from '../interaction/SessionActivity';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { ControlIcon } from './ControlIcon';
import { TextField } from './TextField';

interface SearchFieldProps extends Omit<TextInputProps, 'style'> {
  label?: string;
  appearance?: 'framed' | 'embedded';
  error?: string;
  disabled?: boolean;
  onClear?: () => void;
  clearAccessibilityLabel?: string;
}

export function SearchField({ label, accessibilityLabel, onClear, clearAccessibilityLabel = 'Clear search', ...props }: SearchFieldProps) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return (
    <TextField
      {...props}
      accessibilityLabel={accessibilityLabel ?? label ?? 'Search'}
      autoCapitalize="none"
      autoCorrect={false}
      label={label}
      leadingIcon="search"
      trailing={onClear && props.value && !props.disabled ? <Pressable accessibilityRole="button" accessibilityLabel={clearAccessibilityLabel}
        onPress={() => { interact(); onClear(); }} style={styles.clear}>
        <ControlIcon name="close" color={colors.muted} size={18} />
      </Pressable> : undefined}
    />
  );
}

const styles = StyleSheet.create({ clear: { width: 44, minHeight: 44, alignItems: 'center', justifyContent: 'center' } });
