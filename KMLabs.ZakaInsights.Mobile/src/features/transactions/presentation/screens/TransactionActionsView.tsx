import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Modal, Pressable, ScrollView, StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useTransactionActionsViewModel } from '../../viewmodels/useTransactionActionsViewModel';
import { formatMoney, formatShortDate } from '../../viewmodels/transactionFormatting';
import { TransactionCheckBox } from '../components/TransactionCheckBox';
import { TransactionTabs } from '../components/TransactionTabs';
import { TransactionStyles, createTransactionStyles } from '../transactionStyles';

interface TransactionActionsViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'Actions'>;
  transaction: TransactionRecord;
}

type RevertTarget = 'description' | 'category' | null;

function ActionItem({ icon, label, hint, onPress, styles }: { icon: string; label: string; hint: string; onPress: () => void; styles: TransactionStyles }) {
  return <Pressable accessibilityRole="button" onPress={onPress} style={styles.actionSheetRow}><View style={styles.actionRowIcon}><Text style={styles.actionIcon}>{icon}</Text><View style={{ flex: 1 }}><Text style={styles.actionLabel}>{label}</Text><Text style={styles.actionHint}>{hint}</Text></View></View><Text style={styles.actionChevron}>›</Text></Pressable>;
}

export function TransactionActionsView({ client, navigation, transaction }: TransactionActionsViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const viewModel = useTransactionActionsViewModel(client, transaction);
  const [revertTarget, setRevertTarget] = useState<RevertTarget>(null);
  const [applyToMatching, setApplyToMatching] = useState(false);

  const openRevertConfirmation = (target: Exclude<RevertTarget, null>) => {
    setApplyToMatching(false);
    setRevertTarget(target);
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

  return <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
    <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
    <View style={styles.actionSheetScreen}>
      <ScrollView contentContainerStyle={styles.dimmedLedger} scrollEnabled={false}>
        <Text style={styles.eyebrow}>Transactions</Text>
        <Text style={styles.title}>Transactions</Text>
        <Text style={styles.subtitle}>Selected transaction</Text>
        <View style={styles.section}><TransactionTabs styles={styles} active="transactions" onChange={() => undefined} /></View>
        <View style={styles.transactionCard}><View style={styles.transactionCardHeader}><Text style={styles.transactionDescription}>{viewModel.effectiveDescription}</Text><Text style={styles.transactionAmount}>{formatMoney(viewModel.amount)}</Text></View><Text style={styles.transactionMeta}>{viewModel.effectiveCategory} · {transaction.accountNumber}</Text></View>
      </ScrollView>
      <Pressable accessibilityLabel="Close transaction actions" onPress={() => navigation.goBack()} style={styles.sheetBackdrop} />
      <View style={styles.mobileActionSheet}>
        <View style={styles.sheetHandle} />
        <View style={styles.selectedTransactionSummary}>
          <Text style={styles.selectedTransactionEyebrow}>{formatShortDate(transaction.date)} · {transaction.provider}</Text>
          <Text style={styles.selectedTransactionTitle}>{viewModel.effectiveDescription}</Text>
          <Text style={styles.selectedTransactionMeta}>{viewModel.effectiveCategory} · {formatMoney(viewModel.amount)}{transaction.fee ? ` · ${formatMoney(Math.abs(transaction.fee))} fee` : ''}</Text>
        </View>
        <View style={styles.actionList}>
          <ActionItem icon="⇄" label="Split transaction" hint="Divide this bank record into children" onPress={() => navigation.navigate('Split', { transaction })} styles={styles} />
          <ActionItem icon="↪" label="Override history" hint="Review recorded category and description changes" onPress={() => navigation.navigate('OverrideHistory', { transaction })} styles={styles} />
          <ActionItem icon="✎" label="Edit description" hint="Change this transaction’s description" onPress={() => navigation.navigate('EditDescription', { transaction })} styles={styles} />
          <ActionItem icon="↩" label="Revert description" hint="Restore the original bank description" onPress={() => openRevertConfirmation('description')} styles={styles} />
          <ActionItem icon="▣" label="Edit category" hint="Choose a transaction category" onPress={() => navigation.navigate('ChangeCategory', { transaction })} styles={styles} />
          <ActionItem icon="↩" label="Revert category" hint="Restore the provider category" onPress={() => openRevertConfirmation('category')} styles={styles} />
        </View>
        {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
      </View>
    </View>
    <Modal animationType="fade" transparent visible={revertTarget !== null} onRequestClose={() => setRevertTarget(null)}>
      <Pressable onPress={() => setRevertTarget(null)} style={styles.modalBackdrop}>
        <Pressable onPress={(event) => event.stopPropagation()} style={styles.confirmationCard}>
          <Text style={styles.confirmationTitle}>{revertTarget === 'description' ? 'Revert description?' : 'Revert category?'}</Text>
          <Text style={styles.confirmationCopy}>{revertTarget === 'description' ? 'The original bank description will be restored.' : 'The provider category will be restored.'}</Text>
          <TransactionCheckBox label="Apply to all matching transactions" styles={styles} value={applyToMatching} onChange={setApplyToMatching} />
          {viewModel.error ? <Text style={[styles.helper, styles.errorCopy]}>{viewModel.error}</Text> : null}
          <View style={styles.footerActions}><Pressable onPress={() => setRevertTarget(null)} style={[styles.button, styles.secondaryButton]}><Text style={styles.secondaryButtonText}>Cancel</Text></Pressable><Pressable disabled={viewModel.isLoading} onPress={() => void confirmRevert()} style={[styles.button, styles.primaryButton, viewModel.isLoading && styles.disabledButton]}><Text style={styles.primaryButtonText}>Revert</Text></Pressable></View>
        </Pressable>
      </Pressable>
    </Modal>
  </SafeAreaView>;
}
