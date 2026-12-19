import { ActivityIndicator, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useReducedMotion } from '../../../../shared/motion/useReducedMotion';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { UploadOutcome, UploadOutcomeState } from '../../models/UploadOutcome';

const stateLabels: Record<UploadOutcomeState, string> = {
  queued: 'Queued',
  working: 'Waiting for confirmation',
  imported: 'Imported',
  failed: 'Not imported',
  uncertain: 'Not confirmed',
  'not-started': 'Not sent',
};

export function UploadProgress({ outcomes }: { outcomes: UploadOutcome[] }) {
  const { colors } = useAppTheme();
  const reducedMotion = useReducedMotion();
  const finished = outcomes.filter(({ state }) => state !== 'queued' && state !== 'working').length;
  const total = outcomes.length;
  const percent = total ? finished / total * 100 : 0;

  return (
    <Panel style={styles.panel}>
      <View style={styles.summary}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Importing files</Text>
        <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
          {finished} of {total} finished
        </Text>
        <View accessibilityRole="progressbar" accessibilityLabel="Files finished"
          accessibilityValue={{ min: 0, max: Math.max(1, total), now: finished }}
          style={[styles.track, { backgroundColor: colors.offset }]}>
          <View style={[styles.fill, { width: `${percent}%`, backgroundColor: colors.informationText }]} />
        </View>
      </View>
      {outcomes.map(({ key, fileName, state }) => {
        const color = state === 'imported' ? colors.feedback.success.foreground : state === 'failed' ? colors.error
          : state === 'uncertain' ? colors.feedback.warning.foreground : colors.muted;
        return (
          <View key={key} style={[styles.row, { borderTopColor: colors.softBorder }]}>
            <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.icon}>
              {state === 'working' && !reducedMotion ? <ActivityIndicator color={colors.informationText} size="small" />
                : <ControlIcon name={state === 'imported' ? 'check' : state === 'failed' || state === 'uncertain' ? 'alert' : 'receipt'}
                  color={color} size={18} />}
            </View>
            <View style={styles.copy}>
              <Text style={[typography.compactLabel, { color: colors.text }]}>{fileName}</Text>
              <Text style={[typography.caption, { color }]}>{stateLabels[state]}</Text>
            </View>
          </View>
        );
      })}
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { padding: spacing.md, gap: spacing.sm },
  summary: { gap: spacing.xs, paddingBottom: spacing.xs },
  track: { height: 6, borderRadius: radius.sm, overflow: 'hidden', marginTop: spacing.xs },
  fill: { height: '100%', borderRadius: radius.sm },
  row: { flexDirection: 'row', gap: spacing.sm, alignItems: 'center', borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  icon: { width: 22, flexShrink: 0, alignItems: 'center' },
});
