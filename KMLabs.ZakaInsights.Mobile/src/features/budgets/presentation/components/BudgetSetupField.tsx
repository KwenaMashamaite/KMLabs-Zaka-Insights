import { LabeledFieldFrame } from 'kmlabs.components.reactnative';
import { useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetSetupFieldProps {
  label: string;
  value: string;
  leading?: ReactNode;
  description?: string;
  disabled?: boolean;
  onPress: () => void;
}

export function BudgetSetupField({ label, value, leading, description, disabled = false, onPress }: BudgetSetupFieldProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [focused, setFocused] = useState(false);
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={[label, value, description].filter(Boolean).join(', ')}
      accessibilityState={{ disabled }} disabled={disabled} onBlur={() => setFocused(false)} onFocus={() => setFocused(true)} onPress={() => { recordInteraction(); onPress(); }}>
      <LabeledFieldFrame label={label} focused={focused} disabled={disabled}>
        <View style={styles.row}>
          {leading}
          <View style={styles.copy}>
            <Text style={[typography.input, { color: colors.text }]}>{value}</Text>
            {description ? <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text> : null}
          </View>
          <ControlIcon name="chevron-down" color={colors.muted} size={16} />
        </View>
      </LabeledFieldFrame>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { alignItems: 'center', flex: 1, flexDirection: 'row', gap: spacing.xs, minHeight: 44 },
  copy: { flex: 1, minWidth: 0 },
});
