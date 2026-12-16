import { useCallback, useMemo, useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { CalendarDatePicker } from '../../../shared/components/CalendarDatePicker';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { SavingsContributionPeriod } from '../models/SavingsContributionPeriod';
import type { ISavingsApiClient } from '../services/ISavingsApiClient';
import { savingsAccountKey, savingsAccountLabel } from '../viewmodels/savingsBalances';
import { contributionDates, contributionHistory, contributionPeriods, validContributionRange } from '../viewmodels/savingsContributions';
import { SavingsAccountSheet } from './SavingsAccountSheet';

interface SavingsContributionsViewProps {
  client: ISavingsApiClient;
  accountKey: string | null;
  onBack: () => void;
}

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const monthLabel = new Intl.DateTimeFormat('en-ZA', { month: 'short', year: 'numeric', timeZone: 'UTC' });

export function SavingsContributionsView({ client, accountKey, onBack }: SavingsContributionsViewProps) {
  const { colors } = useAppTheme();
  const [scope, setScope] = useState(accountKey);
  const [period, setPeriod] = useState<SavingsContributionPeriod>('6months');
  const [draftPeriod, setDraftPeriod] = useState<SavingsContributionPeriod>();
  const [choosingAccount, setChoosingAccount] = useState(false);
  const [range, setRange] = useState(() => contributionDates('6months', { from: '', to: '' }));
  const [draft, setDraft] = useState<typeof range>();
  const [calendar, setCalendar] = useState<keyof typeof range>();
  const load = useCallback(async (signal: AbortSignal) => {
    const [accounts, contributions] = await Promise.all([client.getAccounts(signal), client.getContributions(signal)]);
    return { accounts, contributions };
  }, [client]);
  const state = useLoadBoundary('savings-contributions', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const accounts = state.data?.accounts ?? [];
  const account = accounts.find((item) => savingsAccountKey(item) === scope);
  const bounds = contributionDates(period, range);
  const model = useMemo(() => state.data && (scope === null || account)
    ? contributionHistory(state.data.contributions, state.data.accounts, account ?? null, { from: bounds.from, to: bounds.to })
    : undefined, [account, bounds.from, bounds.to, scope, state.data]);
  const max = (model?.months ?? []).reduce((value, item) => Math.max(value, item.amount), 1);
  const earliest = (state.data?.contributions ?? []).reduce((value, row) => row.date.slice(0, 10) < value ? row.date.slice(0, 10) : value, range.from);
  const latest = contributionDates('all', range).to;
  const label = period === 'custom' ? range.from + ' to ' + range.to : contributionPeriods.find(({ key }) => key === period)?.label;

  return (
    <Screen header={<ScreenHeader eyebrow="Savings" title="Contributions" subtitle="Imported savings deposits" onBack={onBack} />} refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SelectField label="Account" value={account ? savingsAccountLabel(account) + ' · •••• ' + account.accountNumber.slice(-4)
          : scope === null ? 'All savings accounts' : 'Selected account unavailable'} expanded={choosingAccount} disabled={!state.data}
          onPress={() => setChoosingAccount(true)} />
        <SelectField label="Period" value={label ?? 'Choose period'} expanded={draftPeriod !== undefined} onPress={() => setDraftPeriod(period)} />
        <LoadBoundary state={state} empty={!model?.rows.length} loadingLabel="Loading contributions" failureTitle="Couldn’t load contributions"
          emptyTitle={scope !== null && !account ? 'Savings account unavailable' : 'No contributions in this period'}
          emptyMessage="Choose another account or period to see imported contributions." onRetry={refresh}>
          {model ? <>
            <Panel style={styles.stack}>
              <Text style={[typography.caption, { color: colors.muted }]}>Total contributions</Text>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{money.format(model.total)}</Text>
              <ScrollView horizontal showsHorizontalScrollIndicator>
                <View style={styles.chart}>{model.months.map(({ month, amount }) => (
                  <View key={month} accessibilityLabel={monthLabel.format(new Date(month + '-01T12:00:00Z')) + ': ' + money.format(amount)}
                    accessible style={styles.column}>
                    <View style={[styles.bar, { height: amount / max * 85, backgroundColor: colors.positive }]} />
                    <Text style={[typography.caption, { color: colors.muted }]}>{monthLabel.format(new Date(month + '-01T12:00:00Z'))}</Text>
                    <Text style={[typography.caption, { color: colors.text }]}>{money.format(amount)}</Text>
                  </View>
                ))}</View>
              </ScrollView>
            </Panel>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Contribution history</Text>
            {model.rows.map((row, index) => <Panel key={row.date + ':' + index} style={styles.row}>
              <View style={styles.grow}>
                <Text style={[typography.body, { color: colors.text }]}>{row.accountName || 'Savings account'}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{row.date.slice(0, 10)} · •••• {row.accountNumber.slice(-4)}</Text>
              </View>
              <Text style={[typography.compactLabel, { color: colors.text }]}>{money.format(row.amount)}</Text>
            </Panel>)}
          </> : null}
        </LoadBoundary>
      </View>
      <SavingsAccountSheet accounts={accounts} selectedKey={scope} visible={choosingAccount} onSelect={setScope} onClose={() => setChoosingAccount(false)} />
      {draftPeriod ? <BottomSheet visible title="Contribution period" onClose={() => setDraftPeriod(undefined)}
        footer={<ConfirmationActions confirmLabel="Done" onCancel={() => setDraftPeriod(undefined)} onConfirm={() => {
          if (draftPeriod === 'custom') setDraft(range); else setPeriod(draftPeriod);
          setDraftPeriod(undefined);
        }} />}>
        {contributionPeriods.map(({ key, label: name }) => <SelectablePanel key={key} label={name} selected={draftPeriod === key} onPress={() => setDraftPeriod(key)} />)}
      </BottomSheet> : null}
      {draft && !calendar ? <BottomSheet visible title="Custom date range" onClose={() => setDraft(undefined)}
        footer={<ConfirmationActions confirmLabel="Apply dates" confirmDisabled={!validContributionRange(draft.from, draft.to)}
          onCancel={() => setDraft(undefined)} onConfirm={() => { setRange(draft); setPeriod('custom'); setDraft(undefined); }} />}>
        <SelectField label="Start date" value={draft.from} onPress={() => setCalendar('from')} />
        <SelectField label="End date" value={draft.to} onPress={() => setCalendar('to')} />
        {!validContributionRange(draft.from, draft.to) ? <FeedbackNotice title="Check the date range" message="Choose an end date on or after the start date." compact /> : null}
      </BottomSheet> : null}
      {draft && calendar ? <CalendarDatePicker value={draft[calendar]} start={earliest} end={latest}
        onClose={() => setCalendar(undefined)} onSelect={(value) => setDraft({ ...draft, [calendar]: value })} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, alignItems: 'center' },
  grow: { flexGrow: 1, flexShrink: 1, flexBasis: 130 }, chart: { flexDirection: 'row', alignItems: 'flex-end', gap: spacing.md },
  column: { gap: spacing.xs, minWidth: 64, alignItems: 'center' }, bar: { width: 22, borderTopLeftRadius: 4, borderTopRightRadius: 4 },
});
