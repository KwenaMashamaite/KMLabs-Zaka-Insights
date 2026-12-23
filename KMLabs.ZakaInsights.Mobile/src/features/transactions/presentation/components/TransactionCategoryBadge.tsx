import { Image, StyleSheet, Text, View } from 'react-native';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { findBudgetIcon } from '../../../budgets/viewmodels/budgetIconCatalog';
import { customCategoryAtlasColumns, findCustomCategoryIcon } from '../../viewmodels/customCategoryIconCatalog';

const artworkByCategory = new Map<string, AppArtworkName>([
  ['transfer', 'transfer'], ['transfers', 'transfer'], ['samsung-wallet', 'wallet'],
  ['debit-order', 'receipt'], ['debit-orders', 'receipt'], ['account-payment-received', 'receipt'],
]);

const illustrationByCategory = new Map([
  ['movies', 'entertainment'], ['salary', 'income'], ['car-ownership', 'car-maintenance'], ['car-expenses', 'car-maintenance'], ['fees', 'bank-fees'], ['bank-charges', 'bank-fees'], ['home-support', 'home'],
  ['cellphone', 'phone'], ['cell-phone', 'phone'], ['e-hailing', 'ride-hailing'], ['ehailing', 'ride-hailing'],
]);

export function TransactionCategoryArtwork({ category, icon, size = 34 }: { category: string; icon?: string; size?: number }) {
  const key = category.trim().toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  const granular = icon && icon !== 'category' ? findCustomCategoryIcon(icon) : !icon ? findCustomCategoryIcon('custom-' + key) : undefined;
  if (granular?.sprite) {
    const { column, row } = granular.sprite;
    return <View accessible={false} accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
      style={{ width: size, height: size, flexShrink: 0, overflow: 'hidden' }}>
      <Image accessible={false} source={granular.source} resizeMode="stretch"
        style={{ position: 'absolute', width: size * customCategoryAtlasColumns, height: size * customCategoryAtlasColumns,
          left: -column * size, top: -row * size }} />
    </View>;
  }
  const artwork = artworkByCategory.get(key);
  const illustration = granular ?? (icon && icon !== 'category' ? findBudgetIcon(icon) : undefined)
    ?? (artwork ? undefined : findBudgetIcon(illustrationByCategory.get(key) ?? key));
  return illustration
    ? <Image accessible={false} accessibilityElementsHidden importantForAccessibility="no"
      source={illustration.source} resizeMode="contain" style={{ width: size, height: size, flexShrink: 0 }} />
    : <AppArtwork name={artwork ?? 'category'} size={size} />;
}

export function TransactionCategoryBadge({ category, icon }: { category: string; icon?: string }) {
  const { colors } = useAppTheme();
  const label = category.trim() || 'Uncategorised';
  const { iconFor } = useCategoryIconPreferences();
  return (
    <View style={[styles.badge, { backgroundColor: colors.informationSurface }]}>
      <TransactionCategoryArtwork category={label} icon={icon ?? iconFor(label)} size={19} />
      <Text style={[styles.label, { color: colors.informationText }]}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  badge: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs,
    marginStart: 'auto', borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs, maxWidth: '100%' },
  label: { ...typography.caption, flexShrink: 1 },
});
