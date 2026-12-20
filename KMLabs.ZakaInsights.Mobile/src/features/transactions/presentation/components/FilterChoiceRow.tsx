import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

export function FilterChoiceRow({ label, description, leading, selected, multiple = false, disabled = false, onPress }: {
  label: string; description?: string; leading?: ReactNode; selected: boolean; multiple?: boolean; disabled?: boolean; onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Pressable accessibilityRole={multiple ? 'checkbox' : 'radio'} accessibilityState={{ checked: selected, disabled }} disabled={disabled}
    onPress={() => { interact(); onPress(); }} style={({ pressed }) => disabled ? styles.disabled : pressed && { opacity: 0.78 }}>
    <Panel variant={selected ? 'selected' : 'default'} style={styles.row}>
      {leading}
      <View style={styles.copy}>
        <Text style={[typography.body, { color: colors.text, fontWeight: '700' }]}>{label}</Text>
        {description ? <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text> : null}
      </View>
      <SelectionMark selected={selected} multiple={multiple} />
    </Panel>
  </Pressable>;
}

const styles = StyleSheet.create({
  disabled: { opacity: 0.55 },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 48, paddingVertical: spacing.sm },
  copy: { flex: 1, minWidth: 0 },
});
