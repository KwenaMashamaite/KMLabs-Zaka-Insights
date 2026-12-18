import { useState } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { AppArtwork, type AppArtworkName } from '../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import type { FeedbackTone } from '../../../theme/appTheme';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';
import type { HomeBalance, HomeBalanceGroup } from '../models/homeFinancialData';

const presentation = {
  transactional: { title: 'Transactional', artwork: 'wallet', tone: 'success' },
  credit: { title: 'Credit', artwork: 'creditCard', tone: 'error' },
  savings: { title: 'Savings', artwork: 'savings', tone: 'warning' },
} satisfies Record<HomeBalanceGroup['kind'], { title: string; artwork: AppArtworkName; tone: FeedbackTone }>;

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
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const { title, artwork, tone } = presentation[group.kind];
  const palette = colors.feedback[tone];
  const compact = width < 380 || fontScale > 1.2;
  return (
    <View style={[styles.group, compact && styles.stacked, { backgroundColor: palette.surface, borderColor: palette.border }]}>
      <AppArtwork name={artwork} size={compact ? 48 : 64} />
      <View style={styles.groupContent}>
        <View style={styles.subtotalRow}>
          <Text accessibilityRole="header" style={[typography.contentHeading, styles.rowLabel, { color: colors.text }]}>{title}</Text>
          <Text style={[typography.contentHeading, styles.amount, { color: palette.foreground }]}>
            {group.total === null ? 'Unavailable' : formatMoney(group.total)}
          </Text>
        </View>
        <View style={[styles.providers, { borderTopColor: palette.border }]}>
          {group.providers.map((provider) => (
            <View key={provider.provider.toLowerCase()} style={styles.subtotalRow}>
              <View style={styles.providerIdentity}>
                <BankProviderIcon provider={provider.provider} />
                <View style={styles.rowLabel}>
                  <Text style={[typography.body, { color: colors.text }]}>{bankProviderPresentation(provider.provider).label}</Text>
                  {provider.reportedCount < provider.accountCount ? (
                    <Text style={[typography.caption, { color: colors.muted }]}>
                      {provider.reportedCount + ' of ' + provider.accountCount + ' reported'}
                    </Text>
                  ) : null}
                </View>
              </View>
              <Text style={[typography.body, styles.amount, { color: colors.text }]}>
                {provider.total === null ? 'Unavailable' : formatMoney(provider.total)}
              </Text>
            </View>
          ))}
        </View>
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
  group: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, padding: spacing.md,
    borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.xl },
  stacked: { flexDirection: 'column' },
  groupContent: { flex: 1, minWidth: 0, alignSelf: 'stretch', gap: spacing.sm },
  providers: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm, gap: spacing.xs },
  subtotalRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center',
    justifyContent: 'space-between', columnGap: spacing.sm, rowGap: spacing.xs },
  providerIdentity: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, flexShrink: 1, minWidth: 0 },
  rowLabel: { flexShrink: 1, minWidth: 0 },
  amount: { flexShrink: 1, marginLeft: 'auto', textAlign: 'right', fontVariant: ['tabular-nums'] },
});
