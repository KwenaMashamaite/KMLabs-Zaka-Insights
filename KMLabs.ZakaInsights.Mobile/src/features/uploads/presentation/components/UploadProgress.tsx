import { ActivityIndicator, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useReducedMotion } from '../../../../shared/motion/useReducedMotion';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { UploadOutcome } from '../../models/UploadOutcome';

export function UploadProgress({ outcomes }: { outcomes: UploadOutcome[] }) {
  const { colors } = useAppTheme();
  const reducedMotion = useReducedMotion();
  const finished = outcomes.filter((row) => row.state === 'imported' || row.state === 'failed').length;

  return (
    <View style={styles.stack}>
      <FeedbackNotice title="Import in progress" message="Keep this screen open until the server responds." tone="info" busy />
      <Text accessibilityRole="header" accessibilityLiveRegion="polite" style={[typography.contentHeading, { color: colors.text }]}>
        Processing files · {finished} of {outcomes.length} answered
      </Text>
      {outcomes.map((outcome) => (
        <Panel key={outcome.key} style={styles.row}>
          {outcome.state === 'working' && !reducedMotion ? <ActivityIndicator color={colors.text} accessibilityLabel="Import in progress" />
            : <ControlIcon name={outcome.state === 'imported' ? 'check' : outcome.state === 'failed' ? 'alert' : 'receipt'} color={colors.muted} />}
          <View style={styles.copy}>
            <Text style={[typography.bodyLarge, { color: colors.text }]}>{outcome.fileName}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{outcome.message}</Text>
          </View>
        </Panel>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, row: { flexDirection: 'row', gap: spacing.md, alignItems: 'center' }, copy: { flex: 1 } });
