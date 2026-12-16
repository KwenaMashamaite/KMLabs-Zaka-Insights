import type { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';

/** Compact conversation chrome; intentionally not a descriptive page heading. */
export function ChatTopBar({ title, actions }: { title: string; actions: ReactNode }) {
  const { colors } = useAppTheme();
  return <View style={styles.row}>
    <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>{title}</Text>
    <View style={styles.actions}>{actions}</View>
  </View>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.screen, paddingVertical: spacing.sm },
  title: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1, flexBasis: 120, minWidth: 0 },
  actions: { flexShrink: 1, maxWidth: '100%', marginLeft: 'auto' },
});
