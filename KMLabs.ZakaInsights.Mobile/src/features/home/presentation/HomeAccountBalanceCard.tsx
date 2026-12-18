import { HorizontalCardPager } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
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
import { HomeBalanceBreakdown } from './HomeBalanceBreakdown';

const dateFormatter = new Intl.DateTimeFormat('en-ZA', {
  day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
});

function AccountBalancePage({ account }: { account: HomeAccountBalance }) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 370 || fontScale > 1.2;
  const artwork = account.kind === 'credit' ? 'creditCard' : account.kind === 'savings' ? 'savings' : 'wallet';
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
      <View style={[styles.balanceHero, stacked && styles.stackedHero]}>
        <View style={styles.balanceCopy}>
          <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Latest reported balance</Text>
          <Text style={[styles.heroValue, { color: colors.text }]}>
            {account.amount === null ? 'Balance unavailable' : formatMoney(account.amount)}
          </Text>
          <View style={styles.statementRow}>
            <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
              <ControlIcon name="calendar" color={colors.muted} size={16} />
            </View>
            <Text style={[typography.body, styles.statementDate, { color: colors.muted }]}>
              {account.date ? 'Statement: ' + dateFormatter.format(new Date(account.date + 'T12:00:00Z')) : 'Statement date unavailable.'}
            </Text>
          </View>
        </View>
        <View style={stacked ? styles.stackedArtwork : undefined}>
          <AppArtwork name={artwork} size={stacked ? 72 : 112} />
        </View>
      </View>
    </View>
  );
}

export function HomeAccountBalanceCard({ balance }: { balance: HomeBalance }) {
  const { colors } = useAppTheme();
  const { accounts } = balance;
  return (
    <Panel style={[styles.panel, accounts.length > 0 && styles.withBreakdown]}>
      {accounts.length === 0 ? (
        <View style={styles.content}>
          <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>Latest reported balance</Text>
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
          <HomeBalanceBreakdown balance={balance} />
        </>
      )}
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { borderRadius: radius.xl, gap: spacing.sm, padding: spacing.screen },
  withBreakdown: { paddingBottom: 0 },
  content: { gap: spacing.sm },
  providerRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  accountName: { flex: 1, minWidth: 0 },
  balanceHero: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingTop: spacing.sm },
  stackedHero: { flexDirection: 'column', alignItems: 'stretch' },
  balanceCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  stackedArtwork: { alignSelf: 'flex-end' },
  statementRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  statementDate: { flexShrink: 1 },
  heroValue: { ...typography.display, fontVariant: ['tabular-nums'] },
  balanceValue: { ...typography.screenTitle, fontVariant: ['tabular-nums'] },
  reverseChevron: { transform: [{ rotate: '180deg' }] },
});
