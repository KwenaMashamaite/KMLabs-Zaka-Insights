import { LabeledFieldFrame } from 'kmlabs.components.reactnative';
import { useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetSetupFieldProps {
  label: string;
  value: string;
  leading?: ReactNode;
  onPress: () => void;
}

export function BudgetSetupField({ label, value, leading, onPress }: BudgetSetupFieldProps) {
  const { colors } = useAppTheme();
  const [focused, setFocused] = useState(false);
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={`${label}, ${value}`}
      onBlur={() => setFocused(false)} onFocus={() => setFocused(true)} onPress={onPress}>
      <LabeledFieldFrame label={label} focused={focused}>
        <View style={styles.row}>
          {leading}
          <Text style={[styles.value, { color: colors.text }]}>{value}</Text>
          <ControlIcon name="chevron-down" color={colors.muted} size={16} />
        </View>
      </LabeledFieldFrame>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { alignItems: 'center', flex: 1, flexDirection: 'row', gap: spacing.xs, minHeight: 44 },
  value: { ...typography.input, flex: 1 },
});
