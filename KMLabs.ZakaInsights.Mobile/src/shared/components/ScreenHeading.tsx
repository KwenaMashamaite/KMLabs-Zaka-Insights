import type { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

export interface ScreenHeadingProps {
  title: string;
  description: string;
  /** Scope metadata such as the selected bank, month or account. */
  subtitle?: string;
  action?: ReactNode;
}

/** Standard full-page heading. Callers own navigation and screen insets. */
export function ScreenHeading({ title, description, subtitle, action }: ScreenHeadingProps) {
  const { colors } = useAppTheme();
  return <View style={styles.row}>
    <View style={styles.copy}>
      <Text accessibilityRole="header" style={[typography.screenTitle, { color: colors.text }]}>{title}</Text>
      <Text style={[typography.bodyLarge, { color: colors.muted }]}>{description}</Text>
      {subtitle ? <Text style={[typography.compactLabel, { color: colors.informationText }]}>{subtitle}</Text> : null}
    </View>
    {action ? <View style={styles.action}>{action}</View> : null}
  </View>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'flex-start', gap: spacing.sm },
  copy: { flexBasis: 180, flexGrow: 1, flexShrink: 1, minWidth: 0, gap: spacing.xs },
  action: { alignSelf: 'flex-start', flexShrink: 1, marginLeft: 'auto', maxWidth: '100%' },
});
