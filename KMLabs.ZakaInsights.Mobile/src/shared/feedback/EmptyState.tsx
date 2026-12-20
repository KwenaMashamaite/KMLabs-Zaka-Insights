import { StyleSheet, Text } from 'react-native';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon, type ControlIconName } from '../components/ControlIcon';
import { Panel } from '../components/Panel';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

interface EmptyStateProps {
  title: string;
  message?: string;
  icon?: ControlIconName;
  compact?: boolean;
  actionLabel?: string;
  onAction?: () => void;
}

/** Use when a list, panel or picker has no content to display, not for action feedback. */
export function EmptyState({ title, message, icon = 'inbox', compact = false, actionLabel, onAction }: EmptyStateProps) {
  const { colors } = useAppTheme();
  return <Panel style={[styles.state, compact && styles.compact]}>
    <ControlIcon name={icon} size={compact ? 26 : 40} color={colors.muted} />
    <Text accessibilityRole="header" style={[compact ? typography.segment : typography.contentHeading, styles.center, { color: colors.text }]}>{title}</Text>
    {message ? <Text style={[compact ? typography.caption : typography.body, styles.center, { color: colors.muted }]}>{message}</Text> : null}
    {actionLabel && onAction ? <ActionButton label={actionLabel} onPress={onAction} variant="secondary" style={styles.action} /> : null}
  </Panel>;
}

const styles = StyleSheet.create({
  state: { alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.xl },
  compact: { gap: spacing.xs, paddingVertical: spacing.md },
  center: { textAlign: 'center' },
  action: { alignSelf: 'center', marginTop: spacing.xs, maxWidth: '100%' },
});
