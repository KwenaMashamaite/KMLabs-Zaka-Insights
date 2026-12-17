import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef, useState } from 'react';
import { useFocusedBack } from '../../../../shared/navigation/useFocusedBack';
import { Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionSplit } from '../../models/TransactionSplit';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { splitAmountCents, SplitDraftLine } from '../../viewmodels/transactionSplitDraft';
import { useSplitTransactionViewModel } from '../../viewmodels/useSplitTransactionViewModel';
import { SplitLineEditor } from '../components/SplitLineEditor';
import { useTransactionChanges } from '../TransactionChanges';

interface SplitTransactionViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Split'>;
  transaction: TransactionRecord;
  originRouteKey: string;
  split?: TransactionSplit;
}

export function SplitTransactionView({ client, navigation, transaction, originRouteKey, split }: SplitTransactionViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useSplitTransactionViewModel(client, transaction, split);
  const { refreshOrigin } = useTransactionChanges();
  const [editing, setEditing] = useState<string | null>(transaction.parentTransactionId != null ? 'saved-' + transaction.id : null);
  const [direct, setDirect] = useState(transaction.parentTransactionId != null);
  const [confirmRevert, setConfirmRevert] = useState(false);
  const inFlight = useRef(false);
  const parent = viewModel.parent;
  const record = parent ?? transaction;
  const name = record.nameOverride || record.descriptionOverride || record.description;
  const account = ledgerAccountSuffix(record.accountNumber);
  const meta = [formatDate(record.date), record.provider, account].filter(Boolean).join(' · ');
  const amount = ledgerAmount(record);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);
  const currentLine = viewModel.children.find((line) => line.key === editing);
  const busy = viewModel.isSaving || viewModel.isRefreshing;
  const title = direct ? 'Edit split line' : record.isSplitParent ? 'Manage split' : 'Split transaction';
  const balance = viewModel.balance;
  const balanceText = balance.remainingCents === 0 ? 'Balanced'
    : balance.remainingCents > 0 ? formatMoney(balance.remainingCents / 100) + ' left to allocate'
      : formatMoney(-balance.remainingCents / 100) + ' over the original amount';

  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (inFlight.current) {
      event.preventDefault();
    }
  }), [navigation]);

  function goBack() {
    if (inFlight.current) return;
    if (currentLine && !direct) setEditing(null);
    else navigation.goBack();
  }
  useFocusedBack(currentLine && !direct ? goBack : undefined);

  async function finish(operation: () => Promise<boolean>) {
    if (inFlight.current) {
      return;
    }
    inFlight.current = true;
    try {
      if (await operation()) {
        refreshOrigin(originRouteKey);
        inFlight.current = false;
        navigation.goBack();
      }
    } finally {
      inFlight.current = false;
    }
  }

  function stageLine(line: SplitDraftLine) {
    if (!inFlight.current) {
      viewModel.setChild(line);
      viewModel.clearWriteFailure();
      setDirect(false);
      setEditing(null);
    }
  }

  if (parent && currentLine) {
    return <SplitLineEditor key={currentLine.key} parent={parent} parentAmount={viewModel.parentAmount} line={currentLine} lines={viewModel.children}
      direct={direct} options={viewModel.categoryOptions} busy={busy} failure={viewModel.writeFailure}
      lineFits={viewModel.changedLineFits} onOpenFullSplit={stageLine}
      onCancel={goBack}
      onConfirm={(line) => {
        if (direct) {
          void finish(() => viewModel.saveLine(line));
        } else {
          stageLine(line);
        }
      }} />;
  }

  return (
    <Screen
      refreshControl={!viewModel.draftChanged ? <RefreshControl refreshing={viewModel.isRefreshing}
        onRefresh={() => void viewModel.refresh()} /> : undefined}
      header={<ScreenHeader eyebrow="Transactions" title={title} description={direct ? 'Adjust how this part of the transaction is recorded.' : record.isSplitParent ? 'Review or change how this transaction is divided.' : 'Divide one transaction into parts without changing its total.'} subtitle={meta} onBack={goBack} />}
      footer={parent ? (
        <View style={styles.footer}>
          <View style={styles.balance} accessibilityLiveRegion="polite">
            <View style={styles.summaryRow}>
              <Text style={[typography.caption, { color: colors.muted }]}>Allocated / original</Text>
              <Text style={[styles.total, { color: colors.text }]}>
                {formatMoney(balance.allocatedCents / 100)} / {formatMoney(viewModel.parentAmount)}
              </Text>
            </View>
            <Text style={[typography.compactLabel, { color: balance.remainingCents === 0 ? colors.positive
              : balance.remainingCents < 0 ? colors.error : colors.informationText }]}>{balanceText}</Text>
          </View>
          {parent.isSplitParent ? <ActionButton label="Revert split" variant="danger" disabled={busy}
            onPress={() => { viewModel.clearWriteFailure(); setConfirmRevert(true); }} /> : null}
          <ConfirmationActions confirmLabel="Save split" busy={busy} confirmDisabled={!viewModel.canSave}
            onCancel={goBack} onConfirm={() => void finish(viewModel.save)} />
        </View>
      ) : <ActionButton label="Cancel" variant="secondary" onPress={goBack} />}
    >
      <View style={styles.content}>
        <TransactionMatchPanel transaction={record} style={styles.summary}>
          <View style={styles.summaryRow}>
            <Text style={[styles.name, { color: colors.text }]}>{name}</Text>
            <Text style={[typography.contentHeading, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
          </View>
          <Text style={[typography.caption, { color: colors.muted }]}>{meta}</Text>
        </TransactionMatchPanel>
        <Text style={[typography.body, { color: colors.muted }]}>
          The original bank record stays visible. Budgets, reports and insights use the split lines while this split is active.
        </Text>
        {viewModel.isLoading ? <LoadingSkeleton label="Loading split lines" rows={2} /> : null}
        {viewModel.loadError || viewModel.loadFailure ? (
          <FeedbackNotice title="Couldn’t load the split" message={viewModel.loadError ?? (viewModel.loadFailure ? loadFailureCopy(viewModel.loadFailure, false) : undefined)}
            actionLabel="Try again" onAction={() => void viewModel.reload()} />
        ) : null}
        {parent ? (
          <>
            {viewModel.children.map((line, index) => {
              const cents = splitAmountCents(line.amount);
              return (
                <View key={line.key} style={styles.line}>
                  <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Line {index + 1}</Text>
                  <Pressable accessibilityRole="button" accessibilityLabel={`Edit split line ${index + 1}: ${line.description || 'no description'}`}
                    disabled={busy} accessibilityState={{ disabled: busy }}
                    onPress={() => { viewModel.clearWriteFailure(); setEditing(line.key); }}>
                    <Panel style={styles.linePanel}>
                      <ControlIcon name="edit" color={colors.muted} size={18} />
                      <View style={styles.lineCopy}>
                        <Text style={[typography.body, { color: colors.text }]}>{line.description || 'Enter a description'}</Text>
                        <Text style={[typography.caption, { color: colors.muted }]}>{line.category || 'Choose category'}</Text>
                      </View>
                      <Text style={[styles.total, { color: cents != null && cents > 0 ? colors.text : colors.muted }]}>
                        {cents != null && cents > 0 ? formatMoney(cents / 100) : 'Amount required'}
                      </Text>
                    </Panel>
                  </Pressable>
                  {viewModel.children.length > 2 ? (
                    <ActionButton label={`Remove line ${index + 1}`} variant="text" disabled={busy} onPress={() => viewModel.removeChild(line.key)} />
                  ) : null}
                </View>
              );
            })}
            <ActionButton label="Add line" variant="secondary" disabled={busy} onPress={viewModel.addChild} />
            {viewModel.splitConflict ? <FeedbackNotice title="This transaction already has a split"
              message="Return to the ledger and reopen the transaction to see its saved split lines."
              actionLabel="Back to ledger" onAction={() => { refreshOrigin(originRouteKey); goBack(); }} /> : null}
            {!confirmRevert && viewModel.writeFailure ? (
              <FeedbackNotice title="Couldn’t save the split" message={loadFailureCopy(viewModel.writeFailure, false)} />
            ) : null}
          </>
        ) : null}
      </View>
      {confirmRevert ? (
        <ConfirmationSheet visible title="Revert this split?"
          subtitle={name + ' · ' + signedAmount + '\nThe split lines will be removed. The original transaction will be used in budgets, reports and insights.'}
          confirmLabel="Revert split" danger busy={busy}
          onCancel={() => { if (!inFlight.current) { viewModel.clearWriteFailure(); setConfirmRevert(false); } }}
          onConfirm={() => void finish(viewModel.revert)}
        >
          {viewModel.writeFailure ? <FeedbackNotice title="Couldn’t revert the split" message={loadFailureCopy(viewModel.writeFailure, false)} /> : null}
        </ConfirmationSheet>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  summary: { gap: spacing.xs },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', justifyContent: 'space-between', gap: spacing.sm },
  name: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  total: { ...typography.caption, fontWeight: '800', flexShrink: 1 },
  line: { gap: spacing.xs },
  linePanel: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  lineCopy: { flexGrow: 1, flexShrink: 1, minWidth: 92, gap: spacing.xs },
  footer: { gap: spacing.xs },
  balance: { gap: spacing.xs },
});
