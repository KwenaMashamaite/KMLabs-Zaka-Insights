import { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../theme/layoutTokens';

interface ScreenHeaderProps {
  title: string;
  eyebrow?: string;
  subtitle?: string;
  showBrand?: boolean;
  onBack?: () => void;
  action?: ReactNode;
  titleAction?: ReactNode;
}

export function ScreenHeader({ title, eyebrow, subtitle, showBrand = false, onBack, action, titleAction }: ScreenHeaderProps) {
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
      <View style={styles.titleRow}>
        <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>{title}</Text>
        {titleAction ? <View style={styles.titleAction}>{titleAction}</View> : null}
      </View>
      {subtitle ? <Text style={[styles.subtitle, { color: colors.muted }]}>{subtitle}</Text> : null}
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
    marginBottom: spacing.lg,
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
  titleRow: { alignItems: 'center', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  title: { ...typography.screenTitle, flexGrow: 1, flexShrink: 1, flexBasis: 140 },
  titleAction: { flexShrink: 1, marginLeft: 'auto', maxWidth: '100%' },
  subtitle: { ...typography.bodyLarge, marginTop: spacing.xs },
});
