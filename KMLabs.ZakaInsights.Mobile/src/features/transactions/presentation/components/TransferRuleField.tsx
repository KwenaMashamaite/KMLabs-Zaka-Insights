import { Icon, LabeledFieldFrame } from 'kmlabs.components.reactnative';
import { useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { maskedPortfolioNumber, portfolioProviderLabel } from '../../../accounts/viewmodels/accountPortfolio';
import type { TransactionAccount } from '../../models/TransactionAccount';

export function TransferAccountSummary({ account }: { account: TransactionAccount }) {
  const { colors } = useAppTheme();
  return <View style={styles.row}>
    <BankProviderIcon provider={account.provider} size={30} />
    <View style={styles.copy}>
      <Text style={[typography.body, { color: colors.text }]}>{account.name || account.accountType}</Text>
      <Text style={[typography.caption, { color: colors.muted }]}>
        {portfolioProviderLabel(account.provider)} · {maskedPortfolioNumber(account.accountNumber)}
      </Text>
    </View>
  </View>;
}

/** A shared field frame with room for the account or transaction's secondary label. */
export function TransferRuleField({ label, accessibilityValue, value, description, summary, disabled = false, onPress }: {
  label?: string;
  accessibilityValue?: string;
  value?: string;
  description?: string;
  summary?: ReactNode;
  disabled?: boolean;
  onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const [focused, setFocused] = useState(false);
  return <Pressable accessibilityRole="button" accessibilityLabel={[label, accessibilityValue || value, description].filter(Boolean).join(', ')}
    accessibilityState={{ disabled }} disabled={disabled} onFocus={() => setFocused(true)} onBlur={() => setFocused(false)}
    onPress={() => { interact(); onPress(); }}>
    <LabeledFieldFrame label={label} focused={focused} disabled={disabled}>
      <View style={[styles.row, styles.field]}>
        <View style={styles.copy}>
          {summary ?? <>
            <Text style={[typography.body, { color: colors.text }]}>{value}</Text>
            {description ? <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text> : null}
          </>}
        </View>
        <Icon name="chevronDown" size={17} color={colors.muted} />
      </View>
    </LabeledFieldFrame>
  </Pressable>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  field: { flex: 1, minWidth: 0, paddingVertical: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
});
