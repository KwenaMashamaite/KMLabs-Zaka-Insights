import { EmptyState } from '../../../shared/feedback/EmptyState';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { formatCurrency } from '../../salary/viewmodels/salaryPayslipList';
import type { PetrolCardTransaction } from '../models/PetrolCardTransaction';
import { petrolTransactionArtwork, petrolTransactionDate, petrolTransactionLabel, petrolUnit } from '../viewmodels/petrolTransactionPresentation';

const money = (value: number | null | undefined) => typeof value === 'number' && Number.isFinite(value) ? formatCurrency(value) : undefined;

export function PetrolTransactionCard({ item, onPress }: { item: PetrolCardTransaction; onPress?: () => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const title = petrolTransactionLabel(item);
  const date = petrolTransactionDate(item.transactionDate);
  const units = item.litres != null && item.litres > 0 ? petrolUnit(item.litres, 'L') : undefined;
  const time = onPress ? undefined : item.transactionTime?.slice(0, 5);
  const metadata = [date, time, units].filter(Boolean).join(' · ');
  const amount = formatCurrency(item.totalAmount);
  const content = <>
    <View style={styles.identity}>
      <AppArtwork name={petrolTransactionArtwork(item)} size={onPress ? 34 : 42} />
      <View style={styles.copy}>
        <Text style={[typography.segment, { color: colors.text }]}>{title}</Text>
        <Text style={[typography.body, { color: colors.muted }]}>{metadata}</Text>
      </View>
    </View>
    <View style={styles.trailing}>
      <Text style={[onPress ? typography.segment : typography.sectionTitle, styles.amount, { color: colors.text }]}>{amount}</Text>
      {onPress ? <ControlIcon name="chevron-right" color={colors.muted} size={16} /> : null}
    </View>
  </>;

  return <Panel variant={onPress ? 'default' : 'selected'} style={styles.panel}>
    {onPress ? <Pressable accessibilityRole="button" accessibilityLabel={[title, metadata, amount].filter(Boolean).join(', ')}
      onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => [styles.row, pressed && styles.pressed]}>{content}</Pressable>
      : <View style={styles.row}>{content}</View>}
  </Panel>;
}

export function PetrolTransactionDetails({ item, onClose }: { item?: PetrolCardTransaction; onClose: () => void }) {
  const { colors } = useAppTheme();
  const fields = item ? ([
    ['VAT-inclusive amount', money(item.vatInclusiveAmount)],
    ['Odometer', petrolUnit(item.odometer, 'km')],
    ['Distance', petrolUnit(item.distanceKilometres, 'km')],
    ['Cost per litre', money(item.costPerLitre)],
    ['Interest', money(item.interestAmount)],
    ['Town', item.town],
    ['Oil company', item.oilCompany],
    ['Description', item.merchant?.trim() && item.description?.trim() !== item.merchant.trim() ? item.description?.trim() : undefined],
  ] as const).filter(([, value]) => value != null && value !== '') : [];

  return <BottomSheet visible title={item && petrolTransactionArtwork(item) === 'fuel' ? 'Fuel transaction' : 'Statement transaction'} onClose={onClose}>
    {item ? <View style={styles.details}>
      <PetrolTransactionCard item={item} />
      {fields.length > 0 ? <View>
        {fields.map(([label, value], index) => <View key={label}
          style={[styles.fact, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderTopColor: colors.softBorder }]}>
          <Text style={[typography.bodyLarge, styles.factLabel, { color: colors.muted }]}>{label}</Text>
          <Text selectable style={[typography.segment, styles.factValue, { color: colors.text }]}>{value}</Text>
        </View>)}
      </View> : null}
    </View> : <EmptyState icon="receipt" title="This transaction is no longer available" />}
  </BottomSheet>;
}

const styles = StyleSheet.create({
  panel: { padding: 0 },
  row: { minHeight: 64, flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between',
    columnGap: spacing.md, rowGap: spacing.xs, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, flexBasis: 136, flexGrow: 1, flexShrink: 1 },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  trailing: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, marginStart: 'auto', maxWidth: '100%' },
  amount: { flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
  details: { gap: spacing.md },
  fact: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm, paddingVertical: spacing.md },
  factLabel: { flexShrink: 1 },
  factValue: { flexShrink: 1, textAlign: 'right', marginStart: 'auto' },
  pressed: { opacity: 0.72 },
});
