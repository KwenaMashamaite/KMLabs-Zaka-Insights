import { useCallback } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { ChartTrack } from '../../../shared/charts/ChartTrack';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { Panel } from '../../../shared/components/Panel';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import type { CarFinanceAccount, CarFinanceStatement } from '../models/CarFinance';
import type { LoansClient } from '../services/LoansClient';
import { capitalProgress, daysUntil, financeAccountLabel, financeDate, financeHistory, financeMoney as money,
  financeMonth, financePercent as percent, financeProviderName, paymentBreakdown } from '../viewmodels/carFinance';
import { visibleCardSuffix } from '../viewmodels/loanCreditHealth';
import { FinanceFacts, FinanceHero, FinanceLink, FinanceMetric, FinancePair, FinanceSection, financeCardStyles as styles } from './FinanceCards';

type FinanceActions = { onUploads: () => void; onAgreement: (accountId: number) => void; onHistory: (accountId: number) => void };

export function CarFinancePanel({ accounts, selectedId, onSelect, onUploads, onAgreement, onHistory }: FinanceActions & {
  accounts: readonly CarFinanceAccount[]; selectedId?: number; onSelect: (id: number) => void;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const account = accounts.find((item) => item.id === selectedId) ?? accounts[0];
  if (!account) return null;
  const s = account.latestStatement;
  const progress = capitalProgress(s);
  const days = daysUntil(s.instalmentDueDate);
  const paidOff = s.outstandingCapital <= 0 && s.remainingInstalments === 0;
  return <View style={styles.stack}>
    {accounts.length > 1 ? <Panel style={{ gap: spacing.sm }}>
      <FinanceSection title="Your agreements" detail={String(accounts.length)} />
      {accounts.map((item) => <Pressable key={item.id} accessibilityRole="radio" accessibilityState={{ checked: item.id === account.id }}
        onPress={() => { recordInteraction(); onSelect(item.id); }} style={[styles.row, { paddingVertical: spacing.sm }]}>
        <AppArtwork name="vehicle" size={34} />
        <View style={styles.grow}><Text style={[typography.compactLabel, { color: colors.text }]}>{item.latestStatement.vehicleDescription}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{visibleCardSuffix(item.maskedAccountNumber)}</Text></View>
        <ControlIcon name={item.id === account.id ? 'check-circle' : 'chevron-right'} color={colors.informationText} />
      </Pressable>)}
    </Panel> : null}
    <Panel style={styles.row}>
      <AppArtwork name="vehicle" size={44} />
      <View style={styles.grow}>
        <Text style={[typography.contentHeading, { color: colors.text }]}>{s.vehicleDescription}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{financeProviderName(account.provider)} · {visibleCardSuffix(account.maskedAccountNumber)}</Text>
      </View>
    </Panel>
    <FinanceHero>
      <FinanceMetric label="Outstanding capital" value={money(s.outstandingCapital)} note={'As of ' + financeDate(s.statementDate)} artwork="vehicle" />
      {progress.percent !== undefined ? <>
        <View style={styles.row}>
          <Text style={[typography.compactLabel, styles.grow, { color: progress.amount >= 0 ? colors.positive : colors.error }]}>
            {money(Math.abs(progress.amount))} {progress.amount >= 0 ? 'repaid' : 'above original capital'}
          </Text>
          <Text style={[typography.compactLabel, { color: colors.text }]}>{percent(progress.percent)}</Text>
        </View>
        <ChartTrack percent={Math.max(0, Math.min(100, progress.percent))} color={colors.feedback.success.border} />
      </> : null}
      <FinanceFacts entries={[{ label: 'Original capital', value: money(s.originalCapital) }]} />
    </FinanceHero>
    <Panel style={styles.stack}>
      {paidOff ? <FinanceSection title="Paid off" detail={financeDate(s.statementDate)} /> : <>
        <View style={styles.row}>
          <AppArtwork name="calendar" size={38} />
          <View style={styles.grow}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{days >= 0 ? 'Next instalment' : 'Last reported instalment due'}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{financeDate(s.instalmentDueDate)}</Text>
          </View>
          <View style={{ flexShrink: 1, alignItems: 'flex-end' }}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{money(s.instalmentDueAmount)}</Text>
            {days >= 0 ? <Text style={[typography.caption, { color: colors.muted }]}>{days === 0 ? 'Today' : 'In ' + days + (days === 1 ? ' day' : ' days')}</Text> : null}
          </View>
        </View>
        <FinanceFacts entries={[{ label: s.arrearAmount > 0 ? 'Reported arrears' : 'No reported arrears', value: s.arrearAmount > 0 ? money(s.arrearAmount) : '',
          color: s.arrearAmount > 0 ? colors.error : colors.positive }, { label: 'Instalments left', value: String(s.remainingInstalments) }]} />
      </>}
    </Panel>
    <FinanceSection title="Your agreement" />
    <Panel>
      <FinanceLink title="Agreement details" detail="Term, balances and balloon payment" artwork="receipt" onPress={() => onAgreement(account.id)} />
      <FinanceLink title="Statement history" detail="Capital balances and statement activity" artwork="history" onPress={() => onHistory(account.id)} divided />
    </Panel>
    <ActionButton label="Import a statement" icon="upload" variant="secondary" onPress={onUploads} />
  </View>;
}

type DetailProps = { client: LoansClient; accountId: number; onBack: () => void };

export function CarFinanceAgreementView({ client, accountId, onBack }: DetailProps) {
  const { colors } = useAppTheme();
  const load = useCallback(async (signal: AbortSignal) => (await client.getCarFinance(signal)).find((a) => a.id === accountId) ?? null, [client, accountId]);
  const state = useLoadBoundary('finance-agreement-' + accountId, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const account = state.data;
  const s = account?.latestStatement;
  return <Screen backdrop="home" header={<ScreenHeader title="Agreement details" description={account ? financeAccountLabel(account) : 'Review your finance agreement.'} onBack={onBack} />} refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading agreement" failureTitle="Couldn’t load agreement" empty={state.data === null}
      emptyTitle="Agreement unavailable" emptyMessage="This agreement is no longer available." onRetry={refresh}>
      {account && s ? <View style={styles.stack}>
        <FinanceHero>
          <FinanceMetric label="Original capital" value={money(s.originalCapital)} note={financeDate(s.commencedOn) + ' – ' + financeDate(s.expiryDate)} artwork="vehicle" />
          <FinancePair left={{ label: s.frequency.toLowerCase() === 'monthly' ? 'Monthly instalment' : 'Regular instalment', value: money(s.instalmentAmount) }} right={{ label: 'Balloon payment', value: money(s.balloonResidual) }} />
        </FinanceHero>
        <FinanceSection title="Agreement" />
        <Panel><FinanceFacts entries={[
          { label: 'Provider', value: financeProviderName(account.provider) },
          ...(s.registrationNumber ? [{ label: 'Registration', value: s.registrationNumber }] : []),
          { label: 'Original term', value: s.originalTermMonths + ' months' },
          { label: 'Instalments left', value: String(s.remainingInstalments) },
          { label: 'Frequency', value: s.frequency },
        ]} /></Panel>
        <FinanceSection title="Balances" detail={financeDate(s.statementDate)} />
        <Panel><FinanceFacts entries={[
          { label: 'Outstanding capital', value: money(s.outstandingCapital) },
          { label: 'Contract balance', value: money(s.actualContractBalance) },
          { label: 'Paid in advance', value: money(s.advanceAmount) },
          { label: 'In arrears', value: money(s.arrearAmount) },
        ]} /></Panel>
        <Text style={[typography.body, { color: colors.muted }]}>Only outstanding capital counts towards total debt. The contract balance is shown separately as reported by the lender.</Text>
      </View> : null}
    </LoadBoundary>
  </Screen>;
}

export function CarFinanceHistoryView({ client, accountId, onBack, onStatement, onUploads }: DetailProps & {
  onStatement: (accountId: number, statementId: number) => void; onUploads: () => void;
}) {
  const { colors } = useAppTheme();
  const load = useCallback(async (signal: AbortSignal) => {
    const [accounts, statements] = await Promise.all([client.getCarFinance(signal), client.getCarFinanceStatements(accountId, signal)]);
    return { account: accounts.find((a) => a.id === accountId), statements };
  }, [client, accountId]);
  const state = useLoadBoundary('finance-history-' + accountId, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const account = state.data?.account;
  const statements = state.data?.statements ?? [];
  const chronological = financeHistory(statements);
  const first = chronological[0];
  const last = chronological.at(-1);
  const change = first && last && chronological.length > 1 ? first.outstandingCapital - last.outstandingCapital : undefined;
  const years = [...new Set(statements.map((s) => s.periodEnd.slice(0, 4)))];
  return <Screen backdrop="home" header={<ScreenHeader title="Statement history" description={account ? financeAccountLabel(account) : 'Review reported capital over time.'} onBack={onBack} />} refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading finance statements" failureTitle="Couldn’t load statement history"
      empty={!statements.length} emptyTitle="No statements" emptyMessage="Import a car finance statement to see its history."
      emptyActionLabel="Import a statement" onEmptyAction={onUploads} onRetry={refresh}>
      <View style={styles.stack}>
        <Panel style={styles.stack}>
          <FinanceSection title="Outstanding capital" />
          {change !== undefined && first ? <Text style={[typography.body, { color: change >= 0 ? colors.positive : colors.error }]}>
            {change === 0 ? 'Unchanged' : (change > 0 ? 'Down ' : 'Up ') + money(Math.abs(change))} since {financeMonth(first.periodEnd, true)}.
          </Text> : <Text style={[typography.caption, { color: colors.muted }]}>Import another statement to compare balances.</Text>}
          <CartesianChart points={chronological.map((s) => ({ key: String(s.id), label: financeMonth(s.periodEnd).slice(0, 3) + (years.length > 1 ? ' ' + s.periodEnd.slice(0, 4) : ''),
            detailLabel: financeDate(s.periodEnd), values: [s.outstandingCapital] }))}
            series={[{ label: 'Outstanding capital', color: colors.feedback.success.border, kind: chronological.length > 1 ? 'line' : 'bar' }]}
            formatValue={money} unitLabel="Capital (ZAR)" valueLabel="Statement values" />
          {last && chronological.length > 1 ? <Text style={[typography.body, { color: colors.muted }]}>
            {financeMonth(last.periodEnd)}: {money(Math.abs(last.openingBalance - last.outstandingCapital))} {last.openingBalance >= last.outstandingCapital ? 'lower' : 'higher'} during the statement period.
          </Text> : null}
        </Panel>
        {years.map((year) => {
          const rows = statements.filter((s) => s.periodEnd.startsWith(year));
          return <View key={year} style={styles.stack}>
            <FinanceSection title={year} detail={rows.length + (rows.length === 1 ? ' statement' : ' statements')} />
            <Panel>{rows.map((s, i) => <FinanceLink key={s.id} title={financeMonth(s.periodEnd)} detail={financeDate(s.periodStart) + ' – ' + financeDate(s.periodEnd)}
              amount={money(s.outstandingCapital)} caption="Closing capital" artwork="documents" divided={i > 0}
              onPress={() => onStatement(accountId, s.id)} />)}</Panel>
          </View>;
        })}
        <ActionButton label="Import a statement" icon="upload" variant="secondary" onPress={onUploads} />
      </View>
    </LoadBoundary>
  </Screen>;
}

export function CarFinanceStatementView({ client, accountId, statementId, onBack, onPdf }: DetailProps & {
  statementId: number; onPdf: (documentId: number) => void;
}) {
  const { colors } = useAppTheme();
  const [tab, setTab] = useWorkspacePosition<'summary' | 'transactions'>('financeStatementPanel', 'summary');
  const load = useCallback(async (signal: AbortSignal) => {
    const [accounts, statements] = await Promise.all([client.getCarFinance(signal), client.getCarFinanceStatements(accountId, signal)]);
    return { account: accounts.find((a) => a.id === accountId), statement: statements.find((s) => s.id === statementId) };
  }, [client, accountId, statementId]);
  const state = useLoadBoundary('finance-statement-' + statementId, load);
  const loadTransactions = useCallback((signal: AbortSignal) => client.getCarFinanceTransactions(statementId, signal), [client, statementId]);
  const activity = useLoadBoundary('finance-activity-' + statementId, loadTransactions, tab === 'transactions');
  const refresh = () => { void state.refresh(); if (tab === 'transactions') void activity.refresh(); };
  const refreshControl = useLoadRefreshControl(tab === 'transactions' && activity.activity === 'refresh' ? activity.activity : state.activity, refresh);
  const s = state.data?.statement;
  const account = state.data?.account;
  return <Screen backdrop="home" header={<ScreenHeader title={s ? financeMonth(s.periodEnd, true) : 'Car finance statement'}
    description={account ? financeAccountLabel(account) : 'Review your statement.'} onBack={onBack}
    subtitle={s ? financeDate(s.periodStart) + ' – ' + financeDate(s.periodEnd) : undefined} />} refreshControl={refreshControl}>
    <LoadBoundary state={state} loadingLabel="Loading statement" failureTitle="Couldn’t load statement" empty={!s}
      emptyTitle="Statement unavailable" emptyMessage="This statement is no longer available." onRetry={refresh}>
      {s ? <View style={styles.stack}>
        <PanelTabs level="nested" label="Statement views" value={tab} onChange={setTab}
          options={[{ value: 'summary', label: 'Summary' }, { value: 'transactions', label: 'Transactions' }]} />
        {tab === 'summary' ? <StatementSummary statement={s} onPdf={onPdf} /> : <View style={styles.stack}>
          <FinanceHero><FinanceMetric label="Opening capital" value={money(s.openingBalance)} note={financeDate(s.periodStart)} /></FinanceHero>
          <FinanceSection title="Statement activity" detail={activity.data ? activity.data.length + (activity.data.length === 1 ? ' entry' : ' entries') : undefined} />
          <LoadBoundary state={activity} loadingLabel="Loading activity" failureTitle="Couldn’t load activity" empty={activity.data?.length === 0}
            emptyTitle="No statement activity" emptyMessage="There are no transactions reported in this statement." onRetry={() => { void activity.refresh(); }}>
            <Panel>{activity.data?.map((row, index) => <View key={row.id} style={[styles.row, { paddingVertical: spacing.md },
              index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
              <Text style={[typography.contentHeading, { color: row.isCredit ? colors.positive : colors.error }]}>{row.isCredit ? '↙' : '↗'}</Text>
              <View style={styles.grow}><Text style={[typography.compactLabel, { color: colors.text }]}>{row.description}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{financeDate(row.date)}</Text></View>
              <View style={{ flexShrink: 1, maxWidth: '48%', alignItems: 'flex-end' }}>
                <Text style={[typography.contentHeading, { color: row.isCredit ? colors.positive : colors.error }]}>{row.amount === 0 ? '' : row.isCredit ? '−' : '+'}{money(row.amount)}</Text>
                <Text style={[typography.caption, { color: colors.muted, textAlign: 'right' }]}>Balance {money(row.balance)}</Text>
              </View>
            </View>)}</Panel>
          </LoadBoundary>
          <Panel><FinancePair left={{ label: 'Closing capital', value: money(s.outstandingCapital) }} right={{
            label: s.openingBalance >= s.outstandingCapital ? 'Capital repaid' : 'Capital increase',
            value: money(Math.abs(s.openingBalance - s.outstandingCapital)) }} /></Panel>
          <Text style={[typography.body, { color: colors.muted }]}>Payments reduce your balance. Interest and fees increase it.</Text>
        </View>}
      </View> : null}
    </LoadBoundary>
  </Screen>;
}

function StatementSummary({ statement: s, onPdf }: { statement: CarFinanceStatement; onPdf: (documentId: number) => void }) {
  const { colors } = useAppTheme();
  const payment = paymentBreakdown(s);
  const segments = [
    { label: 'Capital repaid', value: payment.capital, color: colors.feedback.success.border },
    { label: 'Interest', value: s.interest, color: colors.informationText },
    { label: 'Fees', value: s.fees, color: colors.quiet },
  ];
  return <View style={styles.stack}>
    <FinanceHero>
      <FinanceMetric label="Closing capital" value={money(s.outstandingCapital)}
        note={money(Math.abs(payment.capital)) + (payment.capital >= 0 ? ' lower this period' : ' higher this period')}
        color={payment.capital >= 0 ? colors.positive : colors.error} />
      <FinancePair left={{ label: 'Opening capital', value: money(s.openingBalance) }} right={{ label: 'Payments received', value: money(s.paymentsReceived) }} />
    </FinanceHero>
    <FinanceSection title="Where your payment went" />
    <Panel style={{ gap: spacing.sm }}>
      <FinanceSection title="Payment received" detail={money(s.paymentsReceived)} />
      {payment.reconciled ? <View accessible accessibilityLabel="Payment allocation" style={[styles.row, { height: 10, gap: 3 }]}>
        {segments.filter(({ value }) => value > 0).map(({ label, value, color }) => <View key={label}
          style={{ flex: value / s.paymentsReceived, height: 10, borderRadius: 4, backgroundColor: color }} />)}
      </View> : null}
      <FinanceFacts entries={[{ label: payment.capital >= 0 ? 'Capital repaid' : 'Capital increase', value: money(Math.abs(payment.capital)) },
        { label: 'Interest', value: money(s.interest) }, { label: 'Fees', value: money(s.fees) }]} />
      <Text style={[typography.body, { color: colors.muted }]}>{payment.percent !== undefined
        ? percent(payment.percent) + ' of your payment reduced your outstanding capital.'
        : 'These are reported statement amounts. A payment allocation cannot be reconciled from this statement.'}</Text>
    </Panel>
    <FinanceSection title="Payment due" detail={financeDate(s.instalmentDueDate)} />
    <Panel><FinanceFacts entries={[{ label: 'Instalment', value: money(s.instalmentDueAmount) }, { label: 'Arrears', value: money(s.arrearAmount) },
      { label: 'Total due', value: money(s.amountDue) }]} /></Panel>
    {s.documentId != null ? <ActionButton label="View statement PDF" icon="receipt" variant="secondary" onPress={() => onPdf(s.documentId!)} /> : null}
  </View>;
}
