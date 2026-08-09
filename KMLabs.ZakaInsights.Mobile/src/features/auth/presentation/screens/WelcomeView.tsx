import { Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { AuthButton } from '../components/AuthButton';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { LogoMark } from '../components/LogoMark';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useWelcomeViewModel } from '../../viewmodels/useWelcomeViewModel';

export function WelcomeView({ colors, styles, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useWelcomeViewModel(navigation);

  return (
    <AuthScreenLayout colors={colors} showHeader={false} styles={styles} themeMode={themeMode}>
      <View style={styles.welcomeContent}>
        <View style={styles.brandLockup}>
          <LogoMark colors={colors} styles={styles} />
          <Text style={styles.brandName}>ZakaInsights</Text>
        </View>
        <Text style={[styles.eyebrow, styles.welcomeKicker]}>Your money, clearly</Text>
        <Text style={styles.title}>See your money clearly.</Text>
        <Text style={styles.subtitle}>Spending, budgets and savings. One view.</Text>

        <View accessibilityLabel="Financial overview preview" style={styles.welcomeVisual}>
          <View style={styles.welcomeCard}>
            <Text style={styles.previewLabel}>Your overview</Text>
            <Text style={styles.previewValue}>No data yet</Text>
            <Text style={styles.previewCopy}>Connect an account to see your balance and trends.</Text>
            <View style={styles.previewChart}>
              <View style={[styles.previewBar, { height: '34%' }]} />
              <View style={[styles.previewBar, { height: '52%' }]} />
              <View style={[styles.previewBar, { height: '28%' }]} />
              <View style={[styles.previewBar, { height: '67%' }]} />
              <View style={[styles.previewBar, { height: '44%' }]} />
              <View style={[styles.previewBar, { height: '58%' }]} />
            </View>
            <View style={styles.previewFooter}>
              <View><Text style={styles.previewMetric}>Money in</Text><Text style={styles.previewMetricValue}>—</Text></View>
              <View><Text style={styles.previewMetric}>Money out</Text><Text style={styles.previewMetricValue}>—</Text></View>
              <View><Text style={styles.previewMetric}>Savings</Text><Text style={styles.previewMetricValue}>—</Text></View>
            </View>
          </View>
        </View>

        <View style={styles.form}>
          <AuthButton colors={colors} styles={styles} disabled={viewModel.isBusy} label="Create account" onPress={viewModel.goToRegister} />
          <AuthButton colors={colors} styles={styles} disabled={viewModel.isBusy} label="I already have an account" onPress={viewModel.goToLogin} variant="secondary" />
        </View>
      </View>
    </AuthScreenLayout>
  );
}
