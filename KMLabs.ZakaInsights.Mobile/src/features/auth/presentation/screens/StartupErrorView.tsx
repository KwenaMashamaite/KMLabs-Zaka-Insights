import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { StartupLayout } from '../components/StartupLayout';
import { AuthScreenProps } from './AuthScreenProps';

interface StartupErrorViewProps extends AuthScreenProps {
  onRetry: () => void;
}

export function StartupErrorView({ colors, themeMode, onRetry }: StartupErrorViewProps) {
  return (
    <StartupLayout colors={colors} themeMode={themeMode}>
      <View style={styles.content}>
        <View style={[styles.icon, { backgroundColor: colors.informationSurface }]}>
          <ControlIcon name="alert" color={colors.informationText} />
        </View>
        <Text accessibilityRole="header" style={[typography.heading, { color: colors.text }]}>Can’t connect</Text>
        <Text style={[typography.body, { color: colors.muted }]}>
          Check your connection and try again.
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
