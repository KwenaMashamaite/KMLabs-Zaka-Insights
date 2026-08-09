import { Pressable, ScrollView, StatusBar, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { AppColors } from '../../../theme/appTheme';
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
  const { colors, themeMode } = useAppTheme();
  const styles = createStyles(colors);

  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={styles.appShell}>
        <ScrollView contentContainerStyle={styles.scrollContent} showsVerticalScrollIndicator={false}>
          <View style={styles.homeHeader}>
            <View>
              <Text style={styles.greeting}>Good to see you</Text>
              <Text style={styles.userName}>{viewModel.displayName}</Text>
            </View>
            <View style={styles.headerActions}>
              <Pressable accessibilityLabel="Notifications" accessibilityRole="button" style={styles.iconButton}>
                <Text style={styles.iconText}>!</Text>
              </Pressable>
              <Pressable accessibilityLabel="Profile" accessibilityRole="button" style={styles.avatarButton}>
                <Text style={styles.avatarText}>{getInitials(viewModel.displayName)}</Text>
              </Pressable>
            </View>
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
      </View>
    </SafeAreaView>
  );
}

function createStyles(colors: AppColors) {
  return StyleSheet.create({
    safeArea: { backgroundColor: colors.background, flex: 1 },
    appShell: { backgroundColor: colors.background, flex: 1 },
    scrollContent: { paddingBottom: 28, paddingHorizontal: 20 },
    homeHeader: { alignItems: 'center', flexDirection: 'row', justifyContent: 'space-between', paddingTop: 12 },
    greeting: { color: colors.muted, fontSize: 12, marginBottom: 4 },
    userName: { color: colors.text, fontSize: 20, fontWeight: '900' },
    headerActions: { alignItems: 'center', flexDirection: 'row', gap: 10 },
    iconButton: { alignItems: 'center', borderColor: colors.softBorder, borderRadius: 13, borderWidth: 1, height: 42, justifyContent: 'center', width: 42 },
    iconText: { color: colors.text, fontSize: 18, fontWeight: '900' },
    avatarButton: { alignItems: 'center', backgroundColor: colors.action, borderRadius: 21, height: 42, justifyContent: 'center', width: 42 },
    avatarText: { color: colors.actionText, fontSize: 11, fontWeight: '900' },
    balanceCard: { backgroundColor: colors.action, borderRadius: 18, marginTop: 24, padding: 20 },
    balanceLabel: { color: colors.actionText, fontSize: 11, fontWeight: '900', letterSpacing: 0.8, opacity: 0.65, textTransform: 'uppercase' },
    emptyValue: { color: colors.actionText, fontSize: 26, fontWeight: '900', marginTop: 10 },
    emptyCopy: { color: colors.muted, fontSize: 13, lineHeight: 20, marginTop: 8 },
    quickActions: { flexDirection: 'row', justifyContent: 'space-between', marginTop: 24 },
    quickAction: { alignItems: 'center', gap: 8, width: '23%' },
    quickActionIcon: { alignItems: 'center', backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: 13, borderWidth: 1, height: 46, justifyContent: 'center', width: 46 },
    quickActionGlyph: { color: colors.text, fontSize: 20 },
    quickActionLabel: { color: colors.muted, fontSize: 10, fontWeight: '800' },
    homeSection: { marginTop: 28 },
    sectionTitle: { color: colors.text, fontSize: 17, fontWeight: '900', marginBottom: 13 },
    emptyPanel: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: 15, borderWidth: 1, padding: 18 },
    emptyPanelTitle: { color: colors.text, fontSize: 15, fontWeight: '800' },
  });
}
