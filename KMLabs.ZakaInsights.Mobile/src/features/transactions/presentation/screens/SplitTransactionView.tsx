import { EmptyState } from '../../../../shared/feedback/EmptyState';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef, useState } from 'react';
import { InformationHelp } from 'kmlabs.components.reactnative';
import { useFocusedBack } from '../../../../shared/navigation/useFocusedBack';
import { Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionSplit } from '../../models/TransactionSplit';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAmount } from '../../viewmodels/transactionLedgerPresentation';
import { newSplitLine, splitAmountCents, type SplitDraftLine } from '../../viewmodels/transactionSplitDraft';
import { useSplitTransactionViewModel } from '../../viewmodels/useSplitTransactionViewModel';
import { SplitAllocationStatus } from '../components/SplitAllocationStatus';
import { TransactionSummaryCard } from '../components/TransactionSummaryCard';
import { SplitLineEditor } from '../components/SplitLineEditor';
import { useTransactionChanges } from '../TransactionChanges';

interface SplitTransactionViewProps {
  client: ITransactionsApiClient;
  navigation: Pick<NativeStackNavigationProp<TransactionStackParamList, 'Split'>, 'goBack' | 'addListener'>;
  transaction: TransactionRecord;
  originRouteKey: string;
  backActionLabel?: string;
  split?: TransactionSplit;
}

const blankLine = { ...newSplitLine('new'), amount: '' };
const splitHelp = {
  title: 'About split lines',
  introduction: 'Use at least two lines. The amounts must add up to the original transaction amount.',
  blocks: [{ type: 'paragraph', text: 'The original bank record stays visible. Budgets, reports and insights use the split lines.' }],
} as const;

export function SplitTransactionView({ client, navigation, transaction, originRouteKey, split, backActionLabel = 'Back to ledger' }: SplitTransactionViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useSplitTransactionViewModel(client, transaction, split);
  const { refreshOrigin } = useTransactionChanges();
  const [editing, setEditing] = useState<string | null>(transaction.parentTransactionId != null ? 'saved-' + transaction.id : null);
  const [adding, setAdding] = useState(false);
  const addPending = useRef(false);
  const [direct, setDirect] = useState(transaction.parentTransactionId != null);
  const [confirmRevert, setConfirmRevert] = useState(false);
  const inFlight = useRef(false);
  const parent = viewModel.parent;
  const record = parent ?? transaction;
  const name = record.nameOverride || record.descriptionOverride || record.description;
  const amount = ledgerAmount(record);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);
  const currentLine = adding ? blankLine : viewModel.children.find((line) => line.key === editing);
  const busy = viewModel.isSaving || viewModel.isRefreshing;
  const title = direct ? 'Edit split line' : record.isSplitParent ? 'Manage split' : 'Split transaction';
  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (inFlight.current) {
      event.preventDefault();
    }
  }), [navigation]);

  function goBack() {
    if (inFlight.current) return;
    if (currentLine && !direct) {
      addPending.current = false;
      setAdding(false);
      setEditing(null);
    }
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
      mode={adding ? 'add' : direct ? 'direct' : 'edit'} choices={viewModel.categoryChoices} busy={busy} failure={viewModel.writeFailure}
      lineFits={viewModel.changedLineFits} onOpenFullSplit={stageLine}
      onBack={goBack}
      onConfirm={(line) => {
        if (adding) {
          if (addPending.current && viewModel.addChild(line)) {
            addPending.current = false;
            viewModel.clearWriteFailure();
            setAdding(false);
          }
        } else if (direct) {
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
      header={<ScreenHeader eyebrow="Transactions" title={title} description={direct ? 'Adjust how this part of the transaction is recorded.' : record.isSplitParent ? 'Review or change how this transaction is divided.' : 'Divide a transaction without changing its total.'} onBack={goBack} />}
      footer={parent ? (
        <View style={styles.footer}>
          <SplitAllocationStatus balance={viewModel.balance} />
          {parent.isSplitParent ? <ActionButton label="Revert split" variant="danger" disabled={busy}
            onPress={() => { viewModel.clearWriteFailure(); setConfirmRevert(true); }} /> : null}
          <ActionButton label="Save split" busy={busy} disabled={!viewModel.canSave || busy}
            onPress={() => { if (viewModel.canSave && !busy) void finish(viewModel.save); }} />
        </View>
      ) : undefined}
    >
      <View style={styles.content}>
        <TransactionSummaryCard transaction={record} descriptionLabel="Original description" />
        {viewModel.isLoading ? <LoadingSkeleton label="Loading split lines" rows={2} /> : null}
        {viewModel.loadError || viewModel.loadFailure ? (
          <ErrorState title="Couldn’t load the split" error={viewModel.loadFailure ?? viewModel.loadError}
            detail={viewModel.loadError ?? undefined} busy={viewModel.isLoading} onRetry={() => void viewModel.reload()} />
        ) : null}
        {parent ? (
          <>
            <View style={styles.sectionHeading}>
              <View style={styles.sectionTitle}>
                <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Split lines</Text>
                <InformationHelp subject="split lines" document={splitHelp} />
              </View>
              <ActionButton label="Add line" icon="plus" variant="secondary" disabled={busy}
                onPress={() => {
                  if (busy || inFlight.current) return;
                  viewModel.clearWriteFailure();
                  addPending.current = true;
                  setAdding(true);
                }} />
            </View>
            <Panel style={styles.lineGroup}>
              {viewModel.children.map((line, index) => {
                const cents = splitAmountCents(line.amount);
                return (
                  <View key={line.key}>
                    {index > 0 ? <View style={[styles.divider, { backgroundColor: colors.softBorder }]} /> : null}
                    <Pressable accessibilityRole="button" accessibilityLabel={`Edit split line ${index + 1}: ${line.description || 'no description'}`}
                      disabled={busy} accessibilityState={{ disabled: busy }} style={styles.linePanel}
                      onPress={() => { viewModel.clearWriteFailure(); setEditing(line.key); }}>
                      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
                        style={[styles.lineIcon, { backgroundColor: colors.surfaceRaised }]}>
                        <ControlIcon name="category" color={colors.muted} size={24} />
                      </View>
                      <View style={styles.lineCopy}>
                        <Text style={[typography.contentHeading, { color: colors.text }]}>{line.description || 'Enter a description'}</Text>
                        <Text style={[typography.caption, { color: colors.muted }]}>{line.category || 'Choose category'}</Text>
                      </View>
                      <Text style={[styles.total, { color: cents != null && cents > 0 ? colors.text : colors.muted }]}>
                        {cents != null && cents > 0 ? formatMoney(cents / 100) : 'Amount required'}
                      </Text>
                      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                        <ControlIcon name="chevron-right" color={colors.muted} size={16} />
                      </View>
                    </Pressable>
                    {viewModel.children.length > 2 ? (
                      <View style={styles.remove}>
                        <ActionButton label={`Remove line ${index + 1}`} variant="text" disabled={busy} onPress={() => viewModel.removeChild(line.key)} />
                      </View>
                    ) : null}
                  </View>
                );
              })}
            </Panel>
            <Text style={[typography.body, { color: colors.muted }]}>
              The original bank record stays visible. Budgets, reports and insights use the split lines.
            </Text>
            {viewModel.splitConflict ? <EmptyState icon="split" title="This transaction already has a split"
              message="Return to the ledger and reopen the transaction to see its saved split lines."
              actionLabel={backActionLabel} onAction={() => { refreshOrigin(originRouteKey); goBack(); }} /> : null}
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
  sectionHeading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  sectionTitle: { flexDirection: 'row', alignItems: 'center', flexShrink: 1 },
  lineGroup: { paddingVertical: 0 },
  divider: { height: StyleSheet.hairlineWidth },
  linePanel: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.md, minHeight: 52 },
  lineIcon: { width: 36, height: 36, borderRadius: radius.sm, justifyContent: 'center', alignItems: 'center', flexShrink: 0 },
  lineCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  total: { ...typography.compactLabel, flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
  remove: { alignItems: 'flex-end' },
  footer: { gap: spacing.sm },
});
