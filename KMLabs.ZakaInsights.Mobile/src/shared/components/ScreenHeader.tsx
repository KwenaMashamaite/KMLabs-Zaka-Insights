import type { ReactElement } from 'react';
import { BackLink, ScreenHeading, ScreenHeader as SharedHeader, type ScreenHeaderProps } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';

type Props = Omit<ScreenHeaderProps, 'brand'> & { titleLeading?: ReactElement };

export function ScreenHeader({ onBack, action, subtitle, subtitleColor, titleLeading, ...heading }: Props) {
  const { colors } = useAppTheme();
  return (
    <View>
      {titleLeading ? (
        <View style={styles.heading}>
          {heading.eyebrow ? <Text style={[styles.eyebrow, { color: colors.muted }]}>{heading.eyebrow}</Text> : null}
          <View style={styles.headingRow}>
            {titleLeading}
            <View style={styles.headingCopy}>
              <ScreenHeading title={heading.title} description={heading.description} action={heading.titleAction} />
            </View>
          </View>
        </View>
      ) : <SharedHeader {...heading} />}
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
  heading: { paddingHorizontal: spacing.screen, paddingVertical: spacing.md },
  eyebrow: { ...typography.compactLabel, marginBottom: spacing.xs },
  headingRow: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
  headingCopy: { flex: 1, minWidth: 0 },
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
