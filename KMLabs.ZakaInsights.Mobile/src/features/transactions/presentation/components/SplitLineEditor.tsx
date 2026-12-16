import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { LoadFailure } from '../../../../shared/feedback/LoadController';
import { spacing } from '../../../../theme/layoutTokens';
import { TransactionRecord } from '../../models/TransactionApiTypes';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { splitAmountCents, splitLineRequest, SplitDraftLine } from '../../viewmodels/transactionSplitDraft';
import { ProviderCategorySelector } from './ProviderCategorySelector';

interface SplitLineEditorProps {
  line: SplitDraftLine;
  parent: TransactionRecord;
  parentAmount: number;
  options: string[];
  direct: boolean;
  busy: boolean;
  failure: LoadFailure | null;
  lineFits: (line: SplitDraftLine) => boolean;
  onCancel: () => void;
  onConfirm: (line: SplitDraftLine) => void;
  onOpenFullSplit: (line: SplitDraftLine) => void;
}

export function SplitLineEditor({
  line, parent, parentAmount, options, direct, busy, failure, lineFits, onCancel, onConfirm, onOpenFullSplit,
}: SplitLineEditorProps) {
  const [draft, setDraft] = useState(line);
  const amount = splitAmountCents(draft.amount);
  const valid = splitLineRequest(draft) !== null;
  const fits = !direct || lineFits(draft);
  const name = parent.nameOverride || parent.descriptionOverride || parent.description;

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title="Edit split line" description="Adjust the description, category and amount for this part of the transaction." subtitle={name + ' · ' + parent.provider} onBack={onCancel} />}
      footer={<ConfirmationActions confirmLabel={direct ? 'Save line' : 'Apply line'} busy={busy}
        confirmDisabled={!valid || !fits} onCancel={onCancel} onConfirm={() => onConfirm(draft)} />}
    >
      <View style={styles.fields}>
        <TextField label="Description" placeholder="Enter a description" value={draft.description}
          maxLength={500} disabled={busy} onChangeText={(description) => setDraft((value) => ({ ...value, description }))} />
        <TextField label="Amount" placeholder="0.00" value={draft.amount} keyboardType="decimal-pad"
          error={draft.amount.trim() && (amount === null || amount <= 0) ? 'Enter a positive amount with up to two decimal places.' : undefined}
          disabled={busy} onChangeText={(text) => setDraft((value) => ({ ...value, amount: text }))} />
        <ProviderCategorySelector label="Category" provider={parent.provider} options={options}
          category={draft.category || undefined} valueWhenEmpty="Choose a category" disabled={busy}
          onChange={(category) => setDraft((value) => ({ ...value, category }))} />
        <FeedbackNotice tone={valid && !fits ? 'warning' : 'info'} title={`Parent transaction · ${formatMoney(parentAmount)}`}
          message={valid && !fits
            ? 'Changing this line would unbalance the split. Open the full split to adjust the other lines.'
            : direct ? 'All split lines must add up to this amount.' : 'Your changes are applied when you save the full split.'} />
        {failure ? <FeedbackNotice title="Couldn’t save the split line" message={loadFailureCopy(failure, false)} /> : null}
        {direct ? <ActionButton label="Open full split" variant="secondary" disabled={busy} onPress={() => onOpenFullSplit(draft)} /> : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({ fields: { gap: spacing.md } });
