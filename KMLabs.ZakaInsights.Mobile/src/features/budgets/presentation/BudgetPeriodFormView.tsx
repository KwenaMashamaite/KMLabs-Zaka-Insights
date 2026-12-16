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
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { Budget } from '../models/Budget';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatDate, formatLongMonth } from '../viewmodels/budgetFormatting';
import { useBudgetPeriodViewModel } from '../viewmodels/useBudgetPeriodViewModel';
import { getBudgetKey } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { BudgetMonthPicker } from './components/BudgetMonthPicker';

interface BudgetPeriodFormViewProps {
  budget?: Budget;
  budgets: Budget[];
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetPeriodForm'>;
}

export function BudgetPeriodFormView({ budget, budgets, client, navigation }: BudgetPeriodFormViewProps) {
  const { colors } = useAppTheme();
  const model = useBudgetPeriodViewModel(client, budgets, budget);
  const [monthPicker, setMonthPicker] = useState<'from' | 'until' | null>(null);
  const [confirm, setConfirm] = useState(false);
  const [saved, setSaved] = useState<Budget | null>(null);
  const { isSaving, proposal } = model;
  const refresh = () => { void proposal.refresh(); };
  const refreshControl = useLoadRefreshControl(proposal.activity, refresh);
  usePreventRemove(isSaving, () => {});
  useEffect(() => {
    if (saved && !isSaving) navigation.popTo('Overview', { savedBudgetKey: getBudgetKey(saved), savedBudgetMonth: saved.month, editedBudget: !!budget });
  }, [budget, isSaving, navigation, saved]);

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

  if (budget && model.readOnly) {
    return (
      <Screen header={<ScreenHeader title="Budget period" description="Review the committed dates and planned amount." eyebrow="Budgets" subtitle={formatLongMonth(budget.month)} onBack={navigation.goBack} />}>
        <View style={styles.stack}>
          <PeriodSummary amount={budget.amount} payDay={budget.payDay} />
          <FeedbackNotice title={budget.isFinalized ? 'Budget finalized' : 'Budget period committed'}
            message="This period’s amount and dates can’t be edited." tone="info" />
          <Panel>
            <Text style={[typography.contentHeading, { color: colors.text }]}>Current dates</Text>
            <Text style={[typography.body, { color: colors.muted }]}>{formatDate(budget.periodStartDate)} – {formatDate(budget.periodEndDate)}</Text>
          </Panel>
          <ActionButton label="Set up next budget period" variant="secondary" onPress={() => navigation.replace('BudgetPeriodForm', { budgets })} />
        </View>
      </Screen>
    );
  }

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
      {model.validation.months ? <FeedbackNotice title={model.validation.months} /> : null}
      {model.error && !confirm ? <FeedbackNotice title={model.error} /> : null}
      <FeedbackNotice title="Period starts on pay day" message="The budget runs from the previous month’s pay day to the day before this month’s pay day." tone="info" compact />
    </View>
  );

  return (
    <Screen header={<ScreenHeader title={budget ? 'Edit budget period' : 'New budget period'} eyebrow="Budgets"
      description={budget ? 'Update the dates and planned amount for this period.' : 'Choose the dates and amount to plan for.'}
      subtitle={formatLongMonth(model.fromMonth)} onBack={isSaving ? undefined : navigation.goBack} />}
      refreshControl={budget ? undefined : refreshControl}
      footer={<SheetActionFooter>
        <ActionButton label="Cancel" variant="secondary" disabled={isSaving} onPress={navigation.goBack} />
        <ActionButton label={budget ? 'Save changes' : 'Continue'}
          busy={isSaving && !confirm} disabled={!model.canSave || !!saved}
          onPress={() => { Keyboard.dismiss(); if (budget) void save(); else setConfirm(true); }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        {!budget ? <>
          <SelectField label="Budget month" value={formatLongMonth(model.fromMonth)} disabled={isSaving} onPress={() => openMonth('from')} />
          <LoadBoundary state={proposal} loadingLabel="Loading your budget proposal" failureTitle="Couldn’t load the budget proposal"
            empty={false} emptyTitle="" emptyMessage="" onRetry={refresh}>
            {proposal.data ? form : null}
          </LoadBoundary>
          {proposal.failure && !proposal.data ? (
            <FeedbackNotice title="Check the previous month’s payslip" message="This budget uses salary from the previous month. Upload that payslip if it’s missing, or choose another month." tone="info" compact />
          ) : null}
          {model.validation.months && !proposal.data ? <FeedbackNotice title={model.validation.months} /> : null}
        </> : form}
      </View>
      {monthPicker ? <BudgetMonthPicker value={monthPicker === 'from' ? model.fromMonth : model.toMonth}
        onCancel={() => setMonthPicker(null)} onSelect={(value) => {
          if (monthPicker === 'from') model.setFromMonth(value); else model.setToMonth(value);
          setMonthPicker(null);
        }} /> : null}
      <ConfirmationSheet visible={confirm} title="Confirm budget period" subtitle={formatLongMonth(model.fromMonth)}
        busy={isSaving} confirmLabel="Confirm and create" onCancel={() => setConfirm(false)} onConfirm={() => { void save(); }}>
        <View style={styles.stack}>
          <PeriodSummary amount={Number(model.amount)} payDay={Number(model.payDay)} />
          <FeedbackNotice title="This period can’t be changed once saved" message="The unallocated transactions item is added when the period starts." tone="warning" />
          {model.error ? <FeedbackNotice title={model.error} /> : null}
        </View>
      </ConfirmationSheet>
    </Screen>
  );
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
