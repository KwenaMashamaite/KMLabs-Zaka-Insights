import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { homeEmptyPanels } from './homeEmptyPanels';

export function HomeBalancePanel() {
  const { colors } = useAppTheme();
  const content = homeEmptyPanels.balance;

  return (
    <Panel style={styles.balancePanel}>
      <View style={styles.balanceHeading}>
        <View style={[styles.balanceIcon, { backgroundColor: colors.informationSurface }]}>
          <ControlIcon name={content.icon} color={colors.informationText} size={16} />
        </View>
        <Text style={[typography.label, { color: colors.muted }]}>{content.label}</Text>
      </View>
      <Text accessibilityRole="header" style={[styles.balanceTitle, { color: colors.text }]}>{content.title}</Text>
      <Text style={[typography.caption, { color: colors.muted }]}>{content.description}</Text>
    </Panel>
  );
}

export function HomeActivityPanels() {
  const { colors } = useAppTheme();

  return (
    <>
      {[homeEmptyPanels.cashFlow, homeEmptyPanels.recentActivity].map((content) => (
        <View key={content.label} style={styles.section}>
          <Text accessibilityRole="header" style={[styles.sectionTitle, { color: colors.text }]}>{content.label}</Text>
          <Panel>
            <View style={styles.emptyRow}>
              <View style={[styles.emptyIcon, { backgroundColor: colors.surfaceRaised }]}>
                <ControlIcon name={content.icon} color={colors.muted} size={18} />
              </View>
              <View style={styles.emptyCopy}>
                <Text style={[styles.emptyTitle, { color: colors.text }]}>{content.title}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{content.description}</Text>
              </View>
            </View>
          </Panel>
        </View>
      ))}
    </>
  );
}

const styles = StyleSheet.create({
  balancePanel: { borderRadius: radius.xl, gap: spacing.sm, padding: spacing.screen },
  balanceHeading: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm },
  balanceIcon: { alignItems: 'center', borderRadius: radius.sm, height: 30, justifyContent: 'center', width: 30 },
  balanceTitle: { fontSize: 24, fontWeight: '900', letterSpacing: -0.5, lineHeight: 30 },
  section: { gap: spacing.md, marginTop: spacing.xl },
  sectionTitle: { fontSize: 17, fontWeight: '900' },
  emptyRow: { alignItems: 'flex-start', flexDirection: 'row', gap: spacing.md },
  emptyIcon: { alignItems: 'center', borderRadius: radius.md, height: 36, justifyContent: 'center', width: 36 },
  emptyCopy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  emptyTitle: { ...typography.body, fontWeight: '800' },
});
