import { StatusBar } from 'expo-status-bar';
import { Pressable, SafeAreaView, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { AppColors } from '../../../theme/appTheme';
import { HomeViewModel } from '../viewmodels/useHomeViewModel';

interface HomeViewProps {
  viewModel: HomeViewModel;
}

const quickActions = ['Import', 'Budget', 'Save', 'Report'];

export function HomeView({ viewModel }: HomeViewProps) {
  const { colors, themeMode, toggleTheme } = useAppTheme();
  const styles = createStyles(colors);

  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar style={themeMode === 'dark' ? 'light' : 'dark'} />
      <View style={styles.appShell}>
        <ScrollView contentContainerStyle={styles.scrollContent} showsVerticalScrollIndicator={false}>
          <View style={styles.homeHeader}>
            <View>
              <Text style={styles.greeting}>Good to see you</Text>
              <Text style={styles.userName}>{viewModel.displayName}</Text>
            </View>
            <Pressable accessibilityLabel="Switch theme" accessibilityRole="button" onPress={toggleTheme} style={styles.iconButton}>
              <Text style={styles.iconText}>{themeMode === 'dark' ? '☼' : '☾'}</Text>
            </Pressable>
          </View>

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
        </ScrollView>
        <View style={styles.bottomNavigation}>
          <Text style={styles.activeNavigationText}>Home</Text>
          <Text style={styles.navigationText}>Transactions</Text>
          <Text style={styles.navigationText}>Budgets</Text>
          <Text style={styles.navigationText}>Savings</Text>
          <Text style={styles.navigationText}>More</Text>
        </View>
      </View>
    </SafeAreaView>
  );
}

function createStyles(colors: AppColors) {
  return StyleSheet.create({
    safeArea: { backgroundColor: colors.background, flex: 1 },
    appShell: { backgroundColor: colors.background, flex: 1 },
    scrollContent: { paddingBottom: 92, paddingHorizontal: 20 },
    homeHeader: { alignItems: 'center', flexDirection: 'row', justifyContent: 'space-between', paddingTop: 18 },
    greeting: { color: colors.muted, fontSize: 12, marginBottom: 4 },
    userName: { color: colors.text, fontSize: 20, fontWeight: '900' },
    iconButton: { alignItems: 'center', borderColor: colors.softBorder, borderRadius: 14, borderWidth: 1, height: 46, justifyContent: 'center', width: 46 },
    iconText: { color: colors.text, fontSize: 18 },
    balanceCard: { backgroundColor: colors.action, borderRadius: 20, marginTop: 26, padding: 22 },
    balanceLabel: { color: colors.actionText, fontSize: 11, fontWeight: '900', letterSpacing: 0.8, opacity: 0.65, textTransform: 'uppercase' },
    emptyValue: { color: colors.actionText, fontSize: 26, fontWeight: '900', marginTop: 10 },
    emptyCopy: { color: colors.muted, fontSize: 13, lineHeight: 20, marginTop: 8 },
    balanceCardCopy: { color: colors.actionText },
    quickActions: { flexDirection: 'row', justifyContent: 'space-between', marginTop: 26 },
    quickAction: { alignItems: 'center', gap: 8, width: '23%' },
    quickActionIcon: { alignItems: 'center', backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: 14, borderWidth: 1, height: 48, justifyContent: 'center', width: 48 },
    quickActionGlyph: { color: colors.text, fontSize: 20 },
    quickActionLabel: { color: colors.muted, fontSize: 10, fontWeight: '800' },
    homeSection: { marginTop: 30 },
    sectionTitle: { color: colors.text, fontSize: 17, fontWeight: '900', marginBottom: 14 },
    emptyPanel: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: 16, borderWidth: 1, padding: 20 },
    emptyPanelTitle: { color: colors.text, fontSize: 15, fontWeight: '800' },
    bottomNavigation: { alignItems: 'center', backgroundColor: colors.surface, borderTopColor: colors.softBorder, borderTopWidth: 1, flexDirection: 'row', justifyContent: 'space-around', paddingBottom: 16, paddingTop: 16 },
    activeNavigationText: { color: colors.text, fontSize: 11, fontWeight: '900' },
    navigationText: { color: colors.quiet, fontSize: 11, fontWeight: '700' },
  });
}
