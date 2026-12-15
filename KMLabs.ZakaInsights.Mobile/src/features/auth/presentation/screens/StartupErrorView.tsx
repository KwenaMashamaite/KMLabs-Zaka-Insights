import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { StartupLayout } from '../components/StartupLayout';
import { AuthScreenProps } from './AuthScreenProps';

interface StartupErrorViewProps extends AuthScreenProps {
  onRetry: () => void;
  reason: 'connection' | 'secure-storage' | 'intro-storage';
}

export function StartupErrorView({ colors, themeMode, onRetry, reason }: StartupErrorViewProps) {
  return (
    <StartupLayout colors={colors} themeMode={themeMode}>
      <View style={styles.content}>
        <View style={[styles.icon, { backgroundColor: colors.informationSurface }]}>
          <ControlIcon name="alert" color={colors.informationText} />
        </View>
        <Text accessibilityRole="header" style={[typography.screenTitle, { color: colors.text }]}>{reason === 'connection' ? 'Can’t connect' : reason === 'secure-storage' ? 'Can’t verify sign-in' : 'Can’t load walkthrough'}</Text>
        <Text style={[typography.body, { color: colors.muted }]}>
          {reason === 'connection' ? 'Check your connection and try again.' : reason === 'secure-storage' ? 'Your secure sign-in settings couldn’t be read. Try again.' : 'Your walkthrough preference couldn’t be read. Try again.'}
        </Text>
        <ActionButton label="Try again" icon="refresh" onPress={onRetry} style={styles.retry} />
      </View>
    </StartupLayout>
  );
}

const styles = StyleSheet.create({
  content: { paddingHorizontal: spacing.screen, paddingTop: spacing.xxl, gap: spacing.md },
  icon: { alignItems: 'center', justifyContent: 'center', borderRadius: radius.md, height: 42, width: 42 },
  retry: { marginTop: spacing.sm },
});
