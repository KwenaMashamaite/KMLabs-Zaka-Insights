import { StyleSheet, View } from 'react-native';
import { AppError } from '../../../../shared/errors/AppError';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { spacing } from '../../../../theme/layoutTokens';
import { StartupLayout } from '../components/StartupLayout';
import type { AuthScreenProps } from './AuthScreenProps';

interface StartupErrorViewProps extends AuthScreenProps {
  onRetry: () => void;
  reason: 'connection' | 'secure-storage' | 'intro-storage';
  error?: AppError;
  busy?: boolean;
}

export function StartupErrorView({ colors, themeMode, onRetry, reason, error, busy }: StartupErrorViewProps) {
  const title = reason === 'secure-storage' ? 'Can’t verify sign-in'
    : reason === 'intro-storage' ? 'Can’t load walkthrough' : 'Can’t connect';
  const fallback = reason === 'connection' ? new AppError('network')
    : new AppError('unexpected', { safeMessage: reason === 'secure-storage'
      ? 'Your secure sign-in settings couldn’t be read. Try again.'
      : 'Your walkthrough preference couldn’t be read. Try again.' });

  return <StartupLayout colors={colors} themeMode={themeMode}>
    <View style={styles.content}>
      <ErrorState error={error ?? fallback} title={title} onRetry={onRetry} busy={busy} />
    </View>
  </StartupLayout>;
}

const styles = StyleSheet.create({
  content: { paddingHorizontal: spacing.screen, paddingTop: spacing.xxl },
});
