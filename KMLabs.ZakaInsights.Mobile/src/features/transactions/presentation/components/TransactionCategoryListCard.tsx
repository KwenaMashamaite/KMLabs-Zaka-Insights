import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionCategoryListItem } from '../../viewmodels/derivedCategoryData';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

export function TransactionCategoryListCard({ item, onPress }: { item: TransactionCategoryListItem; onPress: () => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const count = item.transactionCount;
  const { iconFor } = useCategoryIconPreferences();
  const icon = item.custom ? item.custom.icon : item.bankIcon === undefined ? iconFor(item.name) : item.bankIcon;
  const countLabel = count === 0 ? 'No transactions' : count + (count === 1 ? ' transaction' : ' transactions');
  const bankLabels = item.providers.map((provider) => bankProviderPresentation(provider).label);
  return <Pressable accessibilityRole="button" accessibilityLabel={[item.name, ...bankLabels, countLabel,
    count > 0 ? formatMoney(item.amount) : undefined].filter(Boolean).join(', ')}
    onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => pressed && styles.pressed}>
    <Panel style={styles.row}>
      <TransactionCategoryArtwork category={item.name} icon={icon ?? undefined} />
      <View style={styles.copy}>
        <Text style={[typography.body, styles.strong, { color: colors.text }]}>{item.name}</Text>
        <View style={styles.metadata}>
          {item.providers.map((provider) => <BankProviderIcon key={provider} provider={provider} size={20} />)}
          <Text style={[typography.caption, { color: colors.muted, flexShrink: 1 }]}>{countLabel}</Text>
        </View>
      </View>
      {count > 0 ? <Text style={[typography.body, styles.amount, { color: colors.text }]}>{formatMoney(item.amount)}</Text> : null}
      <ControlIcon name="chevron-right" color={colors.muted} size={16} />
    </Panel>
  </Pressable>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  metadata: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.xs },
  strong: { fontWeight: '700' },
  amount: { fontWeight: '800', textAlign: 'right', maxWidth: '40%', fontVariant: ['tabular-nums'] },
  pressed: { opacity: 0.78 },
});
