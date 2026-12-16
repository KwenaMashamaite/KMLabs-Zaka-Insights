import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { usePreventRemove } from '@react-navigation/native';
import { useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionRecord';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { useTransactionChanges } from '../TransactionChanges';

interface EditTransactionNameViewProps {
  client: ITransactionsApiClient;
  transaction: TransactionRecord;
  originRouteKey: string;
  onBack: () => void;
}

export function EditTransactionNameView({ client, transaction, originRouteKey, onBack }: EditTransactionNameViewProps) {
  const { colors } = useAppTheme();
  const { refreshOrigin } = useTransactionChanges();
  const [name, setName] = useState(transaction.nameOverride ?? '');
  const [existing, setExisting] = useState(false);
  const [future, setFuture] = useState(false);
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef(false);
  const amount = ledgerAmount(transaction);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);
  usePreventRemove(busy, () => {});
  useEffect(() => { if (saved) onBack(); }, [onBack, saved]);

  async function save() {
    if (flight.current || saved || !name.trim()) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      await client.updateName(transaction.provider, transaction.id, {
        name: name.trim(), applyToMatchingTransactions: existing, applyToFutureTransactions: future,
      }, new AbortController().signal);
      refreshOrigin(originRouteKey);
      setSaved(true);
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return (
    <Screen header={<ScreenHeader eyebrow="Transactions" title={transaction.nameOverride ? 'Edit transaction name' : 'Name transaction'}
      description="Use a name that’s easier to recognise." onBack={busy ? undefined : onBack} />}
      footer={<ConfirmationActions confirmLabel="Save name" busy={busy} confirmDisabled={!name.trim() || saved}
        onCancel={onBack} onConfirm={() => void save()} />}>
      <View style={styles.stack}>
        <TransactionMatchPanel transaction={transaction} style={styles.stack}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{transaction.nameOverride || transaction.descriptionOverride || transaction.description}
            {' · '}<Text style={{ color: transactionAmountColor(amount.direction, colors) }}>{signedAmount}</Text>
          </Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{formatDate(transaction.date)} · {transaction.provider} · {ledgerAccountSuffix(transaction.accountNumber)}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>Imported description</Text>
          <Text style={[typography.body, { color: colors.text }]}>{transaction.originalDescription || transaction.description}</Text>
          {transaction.descriptionOverride ? <Text style={[typography.body, { color: colors.text }]}>Description override: {transaction.descriptionOverride}</Text> : null}
        </TransactionMatchPanel>
        <TextField label="Transaction name" placeholder="Enter a name" value={name} onChangeText={setName} disabled={busy} />
        <SelectablePanel multiple label="Matching existing transactions" description="Also name existing transactions with this imported description."
          selected={existing} onPress={() => { if (!flight.current) setExisting(!existing); }} />
        <SelectablePanel multiple label="Matching future transactions" description="Apply this name to future imports with this description."
          selected={future} onPress={() => { if (!flight.current) setFuture(!future); }} />
        {error ? <FeedbackNotice title="Couldn’t save this name" message={error} /> : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
