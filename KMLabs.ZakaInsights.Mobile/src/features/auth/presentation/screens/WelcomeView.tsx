import { Text, View } from 'react-native';
import { AuthButton } from '../components/AuthButton';
import { AuthScreenLayout } from '../components/AuthScreenLayout';
import { AuthScreenProps } from './AuthScreenProps';

export function WelcomeView({ colors, styles, viewModel, themeMode, toggleTheme }: AuthScreenProps) {
  return (
    <AuthScreenLayout colors={colors} styles={styles} themeMode={themeMode} onToggleTheme={toggleTheme}>
      <Text style={[styles.eyebrow, styles.centeredText]}>Zaka Insights</Text>
      <Text style={[styles.title, styles.centeredText]}>Understand your money.</Text>
      <Text style={[styles.subtitle, styles.centeredText]}>
        See what is happening with your finances using the data you connect to Zaka Insights.
      </Text>
      <View accessibilityLabel="Financial overview preview" style={styles.welcomeVisual}>
        <View style={styles.visualBar}><View style={[styles.visualBarAccent, styles.visualBarShort]} /></View>
        <View style={styles.visualBar}><View style={styles.visualBarAccent} /></View>
        <View style={styles.visualBar}><View style={[styles.visualBarAccent, styles.visualBarTall]} /></View>
      </View>
      <View style={styles.form}>
        <AuthButton colors={colors} styles={styles} disabled={viewModel.isBusy} label="Create an account" onPress={viewModel.goToRegister} />
        <AuthButton colors={colors} styles={styles} disabled={viewModel.isBusy} label="I already have an account" onPress={viewModel.goToLogin} variant="secondary" />
      </View>
    </AuthScreenLayout>
  );
}
