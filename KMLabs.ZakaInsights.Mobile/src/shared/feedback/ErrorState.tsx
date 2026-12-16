import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../components/ActionButton';
import { ControlIcon } from '../components/ControlIcon';
import { Panel } from '../components/Panel';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { errorPresentation } from './errorPresentation';

/** A failed initial load is never presented as an empty result. */
export function ErrorState({ error, title, busy = false, onRetry, detail }: {
  error: unknown;
  title?: string;
  busy?: boolean;
  onRetry?: () => void;
  detail?: string;
}) {
  const { colors } = useAppTheme();
  const feedback = colors.feedback.error;
  const presentation = errorPresentation(error, title, false, detail);
  if (presentation.error.kind === 'cancelled') return null;
  return <Panel style={styles.panel}>
    <View style={[styles.icon, { backgroundColor: feedback.surface, borderColor: feedback.border }]}>
      <ControlIcon name={presentation.icon} size={28} color={feedback.foreground} />
    </View>
    <View accessibilityLiveRegion="polite" style={styles.copy}>
      <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>{presentation.heading}</Text>
      <Text style={[styles.message, { color: colors.muted }]}>{presentation.message}</Text>
    </View>
    {onRetry && presentation.error.isRetryable ? <ActionButton label={busy ? 'Trying again…' : 'Try again'}
      icon="refresh" busy={busy} onPress={onRetry} /> : null}
  </Panel>;
}

const styles = StyleSheet.create({
  panel: { alignItems: 'center', paddingVertical: spacing.xxl, gap: spacing.md },
  copy: { gap: spacing.xs },
  icon: { alignItems: 'center', borderRadius: radius.lg, justifyContent: 'center', height: 60, width: 60, borderWidth: 1 },
  title: { ...typography.contentHeading, textAlign: 'center' },
  message: { ...typography.body, textAlign: 'center' },
});
