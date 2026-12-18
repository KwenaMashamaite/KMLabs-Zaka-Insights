import { useState } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { AppArtwork, type AppArtworkName } from '../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import type { HomeBalance, HomeBalanceGroup } from '../models/homeFinancialData';
import { homeBalanceTone } from '../viewmodels/homeBalanceTones';

const presentation = {
  transactional: { title: 'Transactional', artwork: 'wallet' },
  credit: { title: 'Credit', artwork: 'creditCard' },
  savings: { title: 'Savings', artwork: 'savings' },
} satisfies Record<HomeBalanceGroup['kind'], { title: string; artwork: AppArtworkName }>;

const title = 'Account balance breakdown';
function BalanceBreakdownMark() {
  return (
    <View pointerEvents="none" accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.mark}>
      <Svg width={24} height={24} viewBox="0 0 24 24" accessible={false}>
        <Path d="M4 15 A8.5 8.5 0 0 1 10.5 3.65" stroke="#83BFA9" strokeWidth={4.5} fill="none" />
        <Path d="M12 3.5 A8.5 8.5 0 0 1 19.3 7.6" stroke="#E9A282" strokeWidth={4.5} fill="none" />
        <Path d="M20 8.9 A8.5 8.5 0 0 1 18.5 17.5" stroke="#EBC886" strokeWidth={4.5} fill="none" />
        <Path d="M17.4 18.55 A8.5 8.5 0 0 1 4.7 16.3" stroke="#E49A79" strokeWidth={4.5} fill="none" />
      </Svg>
    </View>
  );
}

function BalanceBreakdownGroup({ group }: { group: HomeBalanceGroup }) {
  const { colors, themeMode } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const { title, artwork } = presentation[group.kind];
  const palette = homeBalanceTone(themeMode, group.kind);
  const stackAmounts = width < 330 || fontScale > 1.35;
  const subtotal = group.total === null ? 'Unavailable' : formatMoney(group.total);
  return (
    <View style={[styles.group, { backgroundColor: palette.surface, borderColor: palette.border }]}>
      <View style={styles.groupHeader}>
        <View style={styles.groupIdentity}>
          <AppArtwork name={artwork} size={32} />
          <Text accessibilityRole="header" style={[typography.contentHeading, styles.label, { color: colors.text }]}>{title}</Text>
        </View>
        <Text accessibilityLabel={subtotal} numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.7}
          style={[typography.contentHeading, styles.amount, stackAmounts && styles.headerAmountWide, { color: palette.foreground }]}>
          {subtotal}
        </Text>
      </View>
      <View style={[styles.providers, { borderColor: palette.border }]}>
        {group.providers.map((provider) => {
          const amount = provider.total === null ? 'Unavailable' : formatMoney(provider.total);
          return (
            <View key={provider.provider.toLowerCase()} style={[styles.providerRow, stackAmounts && styles.stackedProvider]}>
              <View style={[styles.providerIdentity, stackAmounts && styles.stackedIdentity]}>
                <BankProviderIcon provider={provider.provider} />
                <View style={styles.label}>
                  <Text style={[typography.body, { color: colors.text }]}>{bankProviderPresentation(provider.provider).label}</Text>
                  {provider.reportedCount < provider.accountCount ? (
                    <Text style={[typography.caption, { color: colors.muted }]}>
                      {provider.reportedCount + ' of ' + provider.accountCount + ' reported'}
                    </Text>
                  ) : null}
                </View>
              </View>
              <Text accessibilityLabel={amount} numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.7}
                style={[typography.body, styles.amount, stackAmounts && styles.providerAmountWide, { color: colors.text }]}>
                {amount}
              </Text>
            </View>
          );
        })}
      </View>
    </View>
  );
}

export function HomeBalanceBreakdown({ balance }: { balance: HomeBalance }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [expanded, setExpanded] = useState(false);
  const toggle = () => {
    recordInteraction();
    setExpanded((value) => !value);
  };
  return (
    <View style={[styles.breakdown, { borderTopColor: colors.softBorder }]}>
      <Pressable accessibilityRole="button" accessibilityLabel={title} accessibilityState={{ expanded }} onPress={toggle}
        style={({ pressed }) => [styles.disclosure, pressed && styles.pressed]}>
        <BalanceBreakdownMark />
        <Text style={[typography.contentHeading, styles.disclosureLabel, { color: colors.text }]}>{title}</Text>
        <View style={expanded ? styles.reverseChevron : undefined} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <ControlIcon name="chevron-down" color={colors.muted} size={16} />
        </View>
      </Pressable>
      {expanded ? (
        <View style={styles.content}>
          {balance.groups.map((group) => <BalanceBreakdownGroup key={group.kind} group={group} />)}
          {balance.groups.length === 0 ? (
            <Text style={[typography.body, { color: colors.muted }]}>No accounts can be grouped yet.</Text>
          ) : null}
          {balance.mixedDates ? (
            <Text style={[typography.caption, { color: colors.muted }]}>Statement dates differ across accounts.</Text>
          ) : null}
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
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  breakdown: { borderTopWidth: StyleSheet.hairlineWidth },
  disclosure: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 50, paddingVertical: spacing.sm },
  disclosureLabel: { flex: 1, minWidth: 0 },
  mark: { flexShrink: 0 },
  pressed: { opacity: 0.75 },
  reverseChevron: { transform: [{ rotate: '180deg' }] },
  content: { gap: spacing.sm, paddingBottom: spacing.sm },
  group: { gap: spacing.sm, padding: spacing.md, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.xl },
  groupHeader: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.xs },
  groupIdentity: { flex: 1, minWidth: 126, flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  providers: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm, gap: spacing.sm },
  providerRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  stackedProvider: { flexDirection: 'column', alignItems: 'stretch', gap: spacing.xs },
  providerIdentity: { flex: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minWidth: 0 },
  stackedIdentity: { flex: 0 },
  label: { flex: 1, minWidth: 0 },
  amount: { flexShrink: 0, maxWidth: '54%', marginLeft: 'auto', textAlign: 'right', fontVariant: ['tabular-nums'] },
  headerAmountWide: { maxWidth: '100%', minWidth: '100%' },
  providerAmountWide: { maxWidth: '100%', minWidth: '100%' },
});
