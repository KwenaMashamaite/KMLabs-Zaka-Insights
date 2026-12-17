import { BackLink, ScreenHeader as SharedHeader, type ScreenHeaderProps } from 'kmlabs.components.reactnative';
import { StyleSheet, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing } from '../../theme/layoutTokens';

export function ScreenHeader({ onBack, action, ...heading }: Omit<ScreenHeaderProps, 'brand'>) {
  const { colors } = useAppTheme();
  return (
    <View>
      <SharedHeader {...heading} subtitleColor={colors.informationText} />
      {onBack || action ? (
        <View style={styles.navigation}>
          {onBack ? <BackLink label="Back" onPress={onBack} /> : null}
          {action ? <View style={styles.action}>{action}</View> : null}
        </View>
      ) : null}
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
  action: { flexShrink: 1, marginLeft: 'auto', maxWidth: '100%' },
});
