import { BackLink, ScreenHeader as SharedHeader, type ScreenHeaderProps } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

export function ScreenHeader({ onBack, action, subtitle, subtitleColor, ...heading }: Omit<ScreenHeaderProps, 'brand'>) {
  const { colors } = useAppTheme();
  return (
    <View>
      <SharedHeader {...heading} />
      {onBack || action ? (
        <View style={styles.navigation}>
          {onBack ? <BackLink label="Back" onPress={onBack} /> : null}
          {action ? <View style={styles.action}>{action}</View> : null}
        </View>
      ) : null}
      {subtitle ? <Text style={[styles.subtitle, { color: subtitleColor ?? colors.informationText }]}>{subtitle}</Text> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  navigation: {
    alignItems: 'center',
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: spacing.sm,
    paddingBottom: spacing.md,
    paddingHorizontal: spacing.screen,
  },
  subtitle: { ...typography.compactLabel, paddingHorizontal: spacing.screen, paddingBottom: spacing.md },
  action: { flexShrink: 1, marginLeft: 'auto', maxWidth: '100%' },
});
