import { TransactionSheetAction } from './TransactionSheetAction';
import { TransactionMatchPanel } from './TransactionMatchPanel';
import { useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { Panel } from '../../../../shared/components/Panel';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import type { TransactionSplit } from '../../models/TransactionSplit';
import { loadTransactionSplit } from '../../viewmodels/transactionSplitLoading';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { availableTransactionActions, transactionActionDestination, TransactionAction, TransactionActionRoute } from '../../viewmodels/transactionActions';
import { useTransactionActionsViewModel } from '../../viewmodels/useTransactionActionsViewModel';
import { useTransactionRequestState } from '../../viewmodels/useTransactionRequestState';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, ledgerRowKey, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import type { TransactionChangeKind } from '../TransactionChanges';

interface TransactionActionSheetProps {
  client: ITransactionsApiClient;
  visible?: boolean;
  transaction: TransactionRecord;
  onClose: () => void;
  onNavigate: (route: TransactionActionRoute, transaction: TransactionRecord, split?: TransactionSplit) => void;
  onUpdated: (transaction: TransactionRecord, kind: TransactionChangeKind) => void;
}

type SheetPage = 'actions' | 'lines' | 'revertDescription' | 'revertCategory';

export function TransactionActionSheet({ client, transaction, visible = true, onClose, onNavigate, onUpdated }: TransactionActionSheetProps) {
  const { colors } = useAppTheme();
  const [selected, setSelected] = useState(transaction);
  const [page, setPage] = useState<SheetPage>('actions');
  const [matching, setMatching] = useState(false);
  const [split, setSplit] = useState<TransactionSplit>();
  const lines = split?.lines ?? [];
  const request = useTransactionRequestState();
  const viewModel = useTransactionActionsViewModel(client, selected);
  const busy = useRef(false);
  const name = selected.nameOverride || selected.descriptionOverride || selected.description;
  const amount = ledgerAmount(selected);
  const signedAmount = amount.amount == null ? '—' : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);
  const isRevert = page === 'revertDescription' || page === 'revertCategory';
  const isBusy = viewModel.isLoading || request.isLoading;

  const openLines = async () => {
    if (busy.current) {
      return;
    }
    busy.current = true;
    setPage('lines');
    const result = await request.run((signal) => loadTransactionSplit(client, selected, signal));
    if (result) {
      setSplit(result);
    }
    busy.current = false;
  };

  const handleAction = (action: TransactionAction) => {
    const destination = transactionActionDestination(action, selected);
    if (destination) {
      onNavigate(destination.route, destination.transaction, destination.route === 'Split' ? split : undefined);
    } else if (action === 'splitLines') {
      void openLines();

    } else if (action === 'revertDescription' || action === 'revertCategory') {
      setMatching(false);
      setPage(action);
    }
  };

  const confirmRevert = async () => {
    if (busy.current || !isRevert) {
      return;
    }
    busy.current = true;
    try {
      const kind = page === 'revertDescription' ? 'description' : 'category';
      const updated = await (kind === 'description'
        ? viewModel.revertDescription(matching)
        : viewModel.revertCategory(matching));
      if (updated) {
        onUpdated(updated, kind);
        onClose();
      }
    } finally {
      busy.current = false;
    }
  };

  const backToActions = () => setPage('actions');

  if (!visible) return null;

  if (page === 'revertCategory') {
    const cancel = () => {
      if (!busy.current) {
        onClose();
      }
    };
    return (
      <ConfirmationSheet
        visible title="Revert category?" subtitle={name + ' · ' + selected.provider + '\nRestore the original provider category.'}
        confirmLabel="Revert category" danger busy={isBusy} onCancel={cancel} onConfirm={() => void confirmRevert()}
      >
        <SelectablePanel multiple label="Also revert matching transactions"
          description="Leave off to change only this transaction."
          selected={matching} onPress={() => { if (!busy.current) setMatching(!matching); }} />
        {viewModel.error ? <FeedbackNotice title="Couldn’t revert the category" message="Please try again." /> : null}
      </ConfirmationSheet>
    );
  }
  const actions = page === 'actions' ? availableTransactionActions(selected) : [];
  const recordActions = actions.filter((action) => action === 'history' || action === 'details');
  const managementActions = actions.filter((action) => action !== 'history' && action !== 'details');
  const importedDescription = selected.originalDescription || selected.description;
  const accountSuffix = ledgerAccountSuffix(selected.accountNumber);
  const dateAndAccount = [formatDate(selected.date), accountSuffix].filter(Boolean).join(' · ');

  function renderActionGroup(heading: string, group: TransactionAction[]) {
    if (!group.length) return null;

    return (
      <View style={layout.section}>
        <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.muted }]}>{heading}</Text>
        <Panel style={layout.groupCard}>
          {group.map((action, index) => (
            <View key={action}>
              {index > 0 ? <View style={[layout.divider, { backgroundColor: colors.softBorder }]} /> : null}
              <SheetAction {...actionLabels[action]} style={layout.actionRow}
                label={action === 'split' && selected.isSplitParent ? 'Manage split'
                  : action === 'name' && selected.nameOverride ? 'Edit transaction name' : actionLabels[action].label}
                onPress={() => handleAction(action)} />
            </View>
          ))}
        </Panel>
      </View>
    );
  }

  const title = page === 'lines' ? 'Split lines'
    : page === 'revertDescription' ? 'Revert description?'
    : 'Transaction actions';

  return (
    <BottomSheet visible title={title} dismissible={!isBusy}
      onClose={() => { if (page === 'lines') { backToActions(); } else { onClose(); } }}
      subtitle={page === 'revertDescription' ? name + ' · ' + selected.provider + '\nRestore the original bank description.'
        : undefined}
      footer={isRevert ? (
        <SheetConfirmationAction busy={isBusy} confirmLabel="Revert description" danger onConfirm={() => void confirmRevert()} />
      ) : page !== 'actions' ? <ActionButton label="Back to actions" variant="secondary" onPress={backToActions} /> : undefined}
    >
      {page === 'actions' ? (
        <View style={layout.stack}>
          <TransactionMatchPanel transaction={selected} style={layout.summary}>
            <View style={layout.summaryRow}>
              <View style={layout.identity}>
                <BankProviderIcon provider={selected.provider} />
                <View style={layout.providerCopy}>
                  <Text style={[typography.contentHeading, { color: colors.text }]}>{bankProviderPresentation(selected.provider).label}</Text>
                  <Text style={[typography.caption, { color: colors.muted }]}>{dateAndAccount}</Text>
                </View>
              </View>
              <Text style={[layout.amount, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
            </View>
            <View style={[layout.divider, { backgroundColor: colors.softBorder }]} />
            <View style={layout.description}>
              <Text style={[typography.caption, { color: colors.muted }]}>Imported description</Text>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{importedDescription}</Text>
            </View>
            {name !== importedDescription ? (
              <View style={layout.description}>
                <Text style={[typography.caption, { color: colors.muted }]}>{selected.nameOverride ? 'Transaction name' : 'Edited description'}</Text>
                <Text style={[typography.body, { color: colors.text }]}>{name}</Text>
              </View>
            ) : null}
            {selected.fee != null || (selected.balance != null && selected.accountNumber) ? (
              <>
                <View style={[layout.divider, { backgroundColor: colors.softBorder }]} />
                {selected.fee != null ? (
                  <View style={layout.financialRow}>
                    <Text style={[typography.caption, { color: colors.muted }]}>Fee</Text>
                    <Text style={[layout.amount, { color: colors.text }]}>{formatMoney(selected.fee)}</Text>
                  </View>
                ) : null}
                {selected.balance != null && selected.accountNumber ? (
                  <View style={layout.financialRow}>
                    <Text style={[typography.caption, { color: colors.muted }]}>Balance</Text>
                    <Text style={[layout.amount, { color: colors.text }]}>{formatMoney(selected.balance)}</Text>
                  </View>
                ) : null}
              </>
            ) : null}
          </TransactionMatchPanel>
          {renderActionGroup('Manage transaction', managementActions)}
          {renderActionGroup('Activity and details', recordActions)}
          {selected !== transaction ? <ActionButton label="Back to split parent" variant="secondary" onPress={() => setSelected(transaction)} /> : null}
        </View>
      ) : page === 'lines' ? (
        <>
          {request.isLoading ? <Text style={[typography.body, { color: colors.muted }]}>Loading split lines…</Text> : null}
          {request.error ? <FeedbackNotice title="Couldn’t load split lines" message={request.error} actionLabel="Try again" onAction={() => void openLines()} /> : null}
          {!request.isLoading && !request.error && lines.length === 0 ? <Text style={[typography.body, { color: colors.muted }]}>No split lines were found.</Text> : null}
          {!request.isLoading && !request.error ? lines.map((line) => {
            const value = ledgerAmount(line);
            const sign = value.direction === 'in' ? '+' : value.direction === 'out' ? '−' : '';
            return <TransactionSheetAction transaction={line} key={ledgerRowKey(line)} label={line.nameOverride || line.descriptionOverride || line.description}
              value={{ label: sign + formatMoney(value.amount), color: transactionAmountColor(value.direction, colors) }}
              onPress={() => { setSelected(line); backToActions(); }} />;
          }) : null}
        </>
      ) : (
        <SelectablePanel multiple label="Also revert matching transactions"
          description="Leave off to revert only this transaction. Matches use the original description and category."
          selected={matching} onPress={() => setMatching(!matching)} />
      )}
      {isRevert && viewModel.error ? <FeedbackNotice title="Couldn’t revert the override" message="Please try again." /> : null}
    </BottomSheet>
  );
}

const actionLabels = {
  split: { icon: 'split', label: 'Split transaction' },
  editSplitLine: { icon: 'edit', label: 'Edit split line' },
  splitLines: { icon: 'receipt', label: 'Open a split line' },
  name: { icon: 'edit', label: 'Name transaction' },
  description: { icon: 'edit', label: 'Edit description' },
  category: { icon: 'category', label: 'Edit category' },
  history: { icon: 'history', label: 'Override history' },
  details: { icon: 'info', label: 'Transaction details' },
  revertDescription: { icon: 'undo', label: 'Revert description' },
  revertCategory: { icon: 'undo', label: 'Revert category' },
} as const;

const layout = StyleSheet.create({
  stack: { gap: spacing.md },
  section: { gap: spacing.sm },
  summary: { gap: spacing.sm },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  identity: { flexDirection: 'row', alignItems: 'center', flexGrow: 1, flexShrink: 1, flexBasis: 150, gap: spacing.sm },
  providerCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  amount: { ...typography.contentHeading, marginLeft: 'auto', maxWidth: '100%', textAlign: 'right', fontVariant: ['tabular-nums'] },
  description: { gap: spacing.xs },
  divider: { height: StyleSheet.hairlineWidth },
  financialRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  groupCard: { paddingHorizontal: spacing.sm, paddingVertical: 0 },
  actionRow: { marginBottom: 0, borderWidth: 0, backgroundColor: 'transparent' },
});
