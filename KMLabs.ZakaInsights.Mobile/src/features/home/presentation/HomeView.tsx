import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { AppColors } from '../../../theme/appTheme';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { HomeViewModel } from '../viewmodels/useHomeViewModel';

interface HomeViewProps {
  viewModel: HomeViewModel;
}

const quickActions = ['Import', 'Budget', 'Save', 'Report'];

function getInitials(displayName: string): string {
  const initials = displayName
    .split(' ')
    .map((part) => part.trim()[0])
    .filter(Boolean)
    .slice(0, 2)
    .join('');

  return initials || 'ZI';
}

export function HomeView({ viewModel }: HomeViewProps) {
  const { colors } = useAppTheme();
  const styles = createStyles(colors);

  const actions = (
    <View style={styles.headerActions}>
      <Pressable accessibilityLabel="Notifications" accessibilityRole="button" style={styles.iconButton}>
        <Text style={styles.iconText}>!</Text>
      </Pressable>
      <Pressable accessibilityLabel="Profile" accessibilityRole="button" style={styles.avatarButton}>
        <Text style={styles.avatarText}>{getInitials(viewModel.displayName)}</Text>
      </Pressable>
    </View>
  );

  return (
    <Screen
      backdrop="standard"
      edges={['top', 'right', 'left']}
      header={<ScreenHeader action={actions} showBrand title={viewModel.displayName} eyebrow="Good to see you" />}
    >
      <View style={styles.balanceCard}>
        <Text style={styles.balanceLabel}>Total balance</Text>
        <Text style={styles.emptyValue}>No balance yet</Text>
        <Text style={styles.emptyCopy}>Connect an account to see your balance and monthly movement.</Text>
      </View>

      <View accessibilityLabel="Quick actions" style={styles.quickActions}>
        {quickActions.map((label) => (
          <Pressable accessibilityLabel={label} accessibilityRole="button" key={label} style={styles.quickAction}>
            <View style={styles.quickActionIcon}><Text style={styles.quickActionGlyph}>+</Text></View>
            <Text style={styles.quickActionLabel}>{label}</Text>
          </Pressable>
        ))}
      </View>

      <View style={styles.homeSection}>
        <Text style={styles.sectionTitle}>Cash flow</Text>
        <View style={styles.emptyPanel}>
          <Text style={styles.emptyPanelTitle}>{viewModel.hasFinancialData ? 'Your cash flow' : 'No cash flow data yet'}</Text>
          <Text style={styles.emptyCopy}>Import a statement or connect a bank account to start seeing insights.</Text>
        </View>
      </View>

      <View style={styles.homeSection}>
        <Text style={styles.sectionTitle}>Recent activity</Text>
        <View style={styles.emptyPanel}>
          <Text style={styles.emptyPanelTitle}>Nothing to show yet</Text>
          <Text style={styles.emptyCopy}>Your imported transactions will appear here.</Text>
        </View>
      </View>
    </Screen>
  );
}

function createStyles(colors: AppColors) {
  return StyleSheet.create({
    headerActions: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm },
    iconButton: { alignItems: 'center', borderColor: colors.softBorder, backgroundColor: colors.surface, borderRadius: radius.md, borderWidth: 1, height: 44, justifyContent: 'center', width: 44 },
    iconText: { color: colors.text, fontSize: 18, fontWeight: '900' },
    avatarButton: { alignItems: 'center', backgroundColor: colors.action, borderRadius: radius.round, height: 44, justifyContent: 'center', width: 44 },
    avatarText: { color: colors.actionText, ...typography.label },
    balanceCard: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: radius.xl, borderWidth: 1, padding: spacing.screen },
    balanceLabel: { color: colors.muted, ...typography.label },
    emptyValue: { color: colors.text, fontSize: 26, fontWeight: '900', marginTop: spacing.sm },
    emptyCopy: { color: colors.muted, ...typography.caption, marginTop: spacing.sm },
    quickActions: { flexDirection: 'row', justifyContent: 'space-between', marginTop: spacing.xl },
    quickAction: { alignItems: 'center', gap: spacing.sm, width: '23%' },
    quickActionIcon: { alignItems: 'center', backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: radius.md, borderWidth: 1, height: 46, justifyContent: 'center', width: 46 },
    quickActionGlyph: { color: colors.text, fontSize: 20 },
    quickActionLabel: { color: colors.muted, ...typography.label },
    homeSection: { marginTop: spacing.xxl },
    sectionTitle: { color: colors.text, fontSize: 17, fontWeight: '900', marginBottom: spacing.md },
    emptyPanel: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: radius.lg, borderWidth: 1, padding: spacing.lg },
    emptyPanelTitle: { color: colors.text, fontSize: 15, fontWeight: '800' },
  });
}
