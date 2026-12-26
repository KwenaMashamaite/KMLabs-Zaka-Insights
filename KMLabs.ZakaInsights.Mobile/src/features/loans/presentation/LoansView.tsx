import { useCallback } from 'react';
import { Text, View } from 'react-native';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { typography } from '../../../theme/layoutTokens';
import type { LoansClient } from '../services/LoansClient';
import { daysUntil, financeDate, financeMoney as money, financePercent as percent, upcomingFinance } from '../viewmodels/carFinance';
import { LoanCreditCardsView, loanTabs, type LoansTab } from './LoanCreditCardsView';
import { CarFinancePanel } from './CarFinanceViews';
import { FinanceHero, FinanceMetric, FinanceLink, FinanceRing, FinanceSection, financeCardStyles as styles } from './FinanceCards';

export function LoansView({ client, onBack, onUploads, onFinanceUpload, onAgreement, onHistory }: {
  client: LoansClient; onBack?: () => void; onUploads: () => void; onFinanceUpload: () => void;
  onAgreement: (id: number) => void; onHistory: (id: number) => void;
}) {
  const { colors } = useAppTheme();
  const [tab, setTab] = useWorkspacePosition<LoansTab>('loansPanel', 'overview');
  const [selectedId, setSelectedId] = useWorkspacePosition<number | undefined>('financeAgreement', undefined);
  const load = useCallback(async (signal: AbortSignal) => {
    if (tab === 'car') return { accounts: await client.getCarFinance(signal), overview: undefined, credit: undefined };
    const [overview, credit, accounts] = await Promise.all([client.getOverview(signal), client.getCreditCards(signal), client.getCarFinance(signal)]);
    return { overview, credit, accounts };
  }, [client, tab]);
  const state = useLoadBoundary('loan-workspace-' + tab, load, tab !== 'cards');
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  if (tab === 'cards') return <LoanCreditCardsView client={client} onBack={onBack} onTab={setTab} />;
  const accounts = state.data?.accounts ?? [];
  const overview = state.data?.overview;
  const cards = state.data?.credit?.creditCards ?? [];
  const accountCount = accounts.length + cards.length;
  const categories = overview?.categories ?? [];
  const sorted = [...categories].sort((a, b) => b.amountOwed - a.amountOwed);
  const primary = sorted[0];
  const upcoming = upcomingFinance(accounts);
  const categoryColor = (category: string) => category === 'car-finance' ? colors.informationText : colors.feedback.success.border;
  return <Screen backdrop="home" header={<ScreenHeader title="Loans & credit"
    description={tab === 'car' ? 'Review your balance and instalments.' : 'See what you owe across your accounts.'} onBack={onBack} />} refreshControl={refreshControl}>
    <View style={styles.stack}>
      <PanelTabs<LoansTab> label="Loans views" value={tab} onChange={setTab} options={loanTabs} />
      <LoadBoundary state={state} loadingLabel={tab === 'car' ? 'Loading agreements' : 'Loading debt overview'} failureTitle="Couldn’t load loans and credit"
        empty={state.data !== undefined && (tab === 'car' ? accounts.length === 0 : accountCount === 0)}
        emptyTitle={tab === 'car' ? 'No car finance agreements' : 'No debt information yet'}
        emptyMessage={tab === 'car' ? 'Import a supported car finance statement to see your agreement and balances.' : 'Import a statement to see your debt position.'}
        emptyActionLabel={tab === 'car' ? 'Import a statement' : 'Go to Uploads'} onEmptyAction={tab === 'car' ? onFinanceUpload : onUploads} onRetry={refresh}>
        {tab === 'car' ? <CarFinancePanel accounts={accounts} selectedId={selectedId} onSelect={setSelectedId} onUploads={onFinanceUpload}
          onAgreement={onAgreement} onHistory={onHistory} /> : overview ? <View style={styles.stack}>
          <FinanceHero>
            <FinanceMetric label="Total owed" value={money(overview.totalDebt)} note={`Across ${accountCount} ${accountCount === 1 ? 'account' : 'accounts'}`}
              aside={<FinanceRing label="Debt composition" segments={sorted.map((row) => ({ fraction: row.percentage / 100, color: categoryColor(row.category) }))}>
                <AppArtwork name="wallet" size={40} />
              </FinanceRing>} />
            {primary ? <Text style={[typography.body, { color: colors.muted }]}>{primary.displayName} {primary.category === 'credit-cards' ? 'account' : 'accounts'} for {percent(primary.percentage)} of your debt.</Text>
              : <Text style={[typography.body, { color: colors.positive }]}>No outstanding debt in your reported balances.</Text>}
          </FinanceHero>
          <FinanceSection title="Debt breakdown" />
          <Panel>
            {accounts.length > 0 ? <FinanceLink title="Car finance" detail={accounts.length + (accounts.length === 1 ? ' agreement' : ' agreements')}
              amount={money(categories.find((r) => r.category === 'car-finance')?.amountOwed ?? 0)}
              caption={percent(categories.find((r) => r.category === 'car-finance')?.percentage ?? 0) + ' of debt'}
              color={categoryColor('car-finance')} artwork="carFinance" onPress={() => setTab('car')} /> : null}
            {cards.length > 0 ? <FinanceLink title="Credit cards" detail={cards.length + (cards.length === 1 ? ' card' : ' cards')}
              amount={money(categories.find((r) => r.category === 'credit-cards')?.amountOwed ?? 0)}
              caption={percent(categories.find((r) => r.category === 'credit-cards')?.percentage ?? 0) + ' of debt'}
              color={categoryColor('credit-cards')} artwork="creditCard" divided={accounts.length > 0} onPress={() => setTab('cards')} /> : null}
          </Panel>
          {upcoming.length ? <>
            <FinanceSection title="Coming up" />
            {upcoming.map((account) => {
              const s = account.latestStatement;
              const days = daysUntil(s.instalmentDueDate);
              return <Panel key={account.id} style={styles.stack}>
                <FinanceLink title={s.vehicleDescription} detail={'Due ' + financeDate(s.instalmentDueDate)} amount={money(s.instalmentDueAmount)}
                  artwork="calendar" onPress={() => { setSelectedId(account.id); setTab('car'); }} />
                <Text style={[typography.body, { color: colors.muted }]}>Your instalment is due {days === 0 ? 'today' : 'in ' + days + (days === 1 ? ' day' : ' days')}, according to the {financeDate(s.statementDate)} statement.</Text>
              </Panel>;
            })}
          </> : null}
          <Text style={[typography.body, { color: colors.muted }]}>Car finance includes outstanding capital. Credit cards include the amount owed on each card.</Text>
        </View> : null}
      </LoadBoundary>
    </View>
  </Screen>;
}
