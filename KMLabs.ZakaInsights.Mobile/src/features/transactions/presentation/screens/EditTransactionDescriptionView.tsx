import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useEditTransactionDescriptionViewModel } from '../../viewmodels/useEditTransactionDescriptionViewModel';
import { TransactionSummaryCard } from '../components/TransactionSummaryCard';
import { useTransactionChanges } from '../TransactionChanges';

interface EditTransactionDescriptionViewProps {
  client: ITransactionsApiClient;
  navigation: Pick<NativeStackNavigationProp<TransactionStackParamList, 'EditDescription'>, 'goBack' | 'addListener'>;
  transaction: TransactionRecord;
  originRouteKey: string;
}

const scopes = [
  { applyToMatching: false, label: 'This transaction only', hint: undefined },
  { applyToMatching: true, label: 'All matching transactions', hint: 'Existing transactions with the same original description and category.' },
] as const;

export function EditTransactionDescriptionView({ client, navigation, transaction, originRouteKey }: EditTransactionDescriptionViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useEditTransactionDescriptionViewModel(client, transaction);
  const { publish } = useTransactionChanges();
  const saving = useRef(false);
  const currentCategory = transaction.categoryOverride || transaction.category || 'Uncategorised';

  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (saving.current) {
      event.preventDefault();
    }
  }), [navigation]);

  const save = async () => {
    if (saving.current || !viewModel.canSave) {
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
      header={<ScreenHeader eyebrow="Transactions" title="Edit description" description="Replace the imported description with one you recognise."
        onBack={() => { if (!saving.current) navigation.goBack(); }} />}
      footer={<ActionButton label="Save description" variant="primary" busy={viewModel.isLoading}
        disabled={!viewModel.canSave || viewModel.isLoading} onPress={() => void save()} />}
    >
      <View style={styles.content}>
        <TransactionSummaryCard transaction={transaction} descriptionLabel="Original description"
          currentCategory={currentCategory} categoryPlacement="inline" />
        <TextField label="New description" placeholder="Enter a description" value={viewModel.description}
          onChangeText={viewModel.setDescription} disabled={viewModel.isLoading} error={viewModel.validationError ?? undefined}
          multiline inputStyle={styles.input}
          trailing={viewModel.description ? <Pressable accessibilityRole="button" accessibilityLabel="Clear description" hitSlop={10}
            disabled={viewModel.isLoading} onPress={() => { if (!saving.current) viewModel.setDescription(''); }}>
            <ControlIcon name="close" size={16} color={colors.muted} />
          </Pressable> : undefined} />
        <View style={styles.scope} accessibilityRole="radiogroup" accessibilityLabel="Apply to">
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Apply to</Text>
          <Panel style={styles.scopeCard}>
            {scopes.map(({ applyToMatching, label, hint }, index) => {
              const checked = viewModel.applyToMatching === applyToMatching;
              return (
                <View key={label}>
                  {index > 0 ? <View style={[styles.divider, { backgroundColor: colors.softBorder }]} /> : null}
                  <Pressable accessibilityRole="radio" accessibilityLabel={label} accessibilityHint={hint}
                    accessibilityState={{ checked, disabled: viewModel.isLoading }} disabled={viewModel.isLoading}
                    onPress={() => { if (!saving.current) viewModel.setApplyToMatching(applyToMatching); }}
                    style={({ pressed }) => [styles.scopeRow, pressed && { opacity: 0.75 }]}>
                    <SelectionMark selected={checked} />
                    <View style={styles.scopeCopy}>
                      <Text style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
                      {hint ? <Text style={[typography.caption, { color: colors.muted }]}>{hint}</Text> : null}
                    </View>
                  </Pressable>
                </View>
              );
            })}
          </Panel>
        </View>
        {viewModel.failure ? <FeedbackNotice title="Couldn’t save this change" message={loadFailureCopy(viewModel.failure, false)} /> : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  input: { minHeight: 48 },
  scope: { gap: spacing.sm },
  scopeCard: { paddingVertical: 0 },
  scopeRow: { flexDirection: 'row', alignItems: 'center', minHeight: 52, paddingVertical: spacing.sm, gap: spacing.md },
  scopeCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  divider: { height: StyleSheet.hairlineWidth },
});
