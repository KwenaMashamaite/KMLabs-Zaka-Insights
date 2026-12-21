import type { ReactNode } from 'react';
import { Icon } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';
import { useSessionInteraction } from '../interaction/SessionActivity';

export function ChartValuesDisclosure({ title, expanded, onToggle, leading, children }: {
  title: string;
  expanded: boolean;
  onToggle: () => void;
  leading?: ReactNode;
  children: ReactNode;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return (
    <View style={[styles.section, { borderColor: colors.softBorder }]}>
      <Pressable accessibilityRole="button" accessibilityLabel={title} accessibilityState={{ expanded }}
        onPress={() => { interact(); onToggle(); }} style={({ pressed }) => [styles.heading, pressed && styles.pressed]}>
        {leading ?? <Icon name="list" size={20} color={colors.informationText} />}
        <Text style={[typography.contentHeading, styles.title, { color: colors.text }]}>{title}</Text>
        <Icon name={expanded ? 'chevronUp' : 'chevronDown'} size={18} color={colors.informationText} />
      </Pressable>
      {expanded ? children : null}
    </View>
  );
}

const styles = StyleSheet.create({
  section: { borderTopWidth: StyleSheet.hairlineWidth, gap: spacing.sm },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 48 },
  title: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.8 },
});
