import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetSetupChoiceProps {
  label: string;
  description?: string;
  leading?: ReactNode;
  selected: boolean;
  multiple?: boolean;
  onPress: () => void;
}

export function BudgetSetupChoice({ label, description, leading, selected, multiple = false, onPress }: BudgetSetupChoiceProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return <Pressable accessibilityRole={multiple ? 'checkbox' : 'radio'} accessibilityState={{ checked: selected }}
    onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => pressed && styles.pressed}>
    <Panel variant={selected ? 'selected' : 'default'} style={styles.row}>
      {leading}
      <View style={styles.copy}>
        <Text style={[typography.body, { color: colors.text }]}>{label}</Text>
        {description ? <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text> : null}
      </View>
      <SelectionMark selected={selected} multiple={multiple} />
    </Panel>
  </Pressable>;
}

const styles = StyleSheet.create({
  row: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, minHeight: 48, paddingVertical: spacing.sm },
  copy: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.78 },
});
