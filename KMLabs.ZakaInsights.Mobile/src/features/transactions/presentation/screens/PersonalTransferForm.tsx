import { EmptyState } from '../../../../shared/feedback/EmptyState';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { Icon, StepProgress } from 'kmlabs.components.reactnative';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { FilterChoiceRow } from '../components/FilterChoiceRow';
import { Panel } from '../../../../shared/components/Panel';
import { TransferAccountSummary, TransferRuleField } from '../components/TransferRuleField';
import { TransferDirection, TransferProvider } from '../components/TransferRuleCards';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { PersonalTransferRule } from '../../models/PersonalTransferRule';
import type { TransactionAccount } from '../../models/TransactionAccount';
import type { TransactionRecord } from '../../models/TransactionRecord';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { canPairTransferAccounts, personalTransferRequest, transferAccountKey, transferExamples } from '../../viewmodels/personalTransferDraft';
import { formatDate } from '../../viewmodels/transactionFormatting';
import { groupAccountsByBankAndType, maskedPortfolioNumber, portfolioProviderLabel } from '../../../accounts/viewmodels/accountPortfolio';

interface PersonalTransferFormProps {
  client: ITransactionsApiClient;
  rule?: PersonalTransferRule;
  onBack: () => void;
  onSaved: () => void;
}

type Picker = 'source' | 'destination' | 'out' | 'in';
const accountLabel = (item: TransactionAccount) => [item.name || item.accountType, maskedPortfolioNumber(item.accountNumber)].join(' · ');
const accountFieldLabel = (item: TransactionAccount) => portfolioProviderLabel(item.provider) + ' · ' + accountLabel(item);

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
  const [pendingAccount, setPendingAccount] = useState('');
  const [pendingTransaction, setPendingTransaction] = useState<number>();
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef<AbortController | null>(null);
  const load = useCallback((signal: AbortSignal) => client.getAccounts(signal), [client]);
  const state = useLoadBoundary('transfer-rule-accounts', load);
  const refresh = () => { void state.refresh(); };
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
  function showPicker(selected: Picker) {
    setSearch('');
    setPendingAccount(selected === 'source' ? sourceKey : selected === 'destination' ? destinationKey : '');
    setPendingTransaction(selected === 'out' ? outId : selected === 'in' ? inId : undefined);
    setPicker(selected);
  }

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
  const accountPicker = picker === 'source' || picker === 'destination';
  const direction = picker === 'out' || picker === 'in' ? picker : undefined;
  const pickerAccount = direction === 'out' ? source : direction === 'in' ? destination : undefined;
  const counterparty = direction === 'out' ? destination : direction === 'in' ? source : undefined;
  const eligibleAccounts = accounts.filter((account) => picker !== 'destination' || canPairTransferAccounts(source, account, type));
  const groups = accountPicker ? groupAccountsByBankAndType(eligibleAccounts, search) : [];
  const candidates = direction ? examples?.[direction] ?? [] : [];
  const visibleExamples = candidates.filter((row) => [
    row.description, row.category, formatDate(row.date), row.date,
  ].join(' ').toLowerCase().includes(query)).slice(0, 100);
  const pickerTitle = picker === 'source' ? 'From account' : picker === 'destination' ? 'To account'
    : direction === 'out' ? 'Money out' : 'Money in';
  const pickerSubtitle = picker === 'source' ? 'Choose the account you sent money from.'
    : picker === 'destination' && source ? type === 0
      ? 'Choose another ' + portfolioProviderLabel(source.provider).replace(/ Bank$/, '') + ' account.'
      : 'Choose an account at a bank other than ' + portfolioProviderLabel(source.provider).replace(/ Bank$/, '') + '.'
      : counterparty ? (direction === 'out' ? 'Choose the payment to ' : 'Choose the deposit from ')
        + (counterparty.name || counterparty.accountType) + '.' : undefined;
  const chosenAccount = eligibleAccounts.find((item) => transferAccountKey(item) === pendingAccount);
  const chosenTransaction = candidates.find(({ id }) => id === pendingTransaction);

  function applyTransaction() {
    if (!chosenTransaction || !direction) return;
    if (direction === 'out') setOut(chosenTransaction.id);
    else setIn(chosenTransaction.id);
    setPicker(undefined);
  }

  function applyAccount() {
    if (!chosenAccount || !accountPicker) return;
    const key = transferAccountKey(chosenAccount);
    if (picker === 'source' && sourceKey !== key) {
      setSource(key);
      setDestination('');
      invalidateExamples();
    } else if (picker === 'destination' && destinationKey !== key) {
      setDestination(key);
      invalidateExamples();
    }
    setPicker(undefined);
  }

  if (picker) return (
    <BottomSheet key={picker} visible title={pickerTitle} subtitle={pickerSubtitle} onClose={() => setPicker(undefined)}
      pinned={<SearchField placeholder={accountPicker ? 'Search accounts' : 'Search transactions'} value={search} onChangeText={setSearch} />}
      footer={<SheetActionFooter>{accountPicker
        ? <ActionButton label="Use account" disabled={!chosenAccount} onPress={applyAccount} />
        : <ActionButton label="Use transaction" disabled={!chosenTransaction} onPress={applyTransaction} />}
      </SheetActionFooter>}>
      {pickerAccount ? <Panel style={styles.accountSummary}><TransferAccountSummary account={pickerAccount} /></Panel> : null}
      {accountPicker ? groups.map(({ bank, sections }) => <View key={bank} style={styles.stack}>
        <View style={styles.heading}>
          <BankProviderIcon provider={bank} size={25} />
          <Text accessibilityRole="header" style={[typography.body, styles.bankName, { color: colors.text }]}>{bank}</Text>
        </View>
        {sections.map(({ title, rows }) => <View key={title} style={styles.choices}>
          <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>{title}</Text>
          {rows.map((account) => {
            const key = transferAccountKey(account);
            return <FilterChoiceRow key={key} label={accountLabel(account)} selected={key === pendingAccount}
              onPress={() => setPendingAccount(key)} />;
          })}
        </View>)}
      </View>) : visibleExamples.map((item) => <FilterChoiceRow key={item.id} label={item.description}
        selected={pendingTransaction === item.id}
        description={item.category + ' · ' + formatDate(item.date)} onPress={() => setPendingTransaction(item.id)} />)}
      {(accountPicker ? groups.length === 0 : visibleExamples.length === 0) ? (
        <EmptyState icon="search" compact title={accountPicker ? 'No eligible accounts' : 'No matching transactions'}
          message={search.trim() ? 'Try another search.' : 'Import a statement or choose another account.'} />
      ) : null}
    </BottomSheet>
  );

  return (
    <BottomSheet key={'form-' + step} visible dismissible={!busy}
      title={step === 2 ? 'Rules' : rule ? 'Edit transfer rule' : 'New transfer rule'}
      subtitle={step === 2 ? 'Select both sides of a transfer to set the descriptions and categories to match.' : 'Choose the accounts the money moves between.'}
      onClose={onBack}
      pinned={<View style={styles.progress}>
        {step === 2 ? <Pressable accessibilityRole="button" accessibilityLabel="Back to accounts" disabled={busy}
          onPress={() => { setError(undefined); setStep(1); }} style={styles.back}>
          <Icon name="back" size={20} color={busy ? colors.muted : colors.informationText} />
        </Pressable> : null}
        <View style={styles.flex}><StepProgress labels={['Accounts', 'Rules']} current={step - 1} /></View>
        {step === 2 ? <View style={styles.back} /> : null}
      </View>}
      footer={<SheetActionFooter>{step === 2
        ? <ActionButton label="Save rule" busy={busy} disabled={!request} onPress={() => { void save(); }} />
        : <ActionButton label="Continue" busy={busy} disabled={!allowed || !name.trim()} onPress={() => { void goNext(); }} />}
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {step === 1 ? <>
          <TextField placeholder="e.g. Emergency savings top-up" label="Rule name" value={name} onChangeText={setName} disabled={busy} />
          <SegmentedTabs label="Transfer type" value={String(type)} onChange={(value) => {
            setType(value === '1' ? 1 : 0); setDestination(''); invalidateExamples();
          }} options={[{ value: '0', label: 'Same bank', disabled: busy }, { value: '1', label: 'Different banks', disabled: busy }]} />
          <LoadBoundary state={state} empty={!accounts.length} loadingLabel="Loading imported accounts" failureTitle="Couldn’t load accounts"
            emptyTitle="No imported accounts" emptyMessage="Import statements for both accounts first." onRetry={refresh}>
            <View style={styles.stack}>
              <TransferRuleField label="From account" value="Choose an account"
                accessibilityValue={source ? accountFieldLabel(source) : undefined}
                summary={source ? <TransferAccountSummary account={source} /> : undefined}
                disabled={busy} onPress={() => showPicker('source')} />
              <TransferRuleField label="To account" value="Choose an account"
                accessibilityValue={destination ? accountFieldLabel(destination) : undefined}
                summary={destination ? <TransferAccountSummary account={destination} /> : undefined}
                disabled={!source || busy} onPress={() => showPicker('destination')} />
              {!allowed && source && destination ? <FeedbackNotice title="Choose two different eligible accounts" compact /> : null}
            </View>
          </LoadBoundary>
        </> : <>
          <View style={styles.choices}>
            <View style={styles.directionHeader}>
              <TransferDirection direction="out" />
              {source ? <TransferProvider provider={source.provider} account={source.accountNumber} compact /> : null}
            </View>
            <TransferRuleField accessibilityValue={'Money out, ' + (out?.description || 'Choose a transaction')}
              value={out?.description || 'Choose a transaction'} description={out?.category} disabled={busy}
              onPress={() => showPicker('out')} />
          </View>
          <View style={styles.choices}>
            <View style={styles.directionHeader}>
              <TransferDirection direction="in" />
              {destination ? <TransferProvider provider={destination.provider} account={destination.accountNumber} compact /> : null}
            </View>
            <TransferRuleField accessibilityValue={'Money in, ' + (incoming?.description || 'Choose a transaction')}
              value={incoming?.description || 'Choose a transaction'} description={incoming?.category} disabled={busy}
              onPress={() => showPicker('in')} />
          </View>
          <View style={styles.choices}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Apply this rule to</Text>
            <FilterChoiceRow multiple label="Existing transactions" selected={existing} disabled={busy} onPress={() => setExisting(!existing)} />
            <FilterChoiceRow multiple label="Future imports" selected={future} disabled={busy} onPress={() => setFuture(!future)} />
          </View>
          {!existing && !future ? <FeedbackNotice title="Select at least one matching scope" compact /> : null}
        </>}
        {error ? <FeedbackNotice title={step === 1 ? 'Couldn’t load transactions' : 'Couldn’t save this rule'} message={error} /> : null}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  choices: { gap: spacing.sm },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  bankName: { flex: 1, fontWeight: '700' },
  accountSummary: { paddingVertical: spacing.sm },
  progress: { flexDirection: 'row', alignItems: 'center' },
  flex: { flex: 1, minWidth: 0 },
  back: { width: 44, minHeight: 44, justifyContent: 'center', alignItems: 'flex-start' },
  directionHeader: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
});
