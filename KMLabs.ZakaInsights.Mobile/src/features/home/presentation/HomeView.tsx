import { StyleSheet, Text, View } from 'react-native';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { AppColors } from '../../../theme/appTheme';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { HomeQuickAction } from '../navigation/homeQuickActions';
import { HomeViewModel } from '../viewmodels/useHomeViewModel';
import { HomeQuickActions } from './HomeQuickActions';

interface HomeViewProps {
  viewModel: HomeViewModel;
  onQuickAction: (action: HomeQuickAction) => void;
}

export function HomeView({ viewModel, onQuickAction }: HomeViewProps) {
  const { colors } = useAppTheme();
  const styles = createStyles(colors);

  return (
    <Screen
      backdrop="home"
      edges={['top', 'right', 'left']}
      header={<ScreenHeader showBrand title={viewModel.displayName} eyebrow="Good to see you," />}
    >
      <View style={styles.balanceCard}>
        <Text style={styles.balanceLabel}>Total balance</Text>
        <Text style={styles.emptyValue}>No balance yet</Text>
        <Text style={styles.emptyCopy}>Connect an account to see your balance and monthly movement.</Text>
      </View>

      <HomeQuickActions onAction={onQuickAction} />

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
    balanceCard: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: radius.xl, borderWidth: 1, padding: spacing.screen },
    balanceLabel: { color: colors.muted, ...typography.label },
    emptyValue: { color: colors.text, fontSize: 26, fontWeight: '900', marginTop: spacing.sm },
    emptyCopy: { color: colors.muted, ...typography.caption, marginTop: spacing.sm },
    homeSection: { marginTop: spacing.xxl },
    sectionTitle: { color: colors.text, fontSize: 17, fontWeight: '900', marginBottom: spacing.md },
    emptyPanel: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: radius.lg, borderWidth: 1, padding: spacing.lg },
    emptyPanelTitle: { color: colors.text, fontSize: 15, fontWeight: '800' },
  });
}
