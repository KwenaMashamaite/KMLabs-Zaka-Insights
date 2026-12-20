import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionSort } from '../../models/TransactionApiTypes';
import { defaultTransactionSortDirection, transactionSortDirections, transactionSortFields } from '../../viewmodels/transactionLedgerPresentation';

const artwork: Record<TransactionSort['sortBy'], AppArtworkName> = {
  1: 'calendar', 2: 'receipt', 8: 'wallet', 3: 'category', 4: 'moneyIn', 5: 'moneyOut',
  6: 'bankFees', 7: 'balance', 9: 'transactions',
};

interface TransactionSortSheetProps {
  sort: TransactionSort;
  singleAccount: boolean;
  onClose: () => void;
  onConfirm: (sort: TransactionSort) => void;
}

export function TransactionSortSheet({ sort, singleAccount, onClose, onConfirm }: TransactionSortSheetProps) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const [field, setField] = useState<TransactionSort['sortBy']>(() => sort.sortBy === 7 && !singleAccount ? 1 : sort.sortBy);
  const [directions, setDirections] = useState<Partial<Record<TransactionSort['sortBy'], TransactionSort['direction']>>>(() => ({ [sort.sortBy]: sort.direction }));
  const direction = directions[field] ?? defaultTransactionSortDirection(field);
  const valid = field !== 7 || singleAccount;
  return <BottomSheet visible title="Sort transactions" onClose={onClose}
    footer={<SheetActionFooter><ActionButton label="Apply sort" disabled={!valid}
      onPress={() => { if (valid) onConfirm({ sortBy: field, direction }); }} /></SheetActionFooter>}>
    <Panel style={styles.group}>
      {transactionSortFields.map((option, index) => {
        const disabled = option.value === 7 && !singleAccount;
        const selected = field === option.value && !disabled;
        const hint = disabled ? 'Select one account to sort by balance.' : undefined;
        return <Pressable key={option.value} accessibilityRole="radio" accessibilityLabel={option.label}
          accessibilityHint={hint} accessibilityState={{ checked: selected, disabled }} disabled={disabled}
          onPress={() => { interact(); setField(option.value); }} style={({ pressed }) => [styles.option, pressed && styles.pressed]}>
          <View style={[styles.art, disabled && styles.disabled]}><AppArtwork name={artwork[option.value]} size={28} /></View>
          <View style={[styles.content, index > 0 && { borderTopColor: colors.softBorder, borderTopWidth: StyleSheet.hairlineWidth }]}>
            <View style={styles.copy}>
              <Text style={[typography.body, { color: disabled ? colors.muted : selected ? colors.informationText : colors.text,
                fontWeight: selected ? '700' : '400' }]}>{option.label}</Text>
              {hint ? <Text style={[typography.caption, { color: colors.muted }]}>{hint}</Text> : null}
            </View>
            <View style={disabled && styles.disabled}><SelectionMark selected={selected} /></View>
          </View>
        </Pressable>;
      })}
    </Panel>
    <SegmentedTabs label="Sort direction" options={transactionSortDirections(field)} value={direction === 1 ? '1' : '2'}
      onChange={(value) => { interact(); setDirections((current) => ({ ...current, [field]: value === '1' ? 1 : 2 })); }} />
  </BottomSheet>;
}

const styles = StyleSheet.create({
  group: { paddingVertical: 0, gap: 0 },
  option: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  art: { flexShrink: 0 },
  content: { minHeight: 48, flex: 1, minWidth: 0, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  disabled: { opacity: 0.5 },
  pressed: { opacity: 0.75 },
});
