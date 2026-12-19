import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon, ControlIconName } from '../../../../shared/components/ControlIcon';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

export const groupingIcons: { value: string; label: string; glyph: ControlIconName }[] = [
  { value: 'category', label: 'General', glyph: 'category' },
  { value: 'shopping', label: 'Shopping', glyph: 'receipt' },
  { value: 'groceries', label: 'Groceries', glyph: 'receipt' },
  { value: 'restaurant', label: 'Food', glyph: 'category' },
  { value: 'fast-food', label: 'Takeaways', glyph: 'category' },
  { value: 'coffee', label: 'Coffee', glyph: 'category' },
  { value: 'transport', label: 'Transport', glyph: 'category' },
  { value: 'bus', label: 'Bus', glyph: 'category' },
  { value: 'train', label: 'Train', glyph: 'category' },
  { value: 'flight', label: 'Travel', glyph: 'category' },
  { value: 'fuel', label: 'Fuel', glyph: 'category' },
  { value: 'home', label: 'Home', glyph: 'budgets' },
  { value: 'rent', label: 'Rent', glyph: 'budgets' },
  { value: 'utilities', label: 'Utilities', glyph: 'budgets' },
  { value: 'electricity', label: 'Electricity', glyph: 'budgets' },
  { value: 'water', label: 'Water', glyph: 'budgets' },
  { value: 'wifi', label: 'Internet', glyph: 'budgets' },
  { value: 'receipt', label: 'Bills', glyph: 'receipt' },
  { value: 'payments', label: 'Payments', glyph: 'wallet' },
  { value: 'bank', label: 'Banking', glyph: 'bank' },
  { value: 'card', label: 'Card', glyph: 'wallet' },
  { value: 'cash', label: 'Cash', glyph: 'wallet' },
  { value: 'savings', label: 'Savings', glyph: 'bank' },
  { value: 'phone', label: 'Phone', glyph: 'category' },
  { value: 'work', label: 'Work', glyph: 'category' },
  { value: 'school', label: 'Education', glyph: 'category' },
  { value: 'health', label: 'Health', glyph: 'category' },
  { value: 'fitness', label: 'Fitness', glyph: 'category' },
  { value: 'family', label: 'Family', glyph: 'category' },
  { value: 'childcare', label: 'Child care', glyph: 'category' },
  { value: 'clothes', label: 'Clothes', glyph: 'category' },
  { value: 'personal-care', label: 'Personal care', glyph: 'category' },
  { value: 'hair', label: 'Hair', glyph: 'category' },
  { value: 'gifts', label: 'Gifts', glyph: 'category' },
  { value: 'entertainment', label: 'Entertainment', glyph: 'category' },
  { value: 'music', label: 'Music', glyph: 'category' },
  { value: 'games', label: 'Games', glyph: 'category' },
  { value: 'repairs', label: 'Repairs', glyph: 'category' },
  { value: 'insurance', label: 'Insurance', glyph: 'bank' },
  { value: 'heart', label: 'Support', glyph: 'category' },
  { value: 'income', label: 'Income', glyph: 'wallet' },
  { value: 'debt', label: 'Debt', glyph: 'bank' },
  { value: 'tax', label: 'Tax', glyph: 'bank' },
  { value: 'wallet', label: 'Wallet', glyph: 'wallet' },
  { value: 'atm', label: 'ATM', glyph: 'wallet' },
  { value: 'store', label: 'Store', glyph: 'receipt' },
  { value: 'subscriptions', label: 'Subscriptions', glyph: 'receipt' },
  { value: 'cloud', label: 'Cloud', glyph: 'category' },
  { value: 'laptop', label: 'Technology', glyph: 'category' },
  { value: 'pets', label: 'Pets', glyph: 'category' },
  { value: 'travel-stay', label: 'Stay', glyph: 'category' },
  { value: 'holiday', label: 'Holiday', glyph: 'category' },
  { value: 'parking', label: 'Parking', glyph: 'category' },
  { value: 'cleaning', label: 'Cleaning', glyph: 'category' },
  { value: 'charity', label: 'Giving', glyph: 'category' },
];

export function GroupingCategoryRow({ label, description, icon = 'category', amount, onPress }: {
  label: string; description?: string; icon?: string; amount?: string; onPress?: () => void;
}) {
  const { colors } = useAppTheme();
  const row = (
    <Panel style={styles.row}>
      <TransactionCategoryArtwork category={label} icon={icon} />
      <View style={styles.copy}>
        <Text style={[styles.title, { color: colors.text }]}>{label}</Text>
        {description ? <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text> : null}
      </View>
      {amount ? <Text style={[styles.amount, { color: colors.text }]}>{amount}</Text> : null}
      {onPress ? <ControlIcon name="chevron-right" color={colors.muted} size={16} /> : null}
    </Panel>
  );
  return onPress ? <Pressable accessibilityRole="button" onPress={onPress} style={({ pressed }) => pressed && styles.pressed}>{row}</Pressable> : row;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  amount: { ...typography.body, fontWeight: '800', maxWidth: '45%', textAlign: 'right', fontVariant: ['tabular-nums'] },
  title: { ...typography.body, fontWeight: '700' },
  pressed: { opacity: 0.78 },
});
