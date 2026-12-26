import { useCallback, useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { ActionButton } from '../../../shared/components/ActionButton';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { TransactionPeriodSheet } from '../../transactions/presentation/components/TransactionPeriodSheet';
import { TransactionCategoryArtwork } from '../../transactions/presentation/components/TransactionCategoryBadge';
import { useCategoryIconPreferences } from '../../transactions/presentation/CategoryIconPreferences';
import { formatMoney, formatTransactionPeriod } from '../../transactions/viewmodels/transactionFormatting';
import type { TransactionFilterState } from '../../transactions/models/TransactionFilterState';
import type { InsightCategory, InsightFinding, InsightFlow, InsightPeriod, InsightSnapshot, InsightView } from '../models/FinancialInsights';
import type { InsightsOverviewClient } from '../services/InsightsOverviewClient';

export interface InsightRoute { view: InsightView; category?: string; flow?: InsightFlow }
export interface InsightTransactionRoute { category?: string; flow?: InsightFlow; merchant?: string; previous?: boolean }

interface Props {
  client: InsightsOverviewClient;
  scope: TransactionFilterState;
  route?: InsightRoute;
  onBack?: () => void;
  onPeriod: (scope: TransactionFilterState) => void;
  onFilters: (scope: TransactionFilterState) => void;
  onOpen: (route: InsightRoute) => void;
  onOpenTransactions: (route: InsightTransactionRoute, period: InsightPeriod) => void;
  onFinding: (finding: InsightFinding) => void;
  onOpenUploads: () => void;
  onOpenAccounts: () => void;
  onOpenBudgets: () => void;
  onOpenCategorySettings: () => void;
  onOpenSavings: () => void;
  onOpenLoans: () => void;
}

const money = (value?: number | null) => value == null || !Number.isFinite(value) ? 'Unavailable' : formatMoney(value);
const signed = (value: number) => (value > 0 ? '+' : value < 0 ? '−' : '') + money(Math.abs(value));
const label = (name: string) => name.trim() || 'Uncategorised';
const fmt = (date: string) => new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(date));
const periodLabel = (period: InsightPeriod) => fmt(period.from) + ' – ' + fmt(period.to);
const rangeLabel = (data: InsightSnapshot) => periodLabel(data.period) + ' vs ' + periodLabel(data.comparison);
const flowLabel = (flow: InsightFlow) => flow === 'moneyIn' ? 'Money in' : flow === 'fees' ? 'Fees' : 'Money out';

export function InsightsOverviewView(props: Props) {
  const { client, scope, route, onBack, onFilters, onPeriod, onOpenUploads } = props;
  const view = route?.view ?? 'overview';
  const [periodOpen, setPeriodOpen] = useState(false);
  const [showAll, setShowAll] = useState(false);
  const [selectedFlow, setSelectedFlow] = useWorkspacePosition<InsightFlow>('insightsFlow', route?.flow ?? 'moneyOut');
  const load = useCallback((signal: AbortSignal, previous?: InsightSnapshot) => client.load(signal, scope, !!previous), [client, scope]);
  const state = useLoadBoundary('personalised-insights:' + JSON.stringify(scope), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const data = state.data;
  const title = view === 'overview' ? 'Insights' : view === 'spending' ? 'Spending changes' : view === 'income' ? 'Income changes' :
    view === 'categories' ? 'Categories' : view === 'position' ? 'Net position' : label(route?.category ?? '');
  const description = view === 'overview' ? 'See what changed and where your money went.' :
    view === 'position' ? 'See how your balances compare with your debt.' :
    view === 'categories' ? 'See what drove your income, spending and fees.' :
    view === 'category' ? 'Understand how activity in this category changed.' : 'Compare equivalent periods and see what made the difference.';
  const hasAny = !!data && (data.accountCount > 0 || data.position.cash != null || data.findings.length > 0);
  return <Screen backdrop="home" edges={['top', 'left', 'right']}
    header={<ScreenHeader title={title} description={description} onBack={onBack}
      titleLeading={view === 'category' ? <CategoryIcon name={route?.category ?? ''} size={44} /> : undefined} />}
    refreshControl={refreshControl}>
    {(view === 'overview' || view === 'categories') ? <View style={styles.row}>
      <ActionButton label={data ? periodLabel(data.period) : formatTransactionPeriod(scope, true)} icon="calendar"
        trailingIcon="chevron-down" variant="secondary" style={styles.grow} onPress={() => setPeriodOpen(true)} />
      <ActionButton label="Filters" icon="filter" variant="secondary" onPress={() => onFilters(scope)} />
    </View> : null}
    <LoadBoundary state={state} loadingLabel="Reviewing your finances" failureTitle="Couldn’t load financial insights"
      empty={!!data && !hasAny} emptyTitle="No financial data yet" emptyMessage="Import statements to start receiving insights."
      emptyActionLabel="Open Uploads" onEmptyAction={onOpenUploads} onRetry={refresh}>
      {data ? <View style={styles.stack}>
        {view === 'overview' ? <Overview data={data} showAll={showAll} setShowAll={setShowAll} {...props} /> :
          view === 'spending' || view === 'income' ? <Changes data={data} flow={view === 'income' ? 'moneyIn' : 'moneyOut'} {...props} /> :
          view === 'categories' ? <Categories data={data} flow={selectedFlow} onFlow={setSelectedFlow} {...props} /> :
          view === 'category' ? <CategoryDetail data={data} category={route?.category ?? ''} flow={route?.flow ?? 'moneyOut'} {...props} /> :
          <Position data={data} {...props} />}
      </View> : null}
    </LoadBoundary>
    {periodOpen ? <TransactionPeriodSheet filter={scope} months={[...new Set([scope.month, ...(data?.availableMonths ?? [])])]}
      onClose={() => setPeriodOpen(false)} onConfirm={(filter) => { setPeriodOpen(false); onPeriod(filter); }} /> : null}
  </Screen>;
}

function Copy({ children, heading = false, tone }: { children: ReactNode; heading?: boolean; tone?: 'positive' | 'risk' | 'neutral' }) {
  const { colors } = useAppTheme();
  const color = tone === 'positive' ? colors.feedback.success.foreground : tone === 'risk' ? colors.error : heading ? colors.text : colors.muted;
  return <Text style={[heading ? typography.contentHeading : typography.body, { color, flexShrink: 1 }]}>{children}</Text>;
}

function CategoryIcon({ name, size = 36 }: { name: string; size?: number }) {
  const { iconFor } = useCategoryIconPreferences();
  return <TransactionCategoryArtwork category={label(name)} icon={iconFor(name) ?? undefined} size={size} />;
}

function Section({ title, detail }: { title: string; detail?: string }) {
  const { colors } = useAppTheme();
  return <View style={styles.row}><Text accessibilityRole="header" style={[typography.contentHeading, styles.grow, { color: colors.text }]}>{title}</Text>
    {detail ? <Text style={[typography.caption, { color: colors.muted, flexShrink: 1, textAlign: 'right' }]}>{detail}</Text> : null}</View>;
}

function Link({ title, onPress }: { title: string; onPress: () => void }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Pressable accessibilityRole="button" onPress={() => { interact(); onPress(); }} style={styles.link}>
    <Text style={[typography.compactLabel, { color: colors.informationText, flexShrink: 1 }]}>{title}</Text>
    <ControlIcon name="chevron-right" color={colors.informationText} size={16} />
  </Pressable>;
}

function Divider() {
  const { colors } = useAppTheme();
  return <View style={{ height: StyleSheet.hairlineWidth, backgroundColor: colors.softBorder }} />;
}

function Fact({ name, amount }: { name: string; amount?: number | null }) {
  const { colors } = useAppTheme();
  return <View style={styles.grow}><Copy>{name}</Copy>
    <Text style={[typography.contentHeading, { color: colors.text, fontVariant: ['tabular-nums'] }]}>{money(amount)}</Text></View>;
}

function Ring({ percent, caption, positive }: { percent: number; caption: string; positive?: boolean }) {
  const { colors } = useAppTheme();
  const circumference = 2 * Math.PI * 41;
  const color = positive ? colors.feedback.success.foreground : colors.informationText;
  return <View accessible accessibilityLabel={Math.round(percent) + '% ' + caption} style={styles.ring}>
    <Svg width={100} height={100} viewBox="0 0 100 100">
      <Circle cx={50} cy={50} r={41} stroke={colors.offset} strokeWidth={9} fill="none" />
      <Circle cx={50} cy={50} r={41} stroke={color} strokeWidth={9} fill="none" strokeLinecap="round"
        strokeDasharray={circumference} strokeDashoffset={circumference * (1 - Math.max(0, Math.min(1, percent / 100)))}
        rotation={-90} origin="50,50" />
    </Svg>
    <View style={styles.ringText}><Text style={[typography.contentHeading, { color: colors.text }]}>{Math.round(percent)}%</Text>
      <Text style={[typography.caption, { color: colors.muted }]}>{caption}</Text></View>
  </View>;
}

function PeriodNote({ data, comparison = false }: { data: InsightSnapshot; comparison?: boolean }) {
  const { colors } = useAppTheme();
  return <View style={styles.row}><AppArtwork name="calendar" size={22} />
    <Text style={[typography.compactLabel, styles.grow, { color: colors.informationText }]}>{comparison ? rangeLabel(data) : periodLabel(data.period)}</Text>
  </View>;
}

function Incomplete({ comparison = false }: { comparison?: boolean }) {
  return <Panel style={styles.stack}>
    <Copy heading>{comparison ? 'Not enough comparable information' : 'Some statement data is missing'}</Copy>
    <Copy>{comparison ? 'Both equivalent periods need complete statement coverage before a change can be calculated.' :
      'These are recorded amounts, not a conclusion about your full income or spending. Import missing statements for a complete view.'}</Copy>
  </Panel>;
}

function Overview({ data, scope, showAll, setShowAll, onOpen, onFinding, onOpenTransactions, onOpenUploads, onOpenBudgets, onOpenSavings }: Props & {
  data: InsightSnapshot; showAll: boolean; setShowAll: (show: boolean) => void;
}) {
  const { colors } = useAppTheme();
  const movement = data.movement;
  const tone = data.period.complete && movement ? movement.net < 0 ? 'risk' : movement.net > 0 ? 'positive' : 'neutral' : 'neutral';
  const fill = tone === 'risk' ? colors.feedback.error : tone === 'positive' ? colors.feedback.success : colors.feedback.info;
  const findings = data.findings.filter(item => item.type !== 'net-position');
  const spotlight = findings[0];
  const additional = findings.slice(1);
  const filteredActivity = Boolean(scope.category || scope.description || scope.flow || scope.minimumAmount || scope.maximumAmount ||
    scope.minimumMoneyIn || scope.maximumMoneyIn || scope.minimumMoneyOut || scope.maximumMoneyOut || scope.minimumFee ||
    scope.maximumFee || scope.minimumBalance || scope.maximumBalance);
  return <>
    {movement ? <Panel style={[styles.stack, { backgroundColor: fill.surface, borderColor: fill.border }]}>
      <View style={styles.row}>
        <View style={[styles.grow, styles.stackSmall]}>
          <Copy heading>{data.period.complete ? movement.net > 0 ? 'Income exceeded spending by' :
            movement.net < 0 ? 'Spending exceeded income by' : 'Income and spending are balanced' : 'Recorded net movement'}</Copy>
          <Text style={[typography.display, { color: tone === 'neutral' ? colors.text : fill.foreground }]}>{money(Math.abs(movement.net))}{!data.period.complete && movement.net < 0 ? ' out' : ''}</Text>
          <Copy>{filteredActivity ? 'Filtered activity · ' : ''}{data.allAccounts ? 'Across all accounts' : data.accountCount + ' selected accounts'}</Copy>
        </View>
        {data.period.complete && movement.percentSpent != null && movement.net >= 0 ? <Ring percent={movement.percentSpent} caption="spent" positive /> :
          <AppArtwork name="wallet" size={76} />}
      </View>
      <Divider />
      <View style={styles.row}><Fact name="Money in" amount={movement.income} /><Fact name="Money out · incl. fees" amount={movement.spending} /></View>
      {data.period.complete && movement.percentSpent != null && movement.net < 0 ? <Copy>{Math.round(movement.percentSpent)}% of income spent</Copy> : null}
      <Divider />
      <View style={styles.wrapping}><Link title="View categories" onPress={() => onOpen({ view: 'categories' })} />
        <Link title="Transactions" onPress={() => onOpenTransactions({}, data.period)} /></View>
    </Panel> : <EmptyState icon="chart" title="No recorded movement for this period" message="Choose another period or import a statement."
      actionLabel="Open Uploads" onAction={onOpenUploads} />}
    {!data.period.complete ? <Incomplete /> : null}
    {spotlight ? <>
      <Panel style={[styles.stack, { backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }]}>
        <View style={styles.row}>
          {spotlight.categoryName ? <CategoryIcon name={spotlight.categoryName} size={42} /> : <AppArtwork name={spotlight.destination === 'budget' ? 'budgets' : spotlight.destination === 'savings' ? 'savings' : spotlight.destination === 'loans' ? 'loans' : 'wallet'} size={42} />}
          <View style={[styles.grow, styles.stackSmall]}><Text style={[typography.caption, { color: colors.informationText }]}>{periodLabel(spotlight.period)}{spotlight.isProjection ? ' · Estimate' : ''}</Text>
            <Copy heading>{spotlight.type === 'cash-shortfall' ? 'Why the shortfall?' : spotlight.title}</Copy></View>
        </View>
        <Copy>{spotlight.explanation}</Copy>
        <Link title={spotlight.destination === 'spending' ? 'Compare spending' : spotlight.destination === 'income' ? 'Compare income' : 'View details'} onPress={() => onFinding(spotlight)} />
      </Panel>
      {additional.length ? <><Section title="More insights" detail={additional.length + ' findings'} />
        {additional.slice(0, showAll ? additional.length : 4).map(item => <FindingCard key={item.type + ':' + (item.itemId ?? item.categoryName ?? '')} item={item} onPress={() => onFinding(item)} />)}
        {additional.length > 4 ? <Link title={showAll ? 'Show fewer insights' : 'View all insights'} onPress={() => setShowAll(!showAll)} /> : null}
      </> : null}
    </> : <Panel style={styles.stack}><Copy heading>{data.previousMovement ? 'No significant changes detected' : 'More history will reveal changes'}</Copy>
      <Copy>{data.previousMovement ? 'No material risk or improvement was identified in the available comparison.' : 'Import the equivalent previous period to compare your recorded spending and income.'}</Copy></Panel>}
    <View style={styles.wrapping}><Link title="Spending changes" onPress={() => onOpen({ view: 'spending' })} />
      <Link title="Income changes" onPress={() => onOpen({ view: 'income' })} />
      <Link title="Bank fees" onPress={() => onOpen({ view: 'categories', flow: 'fees' })} /></View>
    <Section title="Where you stand" detail="Latest · all accounts" />
    <Panel style={styles.stack}>
      <View style={styles.row}><View style={styles.grow}><Copy heading>{data.position.net == null ? 'Net position unavailable' :
        data.position.net < 0 ? 'Recorded debt exceeds cash and savings by' : 'Cash and savings exceed recorded debt by'}</Copy>
        <Text style={[typography.display, { color: data.position.net == null ? colors.muted : data.position.net < 0 ? colors.informationText : colors.feedback.success.foreground }]}>{money(data.position.net == null ? null : Math.abs(data.position.net))}</Text></View>
        <AppArtwork name="wallet" size={58} /></View>
      <Divider />
      <View style={styles.row}><Fact name="Cash and savings" amount={data.position.cash == null || data.position.savings == null ? null : data.position.cash + data.position.savings} /><Fact name="Recorded debt" amount={data.position.debt} /></View>
      <Link title="View balances and debt" onPress={() => onOpen({ view: 'position' })} />
    </Panel>
    <View style={styles.wrapping}><Link title="View budgets" onPress={onOpenBudgets} /><Link title="Savings goals" onPress={onOpenSavings} /></View>
  </>;
}

function FindingCard({ item, onPress }: { item: InsightFinding; onPress: () => void }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Pressable accessibilityRole="button" onPress={() => { interact(); onPress(); }}>
    <Panel style={styles.row}>
      {item.categoryName ? <CategoryIcon name={item.categoryName} /> : <AppArtwork name={item.destination === 'savings' ? 'savings' : item.destination === 'budget' ? 'budgets' :
        item.destination === 'loans' ? 'loans' : item.destination === 'fees' ? 'bankFees' : 'wallet'} size={40} />}
      <View style={[styles.grow, styles.stackSmall]}>
        <Text style={[typography.caption, { color: colors.informationText }]}>{item.category} · {periodLabel(item.period)}{item.isProjection ? ' · Estimate' : ''}</Text>
        <Copy heading tone={item.sentiment}>{item.title}</Copy><Copy>{item.explanation}</Copy>
      </View><ControlIcon name="chevron-right" color={colors.muted} size={16} />
    </Panel>
  </Pressable>;
}

function Bar({ value, max, color }: { value: number; max: number; color: string }) {
  const { colors } = useAppTheme();
  const width = Math.min(100, max > 0 ? Math.abs(value) / max * 100 : 0);
  return <View style={[styles.bar, { backgroundColor: colors.trendFill }]}><View style={[styles.bar, { width: `${width}%` as `${number}%`, backgroundColor: color }]} /></View>;
}

function CompareBar({ name, value, max, current = false }: { name: string; value: number; max: number; current?: boolean }) {
  const { colors } = useAppTheme();
  return <View style={styles.row}><Copy>{name}</Copy><View style={styles.grow}><Bar value={value} max={max} color={current ? colors.informationText : colors.muted} /></View>
    <Text style={[typography.compactLabel, { color: colors.text }]}>{money(value)}</Text></View>;
}

function CategoryRow({ row, max, change = false, onPress }: { row: InsightCategory; max: number; change?: boolean; onPress: () => void }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const delta = row.change ?? 0;
  const positive = row.flow === 'moneyIn' ? delta > 0 : delta < 0;
  return <Pressable accessibilityRole="button" onPress={() => { interact(); onPress(); }} style={styles.row}>
    <CategoryIcon name={row.name} />
    <View style={[styles.grow, styles.stackSmall]}><Copy heading>{label(row.name)}</Copy>
      {change ? <Copy>{money(row.previous)} → {money(row.current)}</Copy> : <Bar value={row.current} max={max} color={colors.informationText} />}</View>
    <Text style={[typography.compactLabel, { color: change ? positive ? colors.feedback.success.foreground : colors.error : colors.text, textAlign: 'right' }]}>{change ? signed(delta) : money(row.current)}</Text>
    <ControlIcon name="chevron-right" color={colors.muted} size={16} />
  </Pressable>;
}

function Rows({ rows, change, onOpen }: { rows: InsightCategory[]; change?: boolean; onOpen: Props['onOpen'] }) {
  const max = Math.max(0, ...rows.map(row => Math.abs(row.current)));
  return <Panel style={styles.stack}>{rows.map((row, index) => <View key={row.flow + ':' + row.name} style={styles.stack}>
    {index > 0 ? <Divider /> : null}<CategoryRow row={row} max={max} change={change} onPress={() => onOpen({ view: 'category', category: row.name, flow: row.flow })} />
  </View>)}</Panel>;
}

function Changes({ data, flow, onOpen }: Props & { data: InsightSnapshot; flow: 'moneyIn' | 'moneyOut' }) {
  const { colors } = useAppTheme();
  const income = flow === 'moneyIn';
  const amount = income ? data.movement?.income : data.movement?.spending;
  const previous = income ? data.previousMovement?.income : data.previousMovement?.spending;
  const delta = amount != null && previous != null ? amount - previous : null;
  const rows = data.categories.filter(row => row.flow === flow && row.change != null);
  const increases = rows.filter(row => row.change! > 0).sort((a, b) => b.change! - a.change!);
  const decreases = rows.filter(row => row.change! < 0).sort((a, b) => a.change! - b.change!);
  const max = Math.max(Math.abs(amount ?? 0), Math.abs(previous ?? 0));
  const feeChange = !income && data.movement && data.previousMovement ? data.movement.fees - data.previousMovement.fees : 0;
  return <>
    <PeriodNote data={data} comparison />
    {delta == null ? <Incomplete comparison /> : <>
      <Panel style={[styles.stack, { backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }]}>
        <Copy heading>{delta === 0 ? (income ? 'Income stayed the same' : 'Spending stayed the same') :
          (income ? 'You received ' : 'You spent ') + money(Math.abs(delta)) + (delta > 0 ? ' more' : ' less')}</Copy>
        {previous != null && amount != null ? <><CompareBar name="Selected" value={amount} max={max} current /><CompareBar name="Previous" value={previous} max={max} /></> : null}
        <Copy>{income ? 'Reported income' : 'Spending includes bank fees'}. Net movement was {signed(data.previousMovement!.net)} previously and {signed(data.movement!.net)} in the selected period.</Copy>
      </Panel>
      <Section title="What went up?" detail={increases.length + ' categories'} />
      {increases.length ? <Rows rows={increases} change onOpen={onOpen} /> : <EmptyState icon="category" compact title="No category increases" />}
      <Section title="What went down?" detail={decreases.length + ' categories'} />
      {decreases.length ? <Rows rows={decreases} change onOpen={onOpen} /> : <EmptyState icon="category" compact title="No category decreases" />}
      {feeChange !== 0 ? <Panel style={styles.stack}><Copy>Separate bank fees changed by {signed(feeChange)}.</Copy><Link title="View fee categories" onPress={() => onOpen({ view: 'categories', flow: 'fees' })} /></Panel> : null}
      {increases.length > 0 && decreases.length > 0 ? <Copy>Decreases of {money(-decreases.reduce((sum, row) => sum + row.change!, 0))} offset increases of {money(increases.reduce((sum, row) => sum + row.change!, 0))} across categories.</Copy> : null}
    </>}
    <Link title="View all categories" onPress={() => onOpen({ view: 'categories', flow })} />
  </>;
}

function Categories({ data, flow, onFlow, onOpen }: Props & { data: InsightSnapshot; flow: InsightFlow; onFlow: (flow: InsightFlow) => void }) {
  const { colors } = useAppTheme();
  const rows = data.categories.filter(row => row.flow === flow && row.current !== 0).sort((a, b) => Math.abs(b.current) - Math.abs(a.current));
  const total = rows.reduce((sum, row) => sum + row.current, 0);
  const top = rows.slice(0, 2).filter(row => row.current > 0);
  const topAmount = top.reduce((sum, row) => sum + row.current, 0);
  const percent = total > 0 && topAmount <= total ? topAmount / total * 100 : null;
  return <>
    <PanelTabs<InsightFlow> label="Money flow" level="nested" options={[
      { value: 'moneyOut', label: 'Money out' }, { value: 'moneyIn', label: 'Money in' }, { value: 'fees', label: 'Fees' }]} value={flow} onChange={onFlow} />
    {!data.period.complete ? <Copy>Based on imported records only; some statement data is missing.</Copy> : null}
    {top.length && percent != null ? <Panel style={[styles.row, { backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }]}>
      <View style={[styles.grow, styles.stackSmall]}><Copy heading>{top.map(row => label(row.name)).join(' and ')} {flow === 'moneyIn' ? 'contributed the most' : 'cost the most'}</Copy>
        <Copy>{money(topAmount)} of {money(total)} in {flowLabel(flow).toLowerCase()}{flow === 'moneyOut' ? ' (fees shown separately)' : ''}.</Copy></View><Ring percent={percent} caption="of total" />
    </Panel> : null}
    <Section title={flow === 'moneyOut' ? 'Where your money went' : flow === 'moneyIn' ? 'Where your money came from' : 'Where your fees went'} detail={rows.length + ' categories'} />
    {rows.length ? <Rows rows={rows} onOpen={onOpen} /> : <EmptyState icon="category" compact title="No recorded activity for this flow" />}
    {flow === 'moneyOut' ? <Copy>Bank fees are shown separately; the Insights overview includes both in spending.</Copy> : null}
  </>;
}

function CategoryDetail({ data, category, flow, onOpenTransactions, onOpenCategorySettings }: Props & { data: InsightSnapshot; category: string; flow: InsightFlow }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const row = data.categories.find(item => item.name === category && item.flow === flow);
  if (!row) return <EmptyState icon="category" title="No activity in this category" compact />;
  const delta = row.change;
  const max = Math.max(0, ...row.merchants.map(item => Math.abs(item.amount)));
  return <>
    <PeriodNote data={data} comparison={delta != null} />
    <Panel style={[styles.stack, { backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }]}>
      <Copy heading>{delta == null ? 'Recorded ' + flowLabel(flow).toLowerCase() : delta === 0 ? 'No change in this category' :
        money(Math.abs(delta)) + (delta > 0 ? ' increase' : ' decrease') + ' in ' + flowLabel(flow).toLowerCase()}</Copy>
      <Copy>{row.explanation}</Copy><Divider /><View style={styles.row}><Fact name="Selected period" amount={row.current} /><Fact name="Previous period" amount={row.previous} /></View>
    </Panel>
    {row.frequencyImpact != null && row.averageImpact != null ? <>
      <Section title="What made the difference?" />
      <Panel style={styles.stack}><View style={styles.row}><Copy>Change in payment frequency</Copy><Text style={[typography.compactLabel, styles.grow, { color: colors.text, textAlign: 'right' }]}>{signed(row.frequencyImpact)}</Text></View>
        <Divider /><View style={styles.row}><Copy>Change in average payment</Copy><Text style={[typography.compactLabel, styles.grow, { color: colors.text, textAlign: 'right' }]}>{signed(row.averageImpact)}</Text></View></Panel>
      <Copy>Frequency is measured at the previous average; the remaining difference reflects the change in average value.</Copy>
    </> : null}
    {row.merchants.some(item => item.count > 0) ? <>
      <Section title="Recorded payment descriptions" detail={row.merchants.length >= 50 ? "Top 50" : "Selected period"} />
      <Panel style={styles.stack}>{row.merchants.filter(item => item.count > 0).map((item, index) => <View style={styles.stack} key={item.name}>
        {index ? <Divider /> : null}
        <Pressable accessibilityRole="button" onPress={() => { interact(); onOpenTransactions({ category, flow, merchant: item.name }, data.period); }} style={styles.row}>
          <CategoryIcon name={category} /><View style={[styles.grow, styles.stackSmall]}><Copy heading>{item.name}</Copy>
            <Bar value={item.amount} max={max} color={colors.feedback.success.foreground} /></View><Text style={[typography.compactLabel, { color: colors.text }]}>{money(item.amount)}</Text>
          <ControlIcon name="chevron-right" color={colors.muted} size={16} />
        </Pressable>
      </View>)}</Panel>
    </> : null}
    <Link title={'View ' + row.count + ' recorded payments'} onPress={() => onOpenTransactions({ category, flow }, data.period)} />
    {row.previousCount != null ? <Link title="View previous period transactions" onPress={() => onOpenTransactions({ category, flow, previous: true }, data.comparison)} /> : null}
    <Link title="Category settings" onPress={onOpenCategorySettings} />
  </>;
}

function Position({ data, onOpenAccounts, onOpenSavings, onOpenLoans }: Props & { data: InsightSnapshot }) {
  const { colors } = useAppTheme();
  const pos = data.position;
  const assets = pos.cash == null || pos.savings == null ? null : pos.cash + pos.savings;
  const max = Math.max(Math.abs(assets ?? 0), Math.abs(pos.debt ?? 0));
  return <>
    <Copy>All accounts · latest reported balances{pos.dataThrough ? ' · oldest statement date ' + fmt(pos.dataThrough) : ''}</Copy>
    <Panel style={[styles.stack, { backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }]}>
      <Copy heading>{pos.net == null ? 'Net position unavailable' : pos.net < 0 ? 'You owe ' + money(Math.abs(pos.net)) + ' more than you have in cash and savings' :
        'Cash and savings exceed recorded debt by ' + money(pos.net)}</Copy>
      {assets != null ? <CompareBar name="Cash + savings" value={assets} max={max} current /> : null}
      {pos.debt != null ? <CompareBar name="Recorded debt" value={pos.debt} max={max} /> : null}
    </Panel>
    <Section title="Cash and savings" detail={money(assets)} />
    <Panel style={styles.stack}><PositionRow name="Cash" amount={pos.cash} icon="wallet" onPress={onOpenAccounts} /><Divider />
      <PositionRow name="Savings" amount={pos.savings} icon="savings" onPress={onOpenSavings} /></Panel>
    <Section title="Outstanding recorded debt" detail={money(pos.debt)} />
    <Panel style={styles.stack}>{pos.debtCategories.length ? pos.debtCategories.map((item, i) => <View key={item.category} style={styles.stack}>
      {i ? <Divider /> : null}<PositionRow name={item.displayName} amount={item.amountOwed} icon={item.category === 'credit-cards' ? 'creditCard' : 'loans'} onPress={onOpenLoans} />
    </View>) : <Copy>{pos.debt === 0 ? 'No recorded outstanding debt' : 'Debt information unavailable'}</Copy>}
      {pos.utilization != null ? <><Divider /><Copy>{Math.round(pos.utilization)}% credit utilisation · {money(pos.availableCredit)} available</Copy></> : null}
      {!pos.debtCategories.length ? <Link title="View loans and credit" onPress={onOpenLoans} /> : null}</Panel>
    <Copy>This is based on the latest imported balances, which may be from different dates. It excludes other assets and debts not recorded in the app.</Copy>
    {pos.debtCategories.length > 0 ? <Copy>{pos.debtCategories[0].displayName} accounts for {Math.round(pos.debtCategories[0].percentage)}% of recorded debt.</Copy> : null}
  </>;
}

function PositionRow({ name, amount, icon, onPress }: { name: string; amount: number | null; icon: 'wallet' | 'savings' | 'creditCard' | 'loans'; onPress: () => void }) {
  const { colors } = useAppTheme(); const interact = useSessionInteraction();
  return <Pressable accessibilityRole="button" style={styles.row} onPress={() => { interact(); onPress(); }}>
    <AppArtwork name={icon} size={40} /><View style={styles.grow}><Copy heading>{name}</Copy></View>
    <Text style={[typography.compactLabel, { color: colors.text }]}>{money(amount)}</Text>
    <ControlIcon color={colors.muted} name="chevron-right" size={16} />
  </Pressable>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, stackSmall: { gap: spacing.xs }, row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  wrapping: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.md },
  grow: { flex: 1, minWidth: 0 }, link: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, paddingVertical: spacing.xs },
  ring: { width: 100, height: 100, flexShrink: 0, alignItems: 'center', justifyContent: 'center' },
  ringText: { position: 'absolute', alignItems: 'center' }, bar: { height: 8, borderRadius: 5, overflow: 'hidden' },
});
