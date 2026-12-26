import { EmptyState } from '../../../shared/feedback/EmptyState';
import { ChartTrack, ChartProgress } from '../../../shared/charts/ChartTrack';
import { useCallback, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Icon } from 'kmlabs.components.reactnative';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { LoanCreditPosition } from '../models/LoanCreditOverview';
import type { LoansClient } from '../services/LoansClient';
import { creditHealthBand, visibleCardSuffix } from '../viewmodels/loanCreditHealth';
import { FinanceHero, FinanceMetric, FinancePair, FinanceRing, FinanceSection } from './FinanceCards';

export type LoansTab = 'overview' | 'cards' | 'car';
export const loanTabs: { value: LoansTab; label: string }[] = [
  { value: 'overview', label: 'Overview' }, { value: 'cards', label: 'Credit cards' }, { value: 'car', label: 'Car finance' },
];
const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percentage = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 1 });
const date = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });
const cardKey = (card: LoanCreditPosition) => JSON.stringify([card.provider, card.maskedAccountNumber, card.accountName]);

export function LoanCreditCardsView({ client, onBack, onTab }: { client: LoansClient; onBack?: () => void; onTab: (tab: LoansTab) => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [detail, setDetail] = useState<string>();
  const [health, setHealth] = useState(false);
  const load = useCallback((signal: AbortSignal) => client.getCreditCards(signal), [client]);
  const state = useLoadBoundary('loan-credit-cards', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const cards = state.data?.creditCards ?? [];
  const ranked = cards.filter((item) => item.creditLimit > 0 && Number.isFinite(item.utilizationPercent))
    .sort((a, b) => b.utilizationPercent - a.utilizationPercent);
  const highest = ranked[0];
  const utilization = state.data && state.data.combinedCreditLimit > 0 ? state.data.overallUtilizationPercent : undefined;
  const band = utilization !== undefined ? creditHealthBand(utilization) : undefined;
  const bandColor = band === 'Healthy' ? colors.feedback.success.foreground : band === 'High' ? colors.feedback.error.foreground : band === 'Moderate' ? colors.feedback.warning.foreground : colors.muted;
  const matches = detail ? cards.filter((card) => cardKey(card) === detail) : [];
  const card = matches.length === 1 ? matches[0] : undefined;

  return <Screen backdrop="home" header={<ScreenHeader title="Loans & credit" description="Compare card balances and credit limits." onBack={onBack} />}
    refreshControl={refreshControl}>
    <View style={{ gap: spacing.md }}>
      <PanelTabs<LoansTab> label="Loans views" value="cards" onChange={onTab} options={loanTabs} />
      <LoadBoundary state={state} loadingLabel="Loading credit-card positions" failureTitle="Couldn’t load credit-card positions"
        empty={!cards.length} emptyTitle="No credit-card positions" emptyMessage="Import a supported credit-card statement to see its position here." onRetry={refresh}>
        {state.data ? <View style={{ gap: spacing.md }}>
          <FinanceHero>
            <FinanceMetric label="Total owed" value={money.format(state.data.totalOwed)}
              aside={<FinanceRing label={utilization === undefined ? 'Utilisation unavailable' : percentage.format(utilization) + '% used'}
                segments={utilization !== undefined ? [{ fraction: utilization / 100, color: bandColor }] : []}>
                <Text style={[typography.contentHeading, { color: bandColor }]}>{utilization === undefined ? '–' : percentage.format(utilization) + '%'}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>used</Text>
              </FinanceRing>} />
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: spacing.sm }}>
              <Text style={[typography.compactLabel, { color: bandColor }]}>{band ? band + ' utilisation' : 'Utilisation unavailable'}</Text>
              <Pressable accessibilityRole="button" accessibilityLabel="Learn more about credit health" hitSlop={10}
                onPress={() => { recordInteraction(); setHealth(true); }}><Icon name="info" size={18} color={bandColor} /></Pressable>
            </View>
            <FinancePair left={{ label: 'Combined limit', value: money.format(state.data.combinedCreditLimit) }}
              right={{ label: 'Available credit', value: money.format(state.data.availableCredit) }} />
          </FinanceHero>
          <FinanceSection title="Your credit cards" detail={cards.length + (cards.length === 1 ? ' card' : ' cards')} />
          {cards.map((item, index) => <CreditCardRow key={cardKey(item) + index} card={item} onPress={() => setDetail(cardKey(item))} />)}
          {highest && utilization !== undefined && cards.length > 1 && highest.utilizationPercent > utilization && ranked[1]?.utilizationPercent !== highest.utilizationPercent ? <Panel style={{ gap: spacing.sm }}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{highest.providerName} has the highest usage</Text>
            <Text style={[typography.body, { color: colors.muted }]}>You’ve used {percentage.format(highest.utilizationPercent)}% of this card’s limit, compared with {percentage.format(utilization)}% across your cards.</Text>
          </Panel> : null}
        </View> : null}
      </LoadBoundary>
    </View>
    {detail ? <BottomSheet visible title={card?.accountName || 'Credit card position'} onClose={() => setDetail(undefined)}>
      {card ? <>
        <CreditCardFacts card={card} />
      </> : <EmptyState icon="wallet" title="This card position couldn’t be matched" />}
    </BottomSheet> : null}
    {health && state.data ? <BottomSheet visible title="Credit health" purposeTone="info" onClose={() => setHealth(false)}>
      <CreditHealth value={utilization ?? NaN} />
      <Fact label="Healthy" value="Below 30%" />
      <Fact label="Moderate" value="30% to 50%" />
      <Fact label="High" value="Above 50%" />
      <Text style={[typography.body, { color: colors.muted }]}>These bands describe utilisation, not a credit score.</Text>
    </BottomSheet> : null}
  </Screen>;
}

function Fact({ label, value }: { label: string; value: string }) {
  const { colors } = useAppTheme();
  return <View style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm }}>
    <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
    <Text style={[typography.compactLabel, { color: colors.text }]}>{value}</Text>
  </View>;
}
function CreditHealth({ value, onInformation }: { value: number; onInformation?: () => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const band = creditHealthBand(value);
  const color = band === 'Healthy' ? colors.positive : band === 'High' ? colors.error : colors.informationText;
  return <Panel style={{ gap: spacing.sm }}>
    {onInformation ? <View style={styles.infoRow}>
      <Text style={[typography.body, { color: colors.muted }]}>Credit health</Text>
      <Pressable accessibilityRole="button" accessibilityLabel="Learn more about credit health" hitSlop={10}
        style={({ pressed }) => [styles.information, pressed && { backgroundColor: colors.surfaceRaised }]}
        onPress={() => { recordInteraction(); onInformation(); }}>
        <Icon name="info" size={17} color={colors.muted} />
      </Pressable>
    </View> : <Fact label="Credit health" value={band ?? 'Unavailable'} />}
    {Number.isFinite(value) ? <ChartProgress percent={value} color={color} label="Credit limit used"
      valueText={percentage.format(value) + '%'} /> : null}
  </Panel>;
}

function CreditCardRow({ card, onPress }: { card: LoanCreditPosition; onPress: () => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const name = card.providerName;
  const metadata = visibleCardSuffix(card.maskedAccountNumber);
  const balance = money.format(card.amountOwed);
  const band = card.creditLimit > 0 ? creditHealthBand(card.utilizationPercent) : undefined;
  const amountColor = band === 'Healthy' ? colors.feedback.success.foreground
    : band === 'Moderate' ? colors.feedback.warning.foreground
      : band === 'High' ? colors.feedback.error.foreground : colors.text;
  const spokenBand = band ? band + ' credit utilisation' : 'Credit utilisation unavailable';
  return <Panel style={styles.cardPanel}>
    <Pressable accessibilityRole="button" accessibilityLabel={`${name}, ${metadata}, ${balance} owed, ${spokenBand}`}
      onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => [styles.cardRow, pressed && styles.pressed]}>
      <View style={styles.cardTitleRow}>
        <BankProviderIcon provider={card.provider} size={42} />
        <View style={styles.cardCopy}>
          <Text style={[styles.cardTitle, { color: colors.text }]}>{name}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{metadata}</Text>
        </View>
        <View style={{ flexShrink: 1, alignItems: 'flex-end', maxWidth: '46%' }}>
          <Text style={[typography.caption, { color: colors.muted }]}>Owed</Text>
          <Text style={[styles.amount, { color: amountColor }]}>{balance}</Text>
        </View>
        <ControlIcon name="chevron-right" color={colors.muted} size={18} />
      </View>
      {band ? <ChartTrack percent={card.utilizationPercent} color={amountColor} /> : null}
      <View style={[styles.infoRow, { flexWrap: 'wrap' }]}>
        <Text style={[typography.compactLabel, { color: amountColor }]}>{band ? percentage.format(card.utilizationPercent) + '% used' : 'Utilisation unavailable'}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{money.format(card.availableCredit)} available</Text>
      </View>
    </Pressable>
  </Panel>;
}

function CreditCardFacts({ card }: { card: LoanCreditPosition }) {
  const { colors } = useAppTheme();
  const fields = [
    { label: 'Provider', value: card.providerName, provider: true },
    { label: 'Card', value: visibleCardSuffix(card.maskedAccountNumber) },
    { label: 'Amount owed', value: money.format(card.amountOwed) },
    { label: 'Credit limit', value: money.format(card.creditLimit) },
    { label: 'Available credit', value: money.format(card.availableCredit) },
    { label: 'Utilisation', value: card.creditLimit > 0 ? percentage.format(card.utilizationPercent) + '%' : 'Unavailable' },
    { label: 'Data through', value: date.format(new Date(card.dataThrough)) },
  ];
  return <View>
    {fields.map(({ label, value, provider }, index) => (
      <View key={label} style={[styles.detailRow, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
        <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
        <View style={styles.detailValue}>
          {provider ? <BankProviderIcon provider={card.provider} /> : null}
          <Text style={[typography.compactLabel, styles.detailValueText, { color: colors.text }]}>{value}</Text>
        </View>
      </View>
    ))}
  </View>;
}

const styles = StyleSheet.create({
  infoRow: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  information: { width: 28, height: 28, borderRadius: 14, alignItems: 'center', justifyContent: 'center' },
  cardPanel: { padding: 0 },
  cardRow: { minHeight: 56, padding: spacing.md, gap: spacing.sm },
  cardIcon: { height: 36, width: 36, borderRadius: 10, alignItems: 'center', justifyContent: 'center' },
  cardCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  cardTitleRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  cardTitle: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  amount: { ...typography.contentHeading, maxWidth: '100%', marginLeft: 'auto', textAlign: 'right', fontVariant: ['tabular-nums'] },
  chevron: { fontSize: 24 },
  pressed: { opacity: 0.75 },
  detailRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between',
    gap: spacing.sm, paddingVertical: spacing.sm },
  detailValue: { marginLeft: 'auto', maxWidth: '100%', flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  detailValueText: { flexShrink: 1, textAlign: 'right' },
});
