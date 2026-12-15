import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';
import { ControlIcon } from './ControlIcon';
import { Panel } from './Panel';

interface SelectablePanelProps {
  label: string;
  description?: string;
  selected: boolean;
  onPress: () => void;
  multiple?: boolean;
}

export function SelectablePanel({ label, description, selected, onPress, multiple = false }: SelectablePanelProps) {
  const { colors } = useAppTheme();
  const [focused, setFocused] = useState(false);

  return (
    <Pressable
      accessibilityRole={multiple ? 'checkbox' : 'radio'}
      accessibilityState={{ checked: selected }}
      onBlur={() => setFocused(false)}
      onFocus={() => setFocused(true)}
      onPress={onPress}
      style={({ pressed }) => [styles.option, pressed && styles.pressed]}
    >
      <Panel variant={selected ? 'selected' : 'default'} style={[styles.panel, focused && { borderColor: colors.text, borderWidth: 2 }]}>
        <View style={styles.copy}>
          <Text style={[styles.label, { color: colors.text }]}>{label}</Text>
          {description ? <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text> : null}
        </View>
        {selected ? <ControlIcon name="check" color={colors.text} /> : null}
      </Panel>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  option: { marginBottom: spacing.xs },
  panel: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, minHeight: 48, paddingVertical: spacing.sm },
  copy: { flex: 1 },
  label: { ...typography.body, fontWeight: '700' },
  pressed: { opacity: 0.78 },
});
