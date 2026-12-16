import * as Application from 'expo-application';
import { Image, Platform, StyleSheet, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { installedAppDetails } from '../viewmodels/installedAppDetails';
import appConfig from '../../../../app.json';

const steps = [
  ['Import', 'Upload supported bank statements, payslips or petrol-card PDFs to bring in your financial records.'],
  ['Review', 'Use Transactions and Accounts to see your imported activity and reported balances.'],
  ['Plan', 'Set budget allocations and track savings using the accounts and transactions you import.'],
  ['Understand', 'Review budget reports and use Financial chat to ask questions about your available financial data.'],
];

export function AboutView({ onBack, onHowItWorks, onFeatureGuides }: { onBack: () => void; onHowItWorks: () => void; onFeatureGuides: () => void }) {
  const { colors } = useAppTheme();
  const details = installedAppDetails(Application, { name: appConfig.expo.name,
    id: Platform.OS === 'android' ? appConfig.expo.android.package : undefined });
  return (
    <Screen backdrop="home" header={<ScreenHeader title="About ZakaInsights" subtitle="Your personal finance workspace" onBack={onBack} />}>
      <View style={styles.stack}>
        <Panel style={styles.stack}>
          <View style={styles.brand}>
            <Image source={require('../../../../assets/icon.png')} style={styles.icon} accessibilityIgnoresInvertColors />
            <View style={styles.fill}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>ZakaInsights</Text>
              <Text style={[typography.body, { color: colors.muted }]}>See your money clearly and plan what comes next.</Text>
            </View>
          </View>
          <View style={styles.fact}>
            <Text style={[typography.body, { color: colors.muted }]}>Installed version</Text>
            <Text style={[typography.body, { color: colors.text }]}>{details.version ?? 'Unavailable'}</Text>
          </View>
          <View style={styles.fact}>
            <Text style={[typography.body, { color: colors.muted }]}>Installed build</Text>
            <Text style={[typography.body, { color: colors.text }]}>{details.build ?? 'Unavailable'}</Text>
          </View>
        </Panel>
        <SheetAction icon="info" label="Feature guides" hint="Explore your ZakaInsights workspace" onPress={onFeatureGuides} />
        <SheetAction icon="info" label="How it works" hint="From importing records to making a plan" onPress={onHowItWorks} />
      </View>
    </Screen>
  );
}

export function HowItWorksView({ onBack }: { onBack: () => void }) {
  const { colors } = useAppTheme();
  return (
    <Screen header={<ScreenHeader eyebrow="About ZakaInsights" title="How it works" onBack={onBack} />}>
      <View style={styles.stack}>
        {steps.map(([title, detail], index) => <Panel key={title} style={styles.stack}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{index + 1}. {title}</Text>
          <Text style={[typography.body, { color: colors.muted }]}>{detail}</Text>
        </Panel>)}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, brand: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.md },
  icon: { width: 55, height: 55, borderRadius: radius.md }, fill: { flexGrow: 1, flexShrink: 1, flexBasis: 160, gap: spacing.xs },
  fact: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
});
