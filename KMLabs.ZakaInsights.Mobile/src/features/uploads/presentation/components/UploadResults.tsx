import { SuccessFeedback } from '../../../../shared/feedback/SuccessFeedback';
import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { UploadOutcome } from '../../models/UploadOutcome';

interface UploadResultsProps {
  results: UploadOutcome[];
  announceSuccess?: boolean;
  retryableFileKeys?: readonly string[];
  onRetry?: (key: string) => void;
}

export function UploadResults({ results, announceSuccess = false, retryableFileKeys = [], onRetry }: UploadResultsProps) {
  const { colors } = useAppTheme();
  const imported = results.filter((result) => result.state === 'imported').length;
  const uncertain = results.filter((result) => result.state === 'uncertain').length;
  const notStarted = results.filter((result) => result.state === 'not-started').length;
  const attention = results.length - imported;
  const title = uncertain ? 'Import interrupted'
    : attention === 0 ? `${imported} ${imported === 1 ? 'file' : 'files'} imported`
    : imported > 0 ? `${imported} imported · ${attention} need attention` : 'No files imported';
  const detail = uncertain ? `${imported} confirmed. Check your records for unconfirmed files before trying again.`
    : notStarted ? `${notStarted} ${notStarted === 1 ? 'file was' : 'files were'} not sent.`
    : attention ? 'Review the selected files before trying again.' : 'The server confirmed every import.';

  return (
    <View style={styles.stack}>
      {attention === 0 ? (announceSuccess && imported > 0 ? <SuccessFeedback title={title} message={detail} /> : null)
        : <FeedbackNotice title={title} message={detail} tone={imported || uncertain ? 'warning' : 'error'} />}
      {results.map(({ key, state, fileName, message }) => {
        const tone = state === 'imported' ? 'success' : state === 'failed' ? 'error'
          : state === 'uncertain' ? 'warning' : 'info';
        const status = state === 'imported' ? 'Imported' : state === 'failed' ? 'Not imported'
          : state === 'uncertain' ? 'Not confirmed' : state === 'not-started' ? 'Not sent'
          : state === 'working' ? 'Waiting for confirmation' : 'Queued';
        const { foreground, surface } = colors.feedback[tone];

        return (
          <Panel key={key} style={styles.card}>
            <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
              style={[styles.icon, { backgroundColor: surface }]}>
              <ControlIcon name={tone === 'success' ? 'check' : tone === 'info' ? 'receipt' : 'alert'}
                color={foreground} size={18} />
            </View>
            <View style={styles.copy}>
              <Text style={[typography.compactLabel, { color: colors.text }]}>{fileName}</Text>
              <Text style={[typography.caption, { color: foreground }]}>{status}</Text>
              {state !== 'imported' && message ? <Text style={[typography.body, { color: colors.text }]}>{message}</Text> : null}
              {(state === 'failed' || state === 'not-started') && onRetry && retryableFileKeys.includes(key) ? (
                <ActionButton label="Retry" variant="secondary" icon="refresh" onPress={() => onRetry(key)} />
              ) : null}
            </View>
          </Panel>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  card: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, padding: spacing.md },
  icon: { width: 32, height: 32, flexShrink: 0, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
});
