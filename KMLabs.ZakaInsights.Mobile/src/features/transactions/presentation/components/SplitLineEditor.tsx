import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import type { LoadFailure } from '../../../../shared/feedback/LoadController';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { replaceSplitLine, splitAmountCents, splitBalance, splitDraftChanged, splitLineRequest, type SplitDraftLine } from '../../viewmodels/transactionSplitDraft';
import type { FilterCategoryChoices } from '../../viewmodels/transactionFilterCategories';
import { ProviderCategorySelector } from './ProviderCategorySelector';
import { SplitAllocationStatus } from './SplitAllocationStatus';
import { TransactionSummaryCard } from './TransactionSummaryCard';

interface SplitLineEditorProps {
  line: SplitDraftLine;
  lines: readonly SplitDraftLine[];
  parent: TransactionRecord;
  parentAmount: number;
  mode: 'add' | 'edit' | 'direct';
  choices: FilterCategoryChoices;
  busy: boolean;
  failure: LoadFailure | null;
  lineFits: (line: SplitDraftLine) => boolean;
  onBack: () => void;
  onConfirm: (line: SplitDraftLine) => void;
  onOpenFullSplit: (line: SplitDraftLine) => void;
}

export function SplitLineEditor({
  line, lines, parent, parentAmount, choices, mode, busy, failure, lineFits, onBack, onConfirm, onOpenFullSplit,
}: SplitLineEditorProps) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState(line);
  const amount = splitAmountCents(draft.amount);
  const valid = splitLineRequest(draft) !== null;
  const adding = mode === 'add';
  const direct = mode === 'direct';
  const fits = !direct || lineFits(draft);
  const changed = adding || splitDraftChanged([draft], [line]);
  const canApply = valid && changed && fits && !busy;
  const previewLines = adding ? [...lines, draft] : direct
    ? lines.map((item) => item.key === draft.key ? draft : item)
    : replaceSplitLine(lines, draft, parentAmount);
  const preview = splitBalance(previewLines, parentAmount);

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title={adding ? 'Add split line' : 'Edit split line'}
        description={adding ? 'Enter the details for this part of the transaction.' : 'Update the details for this part of the transaction.'}
        onBack={busy ? undefined : onBack} />}
      footer={<View style={styles.footer}>
        <SplitAllocationStatus balance={preview} />
        {direct ? <ActionButton label="Open full split" variant="secondary" disabled={busy}
          onPress={() => onOpenFullSplit(draft)} /> : null}
        <ActionButton label={adding ? 'Add line' : direct ? 'Save line' : 'Apply line'} busy={busy}
          disabled={!canApply} onPress={() => { if (canApply) onConfirm(draft); }} />
      </View>}
    >
      <View style={styles.fields}>
        <TransactionSummaryCard transaction={parent} descriptionLabel="Original description" />
        <TextField label="Description" placeholder="Enter a description" value={draft.description}
          maxLength={500} disabled={busy} onChangeText={(description) => setDraft((value) => ({ ...value, description }))}
          trailing={draft.description ? <Pressable accessibilityRole="button" accessibilityLabel="Clear description" hitSlop={10}
            disabled={busy} onPress={() => setDraft((value) => ({ ...value, description: '' }))}>
            <ControlIcon name="close" size={16} color={colors.muted} />
          </Pressable> : undefined} />
        <TextField label="Amount" placeholder={formatMoney(0)} value={draft.amount} keyboardType="decimal-pad"
          error={draft.amount.trim() && (amount === null || amount <= 0) ? 'Enter a positive amount.' : undefined}
          disabled={busy} onChangeText={(text) => setDraft((value) => ({ ...value, amount: text }))} />
        <ProviderCategorySelector label="Category" provider={parent.provider} choices={choices}
          category={draft.category || undefined} valueWhenEmpty="Select a category" disabled={busy}
          onChange={(category) => setDraft((value) => ({ ...value, category }))} />
        {direct && valid && !fits ? <FeedbackNotice tone="warning" title="The split would no longer balance"
          message="Open the full split to adjust the other lines." /> : (
          <Text style={[typography.body, { color: colors.muted }]}>
            {direct ? 'All split lines must add up to the original amount.' : 'Changes take effect when you save the full split.'}
          </Text>
        )}
        {failure ? <FeedbackNotice title="Couldn’t save the split line" message={loadFailureCopy(failure, false)} /> : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  fields: { gap: spacing.md },
  footer: { gap: spacing.sm },
});
