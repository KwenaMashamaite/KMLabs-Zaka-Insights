import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SelectField } from '../../../../shared/components/SelectField';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { TransactionSheetSelection } from '../components/TransactionSheetSelection';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { PersonalTransferRule } from '../../models/PersonalTransferRule';
import type { TransactionAccount } from '../../models/TransactionAccount';
import type { TransactionRecord } from '../../models/TransactionRecord';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { canPairTransferAccounts, personalTransferRequest, transferAccountKey, transferExamples } from '../../viewmodels/personalTransferDraft';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { transferRuleAccount } from '../../viewmodels/transferRuleFormatting';

interface PersonalTransferFormProps {
  client: ITransactionsApiClient;
  rule?: PersonalTransferRule;
  onBack: () => void;
  onSaved: () => void;
}

type Picker = 'source' | 'destination' | 'out' | 'in';
const accountLabel = (item: TransactionAccount) => [item.provider, item.name || item.accountType, transferRuleAccount(item.accountNumber)].join(' · ');

export function PersonalTransferForm({ client, rule, onBack, onSaved }: PersonalTransferFormProps) {
  const { colors } = useAppTheme();
  const [step, setStep] = useState(1);
  const [name, setName] = useState(rule?.name ?? '');
  const [type, setType] = useState<0 | 1>(String(rule?.type).toLowerCase() === 'crossbank' || rule?.type === 1 ? 1 : 0);
  const [sourceKey, setSource] = useState(rule ? transferAccountKey({ provider: rule.sourceProvider, accountNumber: rule.sourceAccountNumber }) : '');
  const [destinationKey, setDestination] = useState(rule ? transferAccountKey({ provider: rule.destinationProvider, accountNumber: rule.destinationAccountNumber }) : '');
  const [examples, setExamples] = useState<{ out: TransactionRecord[]; in: TransactionRecord[] }>();
  const [outId, setOut] = useState<number>();
  const [inId, setIn] = useState<number>();
  const [existing, setExisting] = useState(rule?.applyToExistingTransactions ?? true);
  const [future, setFuture] = useState(rule?.applyToFutureTransactions ?? true);
  const [picker, setPicker] = useState<Picker>();
  const [search, setSearch] = useState('');
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef<AbortController | null>(null);
  const load = useCallback((signal: AbortSignal) => client.getAccounts(signal), [client]);
  const state = useLoadBoundary('transfer-rule-accounts', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const accounts = state.data ?? [];
  const source = accounts.find((item) => transferAccountKey(item) === sourceKey);
  const destination = accounts.find((item) => transferAccountKey(item) === destinationKey);
  const allowed = canPairTransferAccounts(source, destination, type);
  const out = examples?.out.find(({ id }) => id === outId);
  const incoming = examples?.in.find(({ id }) => id === inId);
  const request = source && destination ? personalTransferRequest(name, type, source, destination, out?.id, incoming?.id, existing, future) : undefined;
  usePreventRemove(busy, () => {});
  useEffect(() => () => { flight.current?.abort(); }, []);
  useEffect(() => { if (saved) onSaved(); }, [onSaved, saved]);

  function invalidateExamples() { setExamples(undefined); setOut(undefined); setIn(undefined); }
  function showPicker(selected: Picker) { setSearch(''); setPicker(selected); }

  async function goNext() {
    if (!source || !destination || !allowed || !name.trim() || flight.current) return;
    if (examples) { setStep(2); return; }
    const controller = new AbortController();
    flight.current = controller;
    setBusy(true);
    setError(undefined);
    try {
      const query = (account: TransactionAccount, flow: number) => client.queryTransactions([{
        provider: account.provider, filter: { accountNumbers: [account.accountNumber], flow, sort: { sortBy: 1, direction: 2 } },
      }], controller.signal);
      const [outgoing, incomingResult] = await Promise.all([query(source, 2), query(destination, 1)]);
      if (controller.signal.aborted) return;
      const result = { out: transferExamples(outgoing.transactions, source, 'out'), in: transferExamples(incomingResult.transactions, destination, 'in') };
      setExamples(result);
      if (rule) {
        const match = (rows: TransactionRecord[], description: string, category: string) => rows.find((row) =>
          row.description.trim().toLowerCase() === description.trim().toLowerCase()
          && row.category.trim().toLowerCase() === category.trim().toLowerCase())?.id;
        setOut(match(result.out, rule.sourceDescription, rule.sourceCategory));
        setIn(match(result.in, rule.destinationDescription, rule.destinationCategory));
      }
      setStep(2);
    } catch (failure) {
      if (!controller.signal.aborted) setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = null;
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  async function save() {
    if (!request || flight.current || saved) return;
    const controller = new AbortController();
    flight.current = controller;
    setBusy(true);
    setError(undefined);
    try {
      await client.savePersonalTransferRule(rule?.id, request, controller.signal);
      if (!controller.signal.aborted) setSaved(true);
    } catch (failure) {
      if (!controller.signal.aborted) setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = null;
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  const query = search.trim().toLowerCase();
  const visibleAccounts = accounts.filter((account) => (picker !== 'destination' || canPairTransferAccounts(source, account, type))
    && accountLabel(account).toLowerCase().includes(query));
  const visibleExamples = picker === 'out' || picker === 'in' ? (examples?.[picker] ?? [])
    .filter((row) => (row.description + ' ' + row.category).toLowerCase().includes(query)).slice(0, 100) : [];
  const pickerTitle = picker === 'source' ? 'Outgoing account' : picker === 'destination' ? 'Incoming account'
    : picker === 'out' ? 'Money-out example' : 'Money-in example';

  return (
    <Screen header={<ScreenHeader eyebrow={'Transfer rule · Step ' + step + ' of 2'} title={step === 2 ? 'Transfer examples' : rule ? 'Edit transfer rule' : 'Add transfer rule'} description={step === 2 ? 'Select examples of the two sides of the transfer.' : rule ? 'Update how matching transfers are identified.' : 'Set up a rule for transfers between your accounts.'}
      onBack={busy ? undefined : step === 2 ? () => setStep(1) : onBack} />} refreshControl={step === 1 && !busy ? refreshControl : undefined}
      footer={<ConfirmationActions cancelLabel={step === 2 ? 'Back' : 'Cancel'} confirmLabel={step === 2 ? 'Save rule' : 'Continue'}
        busy={busy} confirmDisabled={step === 2 ? !request : !allowed || !name.trim()}
        onCancel={step === 2 ? () => { setError(undefined); setStep(1); } : onBack}
        onConfirm={() => { void (step === 2 ? save() : goNext()); }} />}>
      <View style={styles.stack}>
        {step === 1 ? <>
          <TextField label="Rule name" value={name} onChangeText={setName} disabled={busy} />
          <SegmentedTabs label="Transfer type" value={String(type)} onChange={(value) => {
            setType(value === '1' ? 1 : 0); setDestination(''); invalidateExamples();
          }} options={[{ value: '0', label: 'Same bank', disabled: busy }, { value: '1', label: 'Different banks', disabled: busy }]} />
          <LoadBoundary state={state} empty={!accounts.length} loadingLabel="Loading imported accounts" failureTitle="Couldn’t load accounts"
            emptyTitle="No imported accounts" emptyMessage="Import statements for both accounts first." onRetry={refresh}>
            <View style={styles.stack}>
              <SelectField label="Outgoing account" value={source ? accountLabel(source) : 'Choose an account'} disabled={busy} onPress={() => showPicker('source')} />
              <SelectField label="Incoming account" value={destination ? accountLabel(destination) : 'Choose an account'} disabled={!source || busy} onPress={() => showPicker('destination')} />
              {!allowed && source && destination ? <FeedbackNotice title="Choose two different eligible accounts" compact /> : null}
            </View>
          </LoadBoundary>
        </> : <>
          <Text style={[typography.body, { color: colors.muted }]}>{source && accountLabel(source)} → {destination && accountLabel(destination)}</Text>
          <SelectField label="Money-out example" value={out ? out.description : 'Choose a transaction'} disabled={busy} onPress={() => showPicker('out')} />
          <SelectField label="Money-in example" value={incoming ? incoming.description : 'Choose a transaction'} disabled={busy} onPress={() => showPicker('in')} />
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Apply to</Text>
          <SelectablePanel multiple label="Matching existing transactions" selected={existing} onPress={() => { if (!busy) setExisting(!existing); }} />
          <SelectablePanel multiple label="Matching future transactions" selected={future} onPress={() => { if (!busy) setFuture(!future); }} />
          {!existing && !future ? <FeedbackNotice title="Select at least one matching scope" compact /> : null}
        </>}
        {error ? <FeedbackNotice title={step === 1 ? 'Couldn’t load examples' : 'Couldn’t save this rule'} message={error} /> : null}
      </View>
      {picker ? <BottomSheet visible title={pickerTitle} onClose={() => setPicker(undefined)}>
        <SearchField placeholder="Search" value={search} onChangeText={setSearch} />
        {(picker === 'source' || picker === 'destination') ? visibleAccounts.map((account) => (
          <SelectablePanel key={transferAccountKey(account)} label={accountLabel(account)}
            selected={(picker === 'source' ? sourceKey : destinationKey) === transferAccountKey(account)} onPress={() => {
            if (picker === 'source') { setSource(transferAccountKey(account)); setDestination(''); }
            else setDestination(transferAccountKey(account));
            invalidateExamples(); setPicker(undefined);
          }} />
        )) : visibleExamples.map((item) => <TransactionSheetSelection transaction={item} key={item.id} label={item.description}
          selected={(picker === 'out' ? outId : inId) === item.id}
          description={item.category + ' · ' + formatDate(item.date)} onPress={() => {
            if (picker === 'out') setOut(item.id); else setIn(item.id);
            setPicker(undefined);
          }} />)}
        {((picker === 'source' || picker === 'destination') ? !visibleAccounts.length : !visibleExamples.length) ?
          <FeedbackNotice title="No eligible matches" message="Try another search or choose another account." tone="info" /> : null}
      </BottomSheet> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
