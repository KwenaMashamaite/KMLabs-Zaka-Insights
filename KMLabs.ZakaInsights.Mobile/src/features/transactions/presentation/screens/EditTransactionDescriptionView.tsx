import { TransactionMatchPanel } from '../components/TransactionMatchPanel';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { ledgerAccountSuffix, ledgerAmount, transactionAmountColor } from '../../viewmodels/transactionLedgerPresentation';
import { useEditTransactionDescriptionViewModel } from '../../viewmodels/useEditTransactionDescriptionViewModel';
import { useTransactionChanges } from '../TransactionChanges';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';

interface EditTransactionDescriptionViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'EditDescription'>;
  transaction: TransactionRecord;
  originRouteKey: string;
}

export function EditTransactionDescriptionView({ client, navigation, transaction, originRouteKey }: EditTransactionDescriptionViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useEditTransactionDescriptionViewModel(client, transaction);
  const { publish } = useTransactionChanges();
  const saving = useRef(false);
  const amount = ledgerAmount(transaction);
  const signedAmount = amount.amount == null ? '—'
    : (amount.direction === 'in' ? '+' : amount.direction === 'out' ? '−' : '') + formatMoney(amount.amount);

  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (saving.current) {
      event.preventDefault();
    }
  }), [navigation]);

  const save = async () => {
    if (saving.current) {
      return;
    }
    saving.current = true;
    try {
      const updated = await viewModel.save();
      if (updated) {
        publish(originRouteKey, updated);
        saving.current = false;
        navigation.goBack();
      }
    } finally {
      saving.current = false;
    }
  };

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title="Edit description" description="Replace the imported description with one you recognise." subtitle={transaction.provider}
        onBack={() => { if (!saving.current) { navigation.goBack(); } }} />}
      footer={<ConfirmationActions confirmLabel="Save description" busy={viewModel.isLoading}
        onCancel={() => navigation.goBack()} onConfirm={() => void save()} />}
    >
      <TransactionMatchPanel transaction={transaction} style={local.summary}>
        <View style={local.summaryRow}>
          <Text style={[local.name, { color: colors.text }]}>{transaction.nameOverride || transaction.descriptionOverride || transaction.description}</Text>
          <Text style={[local.amount, { color: transactionAmountColor(amount.direction, colors) }]}>{signedAmount}</Text>
        </View>
        <Text style={[typography.caption, { color: colors.muted }]}>
          {[formatDate(transaction.date), transaction.provider, ledgerAccountSuffix(transaction.accountNumber)].filter(Boolean).join(' · ')}
        </Text>
      </TransactionMatchPanel>
      <View style={local.details}>
        {[
          ['Original description', transaction.originalDescription || transaction.description],
          ['Current category', transaction.categoryOverride || transaction.category || 'Uncategorised'],
        ].map(([label, value]) => (
          <View key={label} style={local.detailRow}>
            <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
            <Text style={[local.detailValue, { color: colors.text }]}>{value}</Text>
          </View>
        ))}
      </View>
      <View style={local.field}>
        <TextField label="New description" placeholder="Enter a description" value={viewModel.description}
          onChangeText={viewModel.setDescription} disabled={viewModel.isLoading} error={viewModel.validationError ?? undefined}
          multiline inputStyle={local.input} />
      </View>
      <View style={local.field}>
        <SelectablePanel multiple label="Matching existing transactions"
          description="Leave off to update only this transaction. Matches use the original description and category."
          selected={viewModel.applyToMatching} onPress={() => viewModel.setApplyToMatching(!viewModel.applyToMatching)} />
      </View>
      {viewModel.failure ? (
        <View style={local.field}>
          <FeedbackNotice title="Couldn’t save this change" message={loadFailureCopy(viewModel.failure, false)} />
        </View>
      ) : null}
    </Screen>
  );
}

const local = StyleSheet.create({
  summary: { gap: spacing.xs },
  summaryRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.sm },
  name: { ...typography.contentHeading, flexGrow: 1, flexShrink: 1 },
  amount: { ...typography.contentHeading },
  details: { gap: spacing.sm, marginTop: spacing.md },
  detailRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
  detailValue: { ...typography.body, flexShrink: 1, fontWeight: '700' },
  field: { marginTop: spacing.lg },
  input: { minHeight: 48 },
});
