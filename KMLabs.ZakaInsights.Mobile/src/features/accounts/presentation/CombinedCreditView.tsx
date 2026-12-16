import { useCallback, useState } from 'react';
import { View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { CalendarDatePicker } from '../../../shared/components/CalendarDatePicker';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { CreditUtilizationClient } from '../services/CreditUtilizationClient';
import { portfolioProviderLabel } from '../viewmodels/accountPortfolio';
import { creditMonthlyPoints, creditPreset, validCreditRange } from '../viewmodels/creditPeriods';
import type { CreditDateRange } from '../viewmodels/creditPeriods';
import { isEligibleCreditAccount } from '../viewmodels/creditUtilization';
import { CreditUtilizationPanel } from './CreditUtilizationView';

const periods = [3, 6, 12] as const;

export function CombinedCreditView({ client, accounts, onBack }: {
  client: CreditUtilizationClient; accounts: Pick<ITransactionsApiClient, 'getAccounts'>; onBack: () => void;
}) {
  const [provider, setProvider] = useState<string>();
  const [period, setPeriod] = useState<(typeof periods)[number] | 'custom'>(6);
  const [range, setRange] = useState(() => creditPreset(6));
  const [picker, setPicker] = useState<'period' | 'provider'>();
  const [draft, setDraft] = useState<CreditDateRange>();
  const [calendar, setCalendar] = useState<keyof CreditDateRange>();
  const load = useCallback(async (signal: AbortSignal) => {
    const eligible = (await accounts.getAccounts(signal)).filter(isEligibleCreditAccount);
    const providers = [...new Set(eligible.map((account) => account.provider.toLowerCase()))].sort();
    const selected = eligible.filter((account) => !provider || account.provider.toLowerCase() === provider);
    return { providers, count: selected.length, data: selected.length ? await client.getCombined(selected, signal) : undefined };
  }, [accounts, client, provider]);
  const state = useLoadBoundary('combined-credit:' + (provider ?? 'all'), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const dates = period === 'custom' ? range : creditPreset(period);
  const earliest = state.data?.data?.points.reduce((start, point) => point.date.slice(0, 10) < start ? point.date.slice(0, 10) : start, creditPreset(12).from) ?? creditPreset(12).from;
  const providers = state.data?.providers ?? [];
  const today = creditPreset(6).to;
  const firstDay = draft && draft.from < earliest ? draft.from : earliest;
  const providerName = provider ? portfolioProviderLabel(provider) : 'All providers';
  return <Screen header={<ScreenHeader eyebrow="Accounts" title="Credit utilisation" description="Compare credit usage across your imported accounts." onBack={onBack} />} refreshControl={refreshControl}>
    <View style={{ gap: spacing.md }}>
      <SelectField label="Provider" value={providerName} onPress={() => setPicker('provider')} />
      <SelectField label="Period" value={period === 'custom' ? dates.from + ' to ' + dates.to : 'Last ' + period + ' months'} onPress={() => setPicker('period')} />
      <LoadBoundary state={state} loadingLabel="Loading combined utilisation" failureTitle="Couldn’t load combined utilisation"
        empty={state.data?.count === 0} emptyTitle="No eligible credit accounts" emptyMessage="Credit accounts appear after eligible statements are imported."
        onRetry={refresh}>
        {state.data?.data ? <CreditUtilizationPanel combined value={creditMonthlyPoints(state.data.data, dates)} /> : null}
      </LoadBoundary>
    </View>
    {picker ? <BottomSheet visible title={picker === 'provider' ? 'Select provider' : 'Select period'} onClose={() => setPicker(undefined)}>
      {picker === 'provider' ? [undefined, ...providers].map((item) => <SelectablePanel key={item ?? 'all'} selected={provider === item}
        label={item ? portfolioProviderLabel(item) : 'All providers'} onPress={() => { setProvider(item); setPicker(undefined); }} />)
        : periods.map((item) => <SelectablePanel key={item} selected={period === item} label={'Last ' + item + ' months'}
          onPress={() => { setPeriod(item); setPicker(undefined); }} />)}
      {picker === 'period' ? <ActionButton label="Custom range" variant="secondary" onPress={() => { setPicker(undefined); setDraft(dates); }} /> : null}
    </BottomSheet> : null}
    {draft && !calendar ? <BottomSheet visible title="Custom range" onClose={() => setDraft(undefined)}
      footer={<ConfirmationActions confirmLabel="Apply range" confirmDisabled={!validCreditRange(draft)}
        onCancel={() => setDraft(undefined)} onConfirm={() => { setRange(draft); setPeriod('custom'); setDraft(undefined); }} />}>
      <SelectField label="From" value={draft.from} onPress={() => setCalendar('from')} />
      <SelectField label="To" value={draft.to} onPress={() => setCalendar('to')} />
      {!validCreditRange(draft) ? <FeedbackNotice title="Choose a valid date range" message="The end date must be on or after the start date and no later than today." /> : null}
    </BottomSheet> : null}
    {draft && calendar ? <CalendarDatePicker value={draft[calendar]} start={firstDay} end={today}
      onClose={() => setCalendar(undefined)} onSelect={(value) => setDraft({ ...draft, [calendar]: value })} /> : null}
  </Screen>;
}
