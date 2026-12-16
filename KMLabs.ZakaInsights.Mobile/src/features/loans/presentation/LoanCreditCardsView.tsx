import { useCallback, useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { LoanCreditPosition } from '../models/LoanCreditOverview';
import type { LoansClient } from '../services/LoansClient';
import { creditHealthBand, visibleCardSuffix } from '../viewmodels/loanCreditHealth';

export type LoansTab = 'overview' | 'cards' | 'car';
export const loanTabs: { value: LoansTab; label: string }[] = [
  { value: 'overview', label: 'Overview' }, { value: 'cards', label: 'Credit cards' }, { value: 'car', label: 'Car finance' },
];
const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percentage = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 1 });
const date = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });
const cardKey = (card: LoanCreditPosition) => JSON.stringify([card.provider, card.maskedAccountNumber, card.accountName]);

export function LoanCreditCardsView({ client, onBack, onTab }: { client: LoansClient; onBack: () => void; onTab: (tab: LoansTab) => void }) {
  const { colors } = useAppTheme();
  const [detail, setDetail] = useState<string>();
  const [health, setHealth] = useState(false);
  const load = useCallback((signal: AbortSignal) => client.getCreditCards(signal), [client]);
  const state = useLoadBoundary('loan-credit-cards', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const cards = state.data?.creditCards ?? [];
  const matches = detail ? cards.filter((card) => cardKey(card) === detail) : [];
  const card = matches.length === 1 ? matches[0] : undefined;

  return <Screen backdrop="home" header={<ScreenHeader title="Loans & credit" subtitle="Based on imported statements" onBack={onBack} />}
    refreshControl={refreshControl}>
    <View style={{ gap: spacing.md }}>
      <SegmentedTabs<LoansTab> label="Loans views" compact value="cards" onChange={onTab} options={loanTabs} />
      <LoadBoundary state={state} loadingLabel="Loading credit-card positions" failureTitle="Couldn’t load credit-card positions"
        empty={!cards.length} emptyTitle="No credit-card positions" emptyMessage="Import a supported credit-card statement to see its position here." onRetry={refresh}>
        {state.data ? <View style={{ gap: spacing.md }}>
          <Panel style={{ gap: spacing.xs }}>
            <Text style={[typography.caption, { color: colors.muted }]}>Total owed</Text>
            <Text style={[typography.display, { color: colors.text }]}>{money.format(state.data.totalOwed)}</Text>
            <Fact label="Combined limit" value={money.format(state.data.combinedCreditLimit)} />
            <Fact label="Available credit" value={money.format(state.data.availableCredit)} />
          </Panel>
          <CreditHealth value={state.data.overallUtilizationPercent} />
          <SheetAction icon="info" label="How credit health bands work" onPress={() => setHealth(true)} />
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Your credit cards</Text>
          {cards.map((item, index) => <SheetAction key={cardKey(item) + index} icon="wallet" label={item.accountName || item.providerName}
            hint={[item.providerName, visibleCardSuffix(item.maskedAccountNumber), money.format(item.amountOwed)].join(' · ')} onPress={() => setDetail(cardKey(item))} />)}
        </View> : null}
      </LoadBoundary>
    </View>
    {detail ? <BottomSheet visible title={card?.accountName || 'Credit card position'} onClose={() => setDetail(undefined)}
      footer={<ActionButton label="Done" onPress={() => setDetail(undefined)} />}>
      {card ? <>
        <Fact label="Card" value={card.providerName + ' · ' + visibleCardSuffix(card.maskedAccountNumber)} />
        <Fact label="Amount owed" value={money.format(card.amountOwed)} />
        <Fact label="Credit limit" value={money.format(card.creditLimit)} />
        <Fact label="Available credit" value={money.format(card.availableCredit)} />
        <Fact label="Utilisation" value={percentage.format(card.utilizationPercent) + '%'} />
        <Fact label="Data through" value={date.format(new Date(card.dataThrough))} />
        <FeedbackNotice title="From your most recent imported statement" tone="info" compact />
      </> : <FeedbackNotice title="This card position couldn’t be matched" />}
    </BottomSheet> : null}
    {health && state.data ? <BottomSheet visible title="Credit health" purposeTone="info" onClose={() => setHealth(false)}
      footer={<ActionButton label="Done" onPress={() => setHealth(false)} />}>
      <CreditHealth value={state.data.overallUtilizationPercent} />
      <Fact label="Healthy" value="Below 30%" />
      <Fact label="Watch" value="30% to 50%" />
      <Fact label="High" value="Above 50%" />
      <FeedbackNotice title="Based on imported statements" message="These bands describe utilisation, not a credit score." tone="info" />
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
function CreditHealth({ value }: { value: number }) {
  const { colors } = useAppTheme();
  const band = creditHealthBand(value);
  const color = band === 'Healthy' ? colors.positive : band === 'High' ? colors.error : colors.informationText;
  return <Panel style={{ gap: spacing.sm }}>
    <Fact label="Credit health" value={band ?? 'Unavailable'} />
    <Text style={[typography.contentHeading, { color }]}>{percentage.format(value)}%</Text>
    <View accessible={false} style={{ backgroundColor: colors.border, height: 6, borderRadius: 4 }}>
      <View style={{ backgroundColor: color, height: 6, borderRadius: 4, width: `${Math.min(100, Math.max(0, value))}%` }} />
    </View>
  </Panel>;
}
