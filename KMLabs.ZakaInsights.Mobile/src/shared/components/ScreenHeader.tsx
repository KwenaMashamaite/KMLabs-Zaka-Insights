import { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';
import { ScreenHeading, type ScreenHeadingProps } from './ScreenHeading';

interface ScreenHeaderProps extends Omit<ScreenHeadingProps, 'action'> {
  eyebrow?: string;
  showBrand?: boolean;
  onBack?: () => void;
  action?: ReactNode;
  titleAction?: ReactNode;
}

export function ScreenHeader({ title, description, eyebrow, subtitle, showBrand = false, onBack, action, titleAction }: ScreenHeaderProps) {
  const { colors } = useAppTheme();

  return (
    <View style={styles.header}>
      {showBrand || onBack || action ? (
        <View style={styles.navigation}>
          <View style={styles.leading}>
            {onBack ? (
              <Pressable
                accessibilityLabel="Go back"
                accessibilityRole="button"
                onPress={onBack}
                style={[styles.backButton, { borderColor: colors.softBorder, backgroundColor: colors.surface }]}
              >
                <Text accessible={false} style={[styles.backGlyph, { color: colors.text }]}>‹</Text>
              </Pressable>
            ) : null}
            {showBrand ? <Text style={[styles.brand, { color: colors.text }]}>ZakaInsights</Text> : null}
          </View>
          {action}
        </View>
      ) : null}
      {eyebrow ? <Text style={[styles.eyebrow, { color: colors.muted }]}>{eyebrow}</Text> : null}
      <ScreenHeading title={title} description={description} subtitle={subtitle} action={titleAction} />
    </View>
  );
}

const styles = StyleSheet.create({
  header: {
    paddingHorizontal: spacing.screen,
    paddingTop: spacing.md,
    paddingBottom: spacing.md,
  },
  navigation: {
    alignItems: 'center',
    flexDirection: 'row',
    justifyContent: 'space-between',
    marginBottom: spacing.sm,
    gap: spacing.sm,
  },
  leading: { alignItems: 'center', flex: 1, flexDirection: 'row', gap: spacing.sm },
  backButton: {
    alignItems: 'center',
    borderRadius: radius.md,
    borderWidth: 1,
    height: 44,
    justifyContent: 'center',
    width: 44,
  },
  backGlyph: { fontSize: 28, lineHeight: 32 },
  brand: { ...typography.body },
  eyebrow: { ...typography.compactLabel, marginBottom: spacing.xs },
});
