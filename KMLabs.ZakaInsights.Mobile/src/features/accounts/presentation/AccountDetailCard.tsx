import { StyleSheet, Text, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { ActionButton } from '../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../shared/components/AppArtwork';
import { FinancialDataRow } from '../../../shared/components/FinancialDataRow';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { TransactionAccount } from '../../transactions/models/TransactionAccount';
import { portfolioKindLabel } from '../viewmodels/accountPortfolio';
import { AccountBrandRow } from './AccountBrandRow';

const artwork: Record<string, AppArtworkName> = { Transactional: 'wallet', Savings: 'savings', Credit: 'creditCard' };
const zar = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });

export function AccountDetailCard({ account, disabled, onEdit }: {
  account: TransactionAccount; disabled: boolean; onEdit: () => void;
}) {
  const { colors } = useAppTheme();
  const kind = portfolioKindLabel(account.kind);
  const balance = account.currentBalance;
  const hasBalance = typeof balance === 'number' && Number.isFinite(balance);
  const amountColor = !hasBalance ? colors.muted : balance < 0 ? colors.error : colors.text;

  return (
    <Panel style={[styles.card, { borderColor: colors.feedback.info.border }]}>
      <AccountBrandRow identity={account} name={account.name || account.accountType || 'Account'}
        action={<ActionButton label="Edit" icon="edit" variant="secondary" disabled={disabled} onPress={onEdit} />} />
      <View style={{ borderTopColor: colors.softBorder, borderTopWidth: StyleSheet.hairlineWidth }}>
        <View style={styles.typeRow}>
          <Text style={[typography.body, { color: colors.muted }]}>Account type</Text>
          <View style={styles.kind}>
            <AppArtwork name={artwork[kind] ?? 'accounts'} size={20} />
            <Text style={[typography.compactLabel, styles.typeLabel, { color: colors.text }]}>
              {kind === 'Other accounts' && account.accountType ? account.accountType : kind}
            </Text>
          </View>
        </View>
        {kind === 'Credit' && typeof account.creditLimit === 'number' && Number.isFinite(account.creditLimit) ?
          <FinancialDataRow label="Credit limit" value={zar.format(account.creditLimit)} emphasized /> : null}
        {kind === 'Credit' && Number.isFinite(account.creditInterestRatePercent) ?
          <FinancialDataRow label="Interest rate" value={account.creditInterestRatePercent + '%'} /> : null}
        {kind === 'Savings' && Number.isFinite(account.noticePeriodDays) ?
          <FinancialDataRow label="Notice period" value={account.noticePeriodDays + ' days'} /> : null}
      </View>
      <View style={[styles.balance, { borderTopColor: colors.softBorder }]}>
        <View pointerEvents="none" accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.wave}>
          <Svg width="100%" height="100%" viewBox="0 0 200 90" preserveAspectRatio="none">
            {Array.from({ length: 12 }, (_, i) => <Path key={i} d={`M 0 87 C 58 ${34 + 3 * i}, 99 ${93 - 3 * i}, 200 ${4 + 7 * i}`}
              fill="none" stroke={colors.informationText} strokeWidth={0.7} opacity={0.24} />)}
          </Svg>
        </View>
        <Text style={[typography.body, { color: colors.muted }]}>Current balance</Text>
        <Text style={[hasBalance ? typography.display : typography.contentHeading, styles.amount, { color: amountColor }]}>
          {hasBalance ? zar.format(balance) : 'Unavailable'}
        </Text>
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  card: { gap: spacing.sm, padding: spacing.md, overflow: 'hidden' },
  typeRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between',
    gap: spacing.sm, paddingVertical: spacing.sm },
  kind: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, flexShrink: 1 },
  typeLabel: { flexShrink: 1 },
  balance: { borderTopWidth: StyleSheet.hairlineWidth, gap: spacing.xs, paddingTop: spacing.md },
  amount: { fontVariant: ['tabular-nums'] },
  wave: { position: 'absolute', right: -spacing.md, bottom: -spacing.md, width: '55%', height: 72 },
});
