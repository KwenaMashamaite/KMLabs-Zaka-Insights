import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { StartupBrand } from '../components/StartupBrand';
import { StartupLayout } from '../components/StartupLayout';
import { StartupWelcomeBackdrop } from '../components/StartupWelcomeBackdrop';
import { AuthScreenProps } from './AuthScreenProps';
import { AuthStackNavigation } from '../../models/AuthNavigation';
import { useWelcomeViewModel } from '../../viewmodels/useWelcomeViewModel';

export function WelcomeView({ colors, themeMode }: AuthScreenProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const viewModel = useWelcomeViewModel(navigation);
  const { width, height } = useWindowDimensions();
  const heroHeight = Math.max(180, Math.min(height * 0.5, 390));

  return (
    <StartupLayout
      colors={colors}
      themeMode={themeMode}
      backdrop={<StartupWelcomeBackdrop colors={colors} themeMode={themeMode} height={heroHeight} width={width} />}
    >
      <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
        <StartupBrand colors={colors} compact />
        <View style={{ height: Math.max(0, heroHeight - 100) }} />
        <View style={styles.copy}>
          <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>Your money. Clearer.</Text>
          <Text style={[styles.subtitle, { color: colors.muted }]}>
            See your spending, plan your budget and make sense of your month.
          </Text>
        </View>
        <View style={styles.actions}>
          <ActionButton label="Create account" onPress={viewModel.goToRegister} />
          <ActionButton label="Sign in" onPress={viewModel.goToLogin} variant="secondary" />
        </View>
      </ScrollView>
    </StartupLayout>
  );
}

const styles = StyleSheet.create({
  content: { flexGrow: 1, paddingHorizontal: spacing.screen, paddingTop: spacing.sm, paddingBottom: spacing.xl },
  copy: { gap: spacing.md },
  title: { ...typography.screenTitle, maxWidth: 260 },
  subtitle: { ...typography.body },
  actions: { gap: spacing.sm, marginTop: 'auto', paddingTop: spacing.xxl },
});
