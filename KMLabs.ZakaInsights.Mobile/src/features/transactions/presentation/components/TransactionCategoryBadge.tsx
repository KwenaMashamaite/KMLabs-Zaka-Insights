import { Image, StyleSheet, Text, View } from 'react-native';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { findBudgetIcon } from '../../../budgets/viewmodels/budgetIconCatalog';

const artworkByCategory = new Map<string, AppArtworkName>([
  ['transfer', 'transfer'], ['transfers', 'transfer'],
  ['debit-order', 'receipt'], ['debit-orders', 'receipt'],
]);

const illustrationByCategory = new Map([
  ['fees', 'bank-fees'], ['bank-charges', 'bank-fees'], ['home-support', 'home'],
  ['cellphone', 'phone'], ['cell-phone', 'phone'], ['e-hailing', 'ride-hailing'], ['ehailing', 'ride-hailing'],
]);

export function TransactionCategoryBadge({ category }: { category: string }) {
  const { colors } = useAppTheme();
  const label = category.trim() || 'Uncategorised';
  const key = label.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  const artwork = artworkByCategory.get(key);
  const illustration = artwork ? undefined : findBudgetIcon(illustrationByCategory.get(key) ?? key);
  return (
    <View style={[styles.badge, { backgroundColor: colors.informationSurface }]}>
      {illustration ? (
        <Image accessible={false} accessibilityElementsHidden importantForAccessibility="no"
          source={illustration.source} resizeMode="contain" style={styles.illustration} />
      ) : <AppArtwork name={artwork ?? 'category'} size={19} />}
      <Text style={[styles.label, { color: colors.informationText }]}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  badge: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs,
    marginStart: 'auto', borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs, maxWidth: '100%' },
  illustration: { width: 19, height: 19, flexShrink: 0 },
  label: { ...typography.caption, flexShrink: 1 },
});
