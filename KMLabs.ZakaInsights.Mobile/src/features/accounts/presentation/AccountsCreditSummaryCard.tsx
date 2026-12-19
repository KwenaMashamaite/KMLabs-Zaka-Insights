import { StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { latestCombinedCreditSnapshot } from '../viewmodels/creditUtilization';

interface AccountsCreditSummaryCardProps {
  snapshot: ReturnType<typeof latestCombinedCreditSnapshot>;
  loading: boolean;
  onOpen: () => void;
}

const zar = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percent = new Intl.NumberFormat('en-ZA', { style: 'percent', maximumFractionDigits: 1 });
const dateFormat = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });

export function AccountsCreditSummaryCard({ snapshot, loading, onOpen }: AccountsCreditSummaryCardProps) {
  const { colors } = useAppTheme();

  return (
    <Panel onPress={onOpen} style={[styles.card, { borderColor: colors.feedback.info.border }]}>
      <View style={styles.headline}>
        <AppArtwork name="chart" size={24} />
        <Text style={[typography.contentHeading, styles.title, { color: colors.text }]}>Combined credit utilisation</Text>
        {snapshot ? <Text style={[typography.contentHeading, styles.number, { color: colors.informationText }]}>
          {percent.format(snapshot.percent / 100)}
        </Text> : null}
        <ControlIcon name="chevron-right" size={16} color={colors.muted} />
      </View>
      {snapshot ? <>
        <View style={styles.metadata}>
          <Text style={[typography.caption, styles.title, { color: colors.muted }]}>
            {zar.format(snapshot.used)} used of {zar.format(snapshot.limit)}
          </Text>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {dateFormat.format(new Date(snapshot.date + 'T00:00:00Z'))}
          </Text>
        </View>
        <View importantForAccessibility="no-hide-descendants" accessibilityElementsHidden
          style={[styles.track, { backgroundColor: colors.offset }]}>
          <View style={[styles.fill, { backgroundColor: colors.informationText, width: `${snapshot.progress}%` }]} />
        </View>
      </> : <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
        {loading ? 'Loading credit utilisation' : 'No current utilisation available'}
      </Text>}
    </Panel>
  );
}

const styles = StyleSheet.create({
  card: { gap: spacing.sm, padding: spacing.md },
  headline: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  title: { flexGrow: 1, flexShrink: 1, minWidth: 0 },
  number: { flexShrink: 0, fontVariant: ['tabular-nums'] },
  metadata: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.xs },
  track: { height: 6, borderRadius: radius.sm, overflow: 'hidden' },
  fill: { height: '100%', borderRadius: radius.sm },
});
