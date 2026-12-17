import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BrandLockup } from '../../../shared/components/BrandLockup';
import { ScreenHeading } from '../../../shared/components/ScreenHeading';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { homeProfileIdentity } from '../viewmodels/homeProfileIdentity';

interface HomeDashboardHeaderProps {
  name: string;
  surname: string;
  onProfile: () => void;
}

export function HomeDashboardHeader({ name, surname, onProfile }: HomeDashboardHeaderProps) {
  const { colors } = useAppTheme();
  const { initials, label } = homeProfileIdentity(name, surname);
  return (
    <View style={styles.header}>
      <View style={styles.brandRow}>
        <BrandLockup isHeading={false} />
        <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onProfile}
          style={({ pressed }) => [styles.profile, { borderColor: colors.border, backgroundColor: colors.surfaceRaised },
            pressed && styles.pressed]}>
          <Text style={[typography.compactLabel, { color: colors.text }]}>{initials || 'Profile'}</Text>
        </Pressable>
      </View>
      <ScreenHeading title="Home" description="Review your statement balances, cash flow and recent transactions." />
    </View>
  );
}

const styles = StyleSheet.create({
  header: { gap: spacing.sm, paddingHorizontal: spacing.screen, paddingVertical: spacing.md },
  brandRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  profile: { alignItems: 'center', justifyContent: 'center', borderRadius: radius.xl, borderWidth: 1,
    minWidth: 44, minHeight: 44, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs },
  pressed: { opacity: 0.75 },
});
