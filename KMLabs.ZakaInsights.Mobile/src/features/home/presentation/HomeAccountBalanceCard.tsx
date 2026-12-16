import { HorizontalCardPager } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { maskedPortfolioNumber } from '../../accounts/viewmodels/accountPortfolio';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import { type HomeAccountBalance, type HomeBalance } from '../models/homeFinancialData';
import { homeEmptyPanels } from './homeEmptyPanels';

const dateFormatter = new Intl.DateTimeFormat('en-ZA', {
  day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
});

function AccountBalancePage({ account }: { account: HomeAccountBalance }) {
  const { colors } = useAppTheme();
  const name = account.name.trim() || account.accountType.trim() || 'Bank account';
  return (
    <View style={styles.content}>
      <View style={styles.providerRow}>
        <BankProviderIcon provider={account.provider} />
        <View style={styles.accountName}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{name}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {bankProviderPresentation(account.provider).label}
            {account.accountNumber ? ' · ' + maskedPortfolioNumber(account.accountNumber) : ''}
          </Text>
        </View>
      </View>
      <Text style={[styles.balanceValue, { color: colors.text }]}>
        {account.amount === null ? 'Balance unavailable' : formatMoney(account.amount)}
      </Text>
      <Text style={[typography.body, { color: colors.muted }]}>
        {account.date ? 'Statement: ' + dateFormatter.format(new Date(account.date + 'T12:00:00Z')) : 'Statement date unavailable.'}
      </Text>
    </View>
  );
}

function BalanceBreakdown({ balance }: { balance: HomeBalance }) {
  const { colors } = useAppTheme();
  const [expanded, setExpanded] = useState(false);
  return (
    <View style={[styles.breakdown, { borderTopColor: colors.softBorder }]}>
      <Pressable accessibilityRole="button" accessibilityState={{ expanded }}
        onPress={() => setExpanded((value) => !value)}
        style={({ pressed }) => [styles.disclosure, pressed && styles.pressed]}>
        <Text style={[typography.body, styles.rowLabel, { color: colors.text }]}>Account balance breakdown</Text>
        <View style={expanded ? styles.reverseChevron : undefined}>
          <ControlIcon name="chevron-down" color={colors.muted} size={16} />
        </View>
      </Pressable>
      {expanded ? (
        <View style={styles.content}>
          <Text style={[typography.caption, { color: colors.muted }]}>
            Totals use the latest reported balance for each account, not live balances.
            {balance.mixedDates ? ' Statement dates differ across accounts.' : ''}
          </Text>
          {balance.missingCount ? (
            <Text style={[typography.caption, { color: colors.muted }]}>
              {balance.missingCount + (balance.missingCount === 1 ? ' account is' : ' accounts are') + ' excluded from totals because a balance or statement date is missing.'}
            </Text>
          ) : null}
          {balance.unclassifiedCount ? (
            <Text style={[typography.caption, { color: colors.muted }]}>
              Accounts without a recognized account type are not included in the breakdown.
            </Text>
          ) : null}
          {balance.groups.length === 0 ? (
            <Text style={[typography.body, { color: colors.muted }]}>No accounts can be grouped yet.</Text>
          ) : null}
          {balance.groups.map((group) => (
            <View key={group.kind} style={[styles.group, { borderTopColor: colors.softBorder }]}>
              <View style={styles.subtotalRow}>
                <Text accessibilityRole="header" style={[typography.contentHeading, styles.rowLabel, { color: colors.text }]}>
                  {group.label}
                </Text>
                <Text style={[typography.contentHeading, styles.rowAmount, { color: colors.text }]}>
                  {group.total === null ? 'Unavailable' : formatMoney(group.total)}
                </Text>
              </View>
              {group.providers.map((provider) => (
                <View key={provider.provider.toLowerCase()} style={styles.subtotalRow}>
                  <Text style={[typography.body, styles.rowLabel, { color: colors.muted }]}>
                    {bankProviderPresentation(provider.provider).label}
                    {provider.reportedCount < provider.accountCount
                      ? ' · ' + provider.reportedCount + ' of ' + provider.accountCount + ' reported' : ''}
                  </Text>
                  <Text style={[typography.body, styles.rowAmount, { color: colors.text }]}>
                    {provider.total === null ? 'Unavailable' : formatMoney(provider.total)}
                  </Text>
                </View>
              ))}
            </View>
          ))}
        </View>
      ) : null}
    </View>
  );
}

export function HomeAccountBalanceCard({ balance }: { balance: HomeBalance }) {
  const { colors } = useAppTheme();
  const { accounts } = balance;
  return (
    <Panel style={styles.panel}>
      <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Latest reported balance</Text>
      {accounts.length === 0 ? (
        <View style={styles.content}>
          <Text style={[styles.balanceValue, { color: colors.text }]}>{homeEmptyPanels.balance.title}</Text>
          <Text style={[typography.body, { color: colors.muted }]}>{homeEmptyPanels.balance.description}</Text>
        </View>
      ) : (
        <>
          <HorizontalCardPager
            items={accounts}
            renderItem={(account) => <AccountBalancePage account={account} />}
            previousLabel="Previous account"
            nextLabel="Next account"
            pageLabel={(index, count) => 'Account ' + index + ' of ' + count}
            renderArrow={(previous, color) => <View style={previous ? styles.reverseChevron : undefined}>
              <ControlIcon name="chevron-right" color={color} size={20} />
            </View>}
          />
          <BalanceBreakdown balance={balance} />
        </>
      )}
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { borderRadius: radius.xl, gap: spacing.sm, padding: spacing.screen },
  content: { gap: spacing.sm },
  providerRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  accountName: { flex: 1, minWidth: 0 },
  balanceValue: { ...typography.screenTitle, fontVariant: ['tabular-nums'] },
  breakdown: { borderTopWidth: StyleSheet.hairlineWidth },
  disclosure: { minHeight: 44, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  pressed: { opacity: 0.75 },
  reverseChevron: { transform: [{ rotate: '180deg' }] },
  group: { borderTopWidth: StyleSheet.hairlineWidth, gap: spacing.xs, paddingTop: spacing.sm },
  subtotalRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', columnGap: spacing.md, rowGap: spacing.xs },
  rowLabel: { flexShrink: 1 },
  rowAmount: { flexShrink: 1, fontVariant: ['tabular-nums'] },
});
