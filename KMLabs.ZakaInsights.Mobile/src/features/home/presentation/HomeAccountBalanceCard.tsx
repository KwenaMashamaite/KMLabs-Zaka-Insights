import { useLayoutEffect, useRef, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { maskedPortfolioNumber } from '../../accounts/viewmodels/accountPortfolio';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import { homeBalanceIndex, homeBalancePage, type HomeAccountBalance, type HomeBalance } from '../models/homeFinancialData';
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

function AccountPagerButton({ previous, disabled, onPress }: { previous?: boolean; disabled: boolean; onPress: () => void }) {
  const { colors } = useAppTheme();
  return (
    <Pressable accessibilityLabel={previous ? 'Previous account' : 'Next account'} accessibilityRole="button"
      accessibilityState={{ disabled }} disabled={disabled} onPress={onPress}
      style={({ pressed }) => [styles.pagerButton, { opacity: disabled ? 0.35 : pressed ? 0.7 : 1 }]}>
      <View style={previous ? styles.reverseChevron : undefined}>
        <ControlIcon name="chevron-right" color={colors.text} size={20} />
      </View>
    </Pressable>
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
  const [pageWidth, setPageWidth] = useState(0);
  const [selectedKey, setSelectedKey] = useState<string | null>(null);
  const pager = useRef<ScrollView>(null);
  const lastLayout = useRef('');
  const { accounts } = balance;
  const count = accounts.length;
  const selectedIndex = homeBalanceIndex(accounts, selectedKey);
  const resolvedKey = accounts[selectedIndex]?.key ?? null;
  const layout = JSON.stringify([pageWidth, accounts.map(({ key }) => key)]);

  useLayoutEffect(() => {
    if (resolvedKey !== selectedKey) setSelectedKey(resolvedKey);
    if (layout === lastLayout.current) return;
    const frame = requestAnimationFrame(() => {
      pager.current?.scrollTo({ x: selectedIndex * pageWidth, animated: false });
      lastLayout.current = layout;
    });
    return () => cancelAnimationFrame(frame);
  }, [layout, pageWidth, resolvedKey, selectedIndex, selectedKey]);

  function showPage(index: number) {
    const account = accounts[index];
    if (!account) return;
    setSelectedKey(account.key);
    pager.current?.scrollTo({ x: index * pageWidth, animated: false });
  }

  function selectFromOffset(offset: number) {
    const index = homeBalancePage(offset, pageWidth, count);
    setSelectedKey(accounts[index]?.key ?? null);
  }

  return (
    <Panel style={styles.panel}>
      <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Latest reported balance</Text>
      {count === 0 ? (
        <View style={styles.content}>
          <Text style={[styles.balanceValue, { color: colors.text }]}>{homeEmptyPanels.balance.title}</Text>
          <Text style={[typography.body, { color: colors.muted }]}>{homeEmptyPanels.balance.description}</Text>
        </View>
      ) : (
        <>
          <View onLayout={(event) => setPageWidth(event.nativeEvent.layout.width)}>
            {pageWidth > 0 ? (
              <ScrollView ref={pager} horizontal pagingEnabled directionalLockEnabled nestedScrollEnabled
                showsHorizontalScrollIndicator={false} scrollEnabled={count > 1} bounces={false}
                onScrollEndDrag={(event) => selectFromOffset(event.nativeEvent.contentOffset.x)}
                onMomentumScrollEnd={(event) => selectFromOffset(event.nativeEvent.contentOffset.x)}>
                {accounts.map((account, index) => (
                  <View key={account.key} style={{ width: pageWidth }}
                    accessibilityElementsHidden={index !== selectedIndex}
                    importantForAccessibility={index === selectedIndex ? 'auto' : 'no-hide-descendants'}>
                    <AccountBalancePage account={account} />
                  </View>
                ))}
              </ScrollView>
            ) : <AccountBalancePage account={accounts[selectedIndex]} />}
          </View>
          <View style={styles.pagination}>
            {count > 1 ? <AccountPagerButton previous disabled={selectedIndex === 0} onPress={() => showPage(selectedIndex - 1)} /> : null}
            <Text accessibilityLabel={'Account ' + (selectedIndex + 1) + ' of ' + count} accessibilityLiveRegion="polite"
              style={[typography.caption, { color: colors.muted }]}>
              {selectedIndex + 1} of {count}
            </Text>
            {count > 1 ? <AccountPagerButton disabled={selectedIndex === count - 1} onPress={() => showPage(selectedIndex + 1)} /> : null}
          </View>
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
  pagination: { alignItems: 'center', justifyContent: 'center', flexDirection: 'row', gap: spacing.sm },
  pagerButton: { minWidth: 44, minHeight: 44, alignItems: 'center', justifyContent: 'center' },
  breakdown: { borderTopWidth: StyleSheet.hairlineWidth },
  disclosure: { minHeight: 44, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  pressed: { opacity: 0.75 },
  reverseChevron: { transform: [{ rotate: '180deg' }] },
  group: { borderTopWidth: StyleSheet.hairlineWidth, gap: spacing.xs, paddingTop: spacing.sm },
  subtotalRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', columnGap: spacing.md, rowGap: spacing.xs },
  rowLabel: { flexShrink: 1 },
  rowAmount: { flexShrink: 1, fontVariant: ['tabular-nums'] },
});
