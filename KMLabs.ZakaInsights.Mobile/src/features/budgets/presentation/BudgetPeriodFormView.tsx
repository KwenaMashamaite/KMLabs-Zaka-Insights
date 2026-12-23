import type { BudgetPeriodOption } from '../models/BudgetPeriodOption';
import { SheetActionFooter } from '../../../shared/components/SheetActionFooter';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { Keyboard, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectField } from '../../../shared/components/SelectField';
import { Toggle } from '../../../shared/components/Toggle';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { Budget } from '../models/Budget';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatLongMonth } from '../viewmodels/budgetFormatting';
import { parseBudgetPeriodAmount, recurringItemDraft } from '../viewmodels/budgetPeriodRules';
import { useBudgetPeriodViewModel } from '../viewmodels/useBudgetPeriodViewModel';
import { getBudgetKey } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { BudgetMonthPicker } from './components/BudgetMonthPicker';

interface BudgetPeriodFormViewProps {
  budget?: Budget;
  budgets: BudgetPeriodOption[];
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetPeriodForm'>;
}

export function BudgetPeriodFormView({ budget, budgets, client, navigation }: BudgetPeriodFormViewProps) {
  const { colors } = useAppTheme();
  const model = useBudgetPeriodViewModel(client, budgets, budget);
  const [monthPicker, setMonthPicker] = useState<'from' | 'until' | null>(null);
  const [confirm, setConfirm] = useState(false);
  const [manualEntryMonth, setManualEntryMonth] = useState<string | null>(null);
  const [saved, setSaved] = useState<Budget | null>(null);
  const { isSaving, proposal } = model;
  const showMissingPayslip = !budget && !!proposal.data && model.suggestedAmount === undefined
    && manualEntryMonth !== model.fromMonth && !model.validation.months;
  const missingPayslipMessage = showMissingPayslip ? describeMissingPayslip(model.fromMonth) : '';
  const refresh = () => { void proposal.refresh(); };
  const refreshControl = useLoadRefreshControl(proposal.activity, refresh);
  usePreventRemove(isSaving, () => {});
  useEffect(() => {
    if (saved && !isSaving) navigation.popTo('Overview', { savedBudgetKey: getBudgetKey(saved), savedBudgetMonth: saved.month, editedBudget: !!budget });
  }, [budget, isSaving, navigation, saved]);

  useEffect(() => {
    if (model.readOnly) navigation.goBack();
  }, [model.readOnly, navigation]);

  const openMonth = (field: 'from' | 'until') => {
    Keyboard.dismiss();
    setMonthPicker(field);
  };

  const save = async () => {
    const result = await model.save(confirm);
    if (result) {
      setConfirm(false);
      setSaved(result);
    }
  };

  if (model.readOnly) return null;

  const form = (
    <View style={styles.stack}>
      <TextField label="Budget amount" accessibilityLabel="Budget amount in rand" placeholder="Enter an amount" keyboardType="decimal-pad"
        value={model.amount} onChangeText={model.setAmount} editable={!isSaving} error={model.amount ? model.validation.amount ?? undefined : undefined} />
      <TextField label="Pay day" placeholder="Choose a day from 1 to 31" keyboardType="number-pad" value={model.payDay}
        onChangeText={model.setPayDay} editable={!isSaving} error={model.payDay ? model.validation.payDay ?? undefined : undefined} />
      {budget ? <>
        <SelectField label="From month" value={formatLongMonth(model.fromMonth)} disabled={isSaving} onPress={() => openMonth('from')} />
        <SelectField label="Until month" value={formatLongMonth(model.toMonth)} disabled={isSaving} onPress={() => openMonth('until')} />
      </> : null}
      {!budget && model.recurringItems.length > 0 ? <Panel>
        <View style={styles.stack}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>Recurring budget items</Text>
          <Text style={[typography.body, { color: colors.muted }]}>Choose which items to carry over from the previous period and adjust their amounts if needed.</Text>
          {model.recurringItems.map(item => {
            const draft = recurringItemDraft(item, model.recurringDrafts);
            const parent = model.recurringItems.find(candidate => candidate.id === item.parentItemId);
            return <View key={item.id} style={styles.stack}>
              <View style={styles.actions}>
                <View style={styles.submit}>
                  <Text style={[typography.body, { color: colors.text }]}>{item.name}</Text>
                  {parent ? <Text style={[typography.caption, { color: colors.muted }]}>Included in {parent.name} when both are selected</Text> : null}
                </View>
                <Toggle accessibilityLabel={`Carry over ${item.name}`} value={draft.selected}
                  onValueChange={selected => model.updateRecurringItem(item, { selected })} />
              </View>
              {draft.selected ? <TextField label="Amount" accessibilityLabel={`${item.name} amount`} keyboardType="decimal-pad"
                value={draft.amount} onChangeText={amount => model.updateRecurringItem(item, { amount })} editable={!isSaving} /> : null}
            </View>;
          })}
          <View style={styles.actions}>
            <Text style={[typography.body, styles.submit, { color: colors.muted }]}>Total recurring allocation</Text>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(model.recurring.total)}</Text>
          </View>
          {model.recurring.error ? <FeedbackNotice title={model.recurring.error} tone="warning" /> : null}
        </View>
      </Panel> : null}
      {model.validation.months ? <FeedbackNotice title={model.validation.months} /> : null}
      {model.error && !confirm ? <FeedbackNotice title={model.error} /> : null}
      <FeedbackNotice title="Period starts on pay day" message="The budget runs from the previous month’s pay day to the day before this month’s pay day." tone="info" compact />
    </View>
  );

  return (
    <Screen header={<ScreenHeader title={budget ? 'Edit budget period' : 'New budget period'} eyebrow="Budgets"
      description={budget ? 'Update the dates and planned amount for this period.' : 'Choose the dates and amount to plan for.'}
      onBack={isSaving ? undefined : navigation.goBack} />}
      refreshControl={budget ? undefined : refreshControl}
      footer={<SheetActionFooter>
        <ActionButton label="Cancel" variant="secondary" disabled={isSaving} onPress={navigation.goBack} />
        <ActionButton label={budget ? 'Save changes' : 'Continue'}
          busy={isSaving && !confirm} disabled={(!model.canSave && !showMissingPayslip) || !!saved}
          onPress={() => {
            Keyboard.dismiss();
            if (showMissingPayslip) setManualEntryMonth(model.fromMonth);
            else if (budget) void save();
            else setConfirm(true);
          }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {!budget ? <>
          <SelectField label="Budget month" value={formatLongMonth(model.fromMonth)} disabled={isSaving} onPress={() => openMonth('from')} />
          <LoadBoundary state={proposal} loadingLabel="Loading your budget proposal" failureTitle="Couldn’t load the budget proposal"
            empty={showMissingPayslip} emptyTitle="Check the details" emptyMessage={missingPayslipMessage} onRetry={refresh}>
            {proposal.data ? form : null}
          </LoadBoundary>
          {model.validation.months && !proposal.data ? <FeedbackNotice title={model.validation.months} /> : null}
        </> : form}
      </View>
      {monthPicker ? <BudgetMonthPicker value={monthPicker === 'from' ? model.fromMonth : model.toMonth}
        onCancel={() => setMonthPicker(null)} onSelect={(value) => {
          if (monthPicker === 'from') {
            if (value !== model.fromMonth) setManualEntryMonth(null);
            model.setFromMonth(value);
          } else {
            model.setToMonth(value);
          }
          setMonthPicker(null);
        }} /> : null}
      <ConfirmationSheet visible={confirm} title="Confirm budget period" subtitle={formatLongMonth(model.fromMonth)}
        busy={isSaving} confirmLabel="Confirm and create" onCancel={() => setConfirm(false)} onConfirm={() => { void save(); }}>
        <View style={styles.stack}>
          <PeriodSummary amount={parseBudgetPeriodAmount(model.amount)} payDay={Number(model.payDay)} />
          {model.recurringItems.length ? <Text style={[typography.body, { color: colors.text }]}>
            {model.recurring.selection.length} recurring items · {formatCurrency(model.recurring.total)} planned
          </Text> : null}
          {proposal.data?.hasRecurringBudgetGap ? (
            <FeedbackNotice title="Recurring items won’t carry over"
              message="There’s no budget for the previous month. You can still create this budget and add items yourself." tone="warning" />
          ) : null}
          <FeedbackNotice title="Check the budget amount and dates" message="You can’t edit these details after the budget has items. The unallocated transactions item is added once the period has started." tone="warning" />
          {model.error ? <FeedbackNotice title={model.error} /> : null}
        </View>
      </ConfirmationSheet>
    </Screen>
  );
}

function describeMissingPayslip(budgetMonth: string): string {
  const prior = new Date(budgetMonth);
  prior.setUTCMonth(prior.getUTCMonth() - 1);
  const payslipMonth = prior.toLocaleDateString('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
  return `No payslip was found for ${payslipMonth}. Your payslip is used to suggest your take-home pay. Select Continue to enter the budget amount yourself.`;
}

function PeriodSummary({ amount, payDay }: { amount: number; payDay: number }) {
  const { colors } = useAppTheme();
  return (
    <Panel>
      <View style={styles.actions}>
        <View style={styles.submit}>
          <Text style={[typography.caption, { color: colors.muted }]}>Budget amount</Text>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{formatCurrency(amount)}</Text>
        </View>
        <View style={styles.submit}>
          <Text style={[typography.caption, { color: colors.muted }]}>Pay day</Text>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{payDay}</Text>
        </View>
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  actions: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm },
  submit: { flex: 1 },
});
