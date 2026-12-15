import { useIsFocused } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Panel } from '../../../../shared/components/Panel';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionActionsViewModel } from '../../viewmodels/useTransactionActionsViewModel';
import { absoluteAmountFor, formatDate, formatMoney } from '../../viewmodels/transactionFormatting';
import { TransactionCheckBox } from '../components/TransactionCheckBox';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionActionsViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Actions'>;
  transaction: TransactionRecord;
}

type RevertTarget = 'description' | 'category' | null;

export function TransactionActionsView({ client, navigation, transaction }: TransactionActionsViewProps) {
  const { colors } = useAppTheme();
  const focused = useIsFocused();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionActionsViewModel(client, transaction);
  const [revertTarget, setRevertTarget] = useState<RevertTarget>(null);
  const [applyToMatching, setApplyToMatching] = useState(false);

  const openRevertConfirmation = (target: Exclude<RevertTarget, null>) => {
    setApplyToMatching(false);
    setRevertTarget(target);
  };

  const closeSheet = () => {
    if (revertTarget) {
      setRevertTarget(null);
    } else {
      navigation.goBack();
    }
  };

  const confirmRevert = async () => {
    const succeeded = revertTarget === 'description'
      ? await viewModel.revertDescription(applyToMatching)
      : revertTarget === 'category'
        ? await viewModel.revertCategory(applyToMatching)
        : false;

    if (succeeded) {
      setRevertTarget(null);
      navigation.goBack();
    }
  };

  const confirmationTitle = revertTarget === 'description' ? 'Revert description?' : 'Revert category?';
  const confirmationCopy = revertTarget === 'description'
    ? 'The original bank description will be restored.'
    : 'The provider category will be restored.';

  return (
    <BottomSheet
      dismissible={!viewModel.isLoading}
      footer={revertTarget ? (
        <ConfirmationActions
          busy={viewModel.isLoading}
          confirmLabel="Revert"
          danger
          onCancel={() => setRevertTarget(null)}
          onConfirm={() => void confirmRevert()}
        />
      ) : undefined}
      onClose={closeSheet}
      subtitle={revertTarget ? confirmationCopy : undefined}
      title={revertTarget ? confirmationTitle : 'Transaction actions'}
      visible={focused}
    >
      {revertTarget ? (
        <TransactionCheckBox
          label="Apply to all matching transactions"
          onChange={setApplyToMatching}
          styles={styles}
          value={applyToMatching}
        />
      ) : (
        <>
          <Panel style={layout.summary}>
            <View style={layout.summaryRow}>
              <Text style={[layout.description, { color: colors.text }]}>{viewModel.effectiveDescription}</Text>
              <Text style={[layout.amount, { color: (transaction.moneyIn ?? 0) > 0 ? colors.positive : colors.text }]}>{(transaction.moneyIn ?? 0) > 0 ? '+' : '−'}{formatMoney(absoluteAmountFor(transaction))}</Text>
            </View>
            <Text style={[layout.meta, { color: colors.muted }]}>
              {formatDate(transaction.date)} · {transaction.provider} · {transaction.accountNumber}
            </Text>
          </Panel>
          <SheetAction icon="split" label="Split transaction" hint="Divide this bank record into children" onPress={() => navigation.navigate('Split', { transaction })} />
          <SheetAction icon="history" label="Override history" hint="Review recorded category and description changes" onPress={() => navigation.navigate('OverrideHistory', { transaction })} />
          <SheetAction icon="edit" label="Edit description" hint="Change this transaction’s description" onPress={() => navigation.navigate('EditDescription', { transaction })} />
          <SheetAction icon="undo" label="Revert description" hint="Restore the original bank description" onPress={() => openRevertConfirmation('description')} />
          <SheetAction icon="category" label="Edit category" hint="Choose a transaction category" onPress={() => navigation.navigate('ChangeCategory', { transaction })} />
          <SheetAction icon="undo" label="Revert category" hint="Restore the provider category" onPress={() => openRevertConfirmation('category')} />
        </>
      )}
      {viewModel.error ? <Text style={[layout.error, { color: colors.error }]}>{viewModel.error}</Text> : null}
    </BottomSheet>
  );
}

const layout = StyleSheet.create({
  summary: { marginBottom: spacing.md },
  summaryRow: { alignItems: 'flex-start', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  description: { ...typography.body, flexGrow: 1, flexShrink: 1, fontWeight: '800' },
  amount: { ...typography.body, fontWeight: '800' },
  meta: { ...typography.caption, marginTop: spacing.xs },
  error: { ...typography.caption, marginTop: spacing.sm },
});
