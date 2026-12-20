import { StateText } from '../../../shared/feedback/StateText';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { usePreventRemove } from '@react-navigation/native';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback, useEffect, useState } from 'react';
import { Keyboard, StyleSheet, Text, View } from 'react-native';
import { useFocusedBack } from '../../../shared/navigation/useFocusedBack';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { SelectField } from '../../../shared/components/SelectField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { Toggle } from '../../../shared/components/Toggle';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { Budget } from '../models/Budget';
import { BudgetItem } from '../models/BudgetItem';
import { CreateBudgetRuleRequest } from '../models/CreateBudgetRuleRequest';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { formatCurrency, formatDayMonth, formatLongMonth } from '../viewmodels/budgetFormatting';
import { applyComponentTreatment, ComponentTreatment } from '../viewmodels/budgetItemFormRules';
import { resolveBudgetIcon } from '../viewmodels/budgetIconCatalog';
import { useBudgetItemFormViewModel } from '../viewmodels/useBudgetItemFormViewModel';
import { canonicalBudgetMonth } from '../viewmodels/budgetPeriodRules';
import { getBudgetKey } from '../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStackParamList } from './BudgetNavigation';
import { BudgetChoiceSheet } from './components/BudgetChoiceSheet';
import { BudgetIconPicker } from './components/BudgetIconPicker';
import { BudgetItemIcon } from './components/BudgetItemIcon';
import { BudgetItemDatePicker } from './components/BudgetItemDatePicker';
import { BudgetRuleSheet } from './components/BudgetRuleSheet';

interface BudgetItemFormViewProps {
  budget: Budget;
  budgetItem?: BudgetItem;
  client: IBudgetsApiClient;
  items?: BudgetItem[];
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemForm'>;
}

type FormSection = 'item' | 'classification' | 'components';
type Overlay = 'icon' | 'category' | 'from' | 'to' | 'rule' | 'ruleActions' | 'removeRule' | 'component' | null;
type ComponentDraft = { included: number[]; excluded: number[] };
type ClassificationDraft = ComponentDraft & { categoryId: number | null; rules: CreateBudgetRuleRequest[] };
const componentTreatments: ComponentTreatment[] = ['include', 'exclude', 'neither'];
const componentLabels = { include: 'Include in this item', exclude: 'Exclude from this item', neither: 'Neither' };

export function BudgetItemFormView({ budget, budgetItem, client, items, navigation }: BudgetItemFormViewProps) {
  const { colors } = useAppTheme();
  const [section, setSection] = useState<FormSection>('item');
  const [overlay, setOverlay] = useState<Overlay>(null);
  const [ruleIndex, setRuleIndex] = useState<number | null>(null);
  const [componentId, setComponentId] = useState<number | null>(null);
  const [classificationDraft, setClassificationDraft] = useState<ClassificationDraft | null>(null);
  const [componentDraft, setComponentDraft] = useState<ComponentDraft | null>(null);
  const [saved, setSaved] = useState<BudgetItem | null>(null);
  const month = canonicalBudgetMonth(budget.month);
  const loadComponents = useCallback((signal: AbortSignal) => client.getBudgetItems(budget.id, month, signal), [client, budget.id, month]);
  const components = useLoadBoundary(`budget-component-options:${budget.id}:${month}`, loadComponents,
    !items && !budget.isFinalized && (section === 'components' || !!budgetItem?.components.length));
  const model = useBudgetItemFormViewModel(client, budget, items ?? components.data ?? [], budgetItem,
    overlay === 'rule' || overlay === 'category' ? overlay : undefined, !!(items ?? components.data));
  const { isSaving } = model;
  const refreshComponents = () => { void components.refresh(); };
  const refreshControl = useLoadRefreshControl(components.activity, refreshComponents);
  usePreventRemove(isSaving, () => {});
  useEffect(() => {
    if (saved && !isSaving) navigation.popTo('Overview', { savedItemId: saved.id, savedItemName: saved.name, itemBudgetKey: getBudgetKey(budget) });
  }, [budget, isSaving, navigation, saved]);

  function componentState(): ComponentDraft {
    return { included: model.componentBudgetIds, excluded: model.excludedComponentBudgetItemIds };
  }
  function applyComponents(value: ComponentDraft) {
    model.setComponentBudgetIds(value.included);
    model.setExcludedComponentBudgetItemIds(value.excluded);
  }
  function goBack() {
    if (section === 'components') {
      if (componentDraft) applyComponents(componentDraft);
      setSection('classification');
    } else if (section === 'classification') {
      if (classificationDraft) {
        applyComponents(classificationDraft);
        model.setCategoryId(classificationDraft.categoryId);
        model.setRules(classificationDraft.rules);
      }
      setSection('item');
    } else navigation.goBack();
  }
  useFocusedBack(section !== 'item' ? goBack : undefined);

  const selectedRule = ruleIndex === null ? null : model.rules[ruleIndex];
  const selectedComponent = model.availableComponents.find((component) => component.id === componentId);
  const currentTreatment = (id: number): ComponentTreatment => model.componentBudgetIds.includes(id) ? 'include'
    : model.excludedComponentBudgetItemIds.includes(id) ? 'exclude' : 'neither';
  const tooMuch = model.selectedComponentTotal > model.resolvedAmount;
  const close = () => setOverlay(null);
  const amountInput = model.amountEntryMode === 'amount' ? model.amount : model.percentage;
  const categoryName = model.categories.find(({ id }) => id === model.categoryId)?.name
    ?? (model.categoryId !== null ? budgetItem?.transactionCategoryName ?? 'Selected category' : 'None selected');
  const title = section === 'components' ? 'Budget components' : section === 'classification' ? 'Classification'
    : budgetItem ? 'Edit budget item' : 'New budget item';
  const description = model.readOnly ? 'This budget item can’t be changed.'
    : section === 'components' ? 'Choose which other budget items to include or exclude.'
    : section === 'classification' ? 'Choose a category and rules for matching transactions.'
    : budgetItem ? 'Update the name, planned amount or dates for this item.'
    : 'Name the item and set a planned amount for it.';

  return (
    <Screen header={<ScreenHeader title={title} description={description} eyebrow="Budgets"
      subtitle={section === 'item' ? formatLongMonth(budget.month) : model.name || 'Budget item'}
      onBack={isSaving ? undefined : goBack} />}
      refreshControl={section === 'components' && !items ? refreshControl : undefined}
      footer={model.readOnly ? undefined : (
        <View style={styles.actions}>
          <ActionButton label="Cancel" variant="secondary" disabled={isSaving} onPress={goBack} />
          {section === 'item' ? (
            <ActionButton style={styles.fill} label={budgetItem ? 'Update item' : 'Create budget item'}
              busy={isSaving} disabled={model.isSaveDisabled || !!saved} onPress={async () => {
                Keyboard.dismiss();
                const result = await model.save();
                if (result) setSaved(result);
              }} />
          ) : <ActionButton label="Done" style={styles.fill} disabled={section === 'components' && tooMuch}
            onPress={() => setSection(section === 'components' ? 'classification' : 'item')} />}
        </View>
      )}>
      {model.readOnly ? <EmptyState icon="lock" title="Budget item is read-only" message="System-managed items and finalized budgets can’t be edited." /> : (
        <>
          {section === 'item' ? (
            <View style={styles.stack}>
              <TextField label="Budget item name" placeholder="Enter a name" value={model.name} onChangeText={model.setName} editable={!isSaving} />
              <SegmentedTabs label="Salary slice type" value={model.amountEntryMode} onChange={model.setAmountEntryMode}
                options={[{ value: 'amount', label: 'Amount', disabled: isSaving }, { value: 'percentage', label: 'Percentage', disabled: isSaving }]} />
              <TextField key={model.amountEntryMode} label={model.amountEntryMode === 'amount' ? 'Salary slice' : 'Salary percentage'}
                keyboardType="decimal-pad" value={amountInput} placeholder={model.amountEntryMode === 'amount' ? 'Enter an amount' : 'Enter a percentage'}
                onChangeText={model.amountEntryMode === 'amount' ? model.setAmount : model.setPercentage} editable={!isSaving}
                error={amountInput && model.resolvedAmount <= 0 ? (model.amountEntryMode === 'amount' ? 'Enter an amount greater than zero.' : 'Choose a positive percentage up to 100%.') : undefined} />
              {model.amountEntryMode === 'percentage' && model.resolvedAmount > 0 ? (
                <StateText>{`Budget amount: ${formatCurrency(model.resolvedAmount)}`}</StateText>
              ) : null}
              <SelectField label="From date" value={formatDayMonth(model.fromDate)} disabled={isSaving} onPress={() => setOverlay('from')} />
              <SelectField label="To date" value={formatDayMonth(model.toDate)} disabled={isSaving} onPress={() => setOverlay('to')} />
              {model.datesError ? <FeedbackNotice title={model.datesError} compact /> : null}
              <View style={styles.actions}>
                <BudgetItemIcon icon={model.icon} size={44} />
                <View style={styles.fill}>
                  <SelectField label="Icon" value={resolveBudgetIcon(model.icon).label} disabled={isSaving}
                    expanded={overlay === 'icon'} onPress={() => setOverlay('icon')} />
                </View>
              </View>
              <ToggleRow label="Minimum amount target" description="Off means this amount is a maximum limit."
                enabled={model.isMinimumAmount} disabled={isSaving} onChange={model.setIsMinimumAmount} />
              <ToggleRow label="Recurring budget item" description="Add this item to the next salary month."
                enabled={model.isRecurring} disabled={isSaving} onChange={model.setIsRecurring} />
              {!isSaving ? <SheetAction icon="category" label="Classification and matching"
                hint={`${categoryName} · ${model.rules.length} matching rules`}
                onPress={() => { setClassificationDraft({ ...componentState(), categoryId: model.categoryId, rules: model.rules }); setSection('classification'); }} /> : null}
              {!model.categoryId && !model.rules.length && !model.componentBudgetIds.length && !model.excludedComponentBudgetItemIds.length ? (
                <Text style={[typography.body, { color: colors.muted }]}>Choose a category, component, or matching rule before saving.</Text>
              ) : null}
              {tooMuch ? <FeedbackNotice title="Included items exceed the parent slice" /> : null}
              {model.componentDatesError ? <FeedbackNotice title={model.componentDatesError} /> : null}
              {model.error ? <FeedbackNotice title={model.error} message="Your draft is still here." /> : null}
            </View>
          ) : section === 'classification' ? (
            <View style={styles.stack}>
              <SelectField label="Transaction category" value={categoryName} onPress={() => setOverlay('category')} />
              <SheetAction icon="budgets" label="Budget components"
                hint={`${model.componentBudgetIds.length} included · ${model.excludedComponentBudgetItemIds.length} excluded`}
                onPress={() => { setComponentDraft(componentState()); setSection('components'); }} />
              <View style={styles.actions}>
                <Text accessibilityRole="header" style={[typography.contentHeading, styles.fill, { color: colors.text }]}>Matching rules</Text>
                <ActionButton label="Add rule" variant="secondary" onPress={() => { model.resetRule(); setOverlay('rule'); }} />
              </View>
              {model.rules.map((rule, index) => (
                <SheetAction key={index} icon="category" label={rule.name || rule.category || rule.descriptionValue || 'Matching rule'}
                  hint={[rule.provider, rule.category, rule.descriptionValue].filter(Boolean).join(' · ')}
                  onPress={() => { setRuleIndex(index); setOverlay('ruleActions'); }} />
              ))}
            </View>
          ) : (
            <LoadBoundary state={items ? { ...components, data: items } : components} loadingLabel="Loading budget components"
              failureTitle="Couldn’t load budget components" empty={false} emptyTitle="" emptyMessage="" onRetry={refreshComponents}>
              <View style={styles.stack}>
                {model.availableComponents.length ? model.availableComponents.map((component) => (
                  <SheetAction key={component.id} leading={<BudgetItemIcon icon={component.icon} size={36} />} label={component.name}
                    hint={`${formatCurrency(component.amount)} · ${{ include: 'Included', exclude: 'Excluded', neither: 'Not selected' }[currentTreatment(component.id)]}`}
                    onPress={() => { setComponentId(component.id); setOverlay('component'); }} />
                )) : <EmptyState icon="budgets" title="No other budget items" message="There are no eligible components for this budget item." />}
                <Panel>
                  <Text style={[typography.body, { color: colors.text }]}>Parent slice: {formatCurrency(model.resolvedAmount)}</Text>
                  <Text style={[typography.body, { color: colors.text }]}>Included total: {formatCurrency(model.selectedComponentTotal)}</Text>
                </Panel>
                {tooMuch ? <FeedbackNotice title="Included items exceed the parent slice" message="Remove a component or increase the parent amount." /> : null}
              </View>
            </LoadBoundary>
          )}
        </>
      )}
      {overlay === 'icon' ? <BudgetIconPicker selected={model.icon} onSelect={model.setIcon} onClose={close} /> : null}
      {overlay === 'category' ? model.categoriesState.data ? (
        <BudgetChoiceSheet title="Choose category" searchable options={[0, ...model.categories.map(({ id }) => id)]}
          labelFor={(id) => id === 0 ? 'None' : model.categories.find((entry) => entry.id === id)?.name ?? String(id)}
          selected={model.categoryId ?? 0} onSelect={(id) => model.setCategoryId(id || null)} onClose={close} />
      ) : (
        <BottomSheet visible title="Choose category" onClose={close}>
          <LoadBoundary state={model.categoriesState} loadingLabel="Loading transaction categories" failureTitle="Couldn’t load transaction categories"
            empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void model.categoriesState.refresh(); }}>{null}</LoadBoundary>
        </BottomSheet>
      ) : null}
      {overlay === 'from' || overlay === 'to' ? <BudgetItemDatePicker value={overlay === 'from' ? model.fromDate : model.toDate}
        start={budget.periodStartDate} end={budget.periodEndDate} onClose={close} onSelect={overlay === 'from' ? model.setFromDate : model.setToDate} /> : null}
      {overlay === 'component' && selectedComponent ? <BudgetChoiceSheet title="Component treatment" options={selectedComponent.parentBudgetItemId && selectedComponent.parentBudgetItemId !== budgetItem?.id
          ? componentTreatments.filter((choice) => choice !== 'include') : componentTreatments}
        labelFor={(option) => componentLabels[option]} selected={currentTreatment(selectedComponent.id)} onClose={close}
        onSelect={(treatment) => applyComponents(applyComponentTreatment(selectedComponent.id, treatment, model.componentBudgetIds, model.excludedComponentBudgetItemIds))} /> : null}
      {overlay === 'rule' ? <BudgetRuleSheet model={model} onClose={() => { model.resetRule(); close(); }} /> : null}
      {overlay === 'ruleActions' && selectedRule ? <BottomSheet visible title="Matching rule actions" onClose={close}>
        <View style={styles.stack}>
          <SheetAction icon="edit" label="Edit rule" onPress={() => { if (ruleIndex !== null) model.editRule(ruleIndex); setOverlay('rule'); }} />
          <SheetAction icon="close" label="Remove rule" hint="Remove from this draft only" onPress={() => setOverlay('removeRule')} />
        </View>
      </BottomSheet> : null}
      <ConfirmationSheet visible={overlay === 'removeRule'} title="Remove this rule?"
        subtitle="This removes it from the draft. Save the budget item to apply the change." danger
        confirmLabel="Remove rule" onCancel={close} onConfirm={() => { if (ruleIndex !== null) model.removeRule(ruleIndex); close(); }} />
    </Screen>
  );
}

function ToggleRow({ label, description, enabled, disabled, onChange }: {
  label: string; description: string; enabled: boolean; disabled: boolean; onChange: (value: boolean) => void;
}) {
  const { colors } = useAppTheme();
  return <Panel><View style={styles.actions}>
    <View style={styles.fill}>
      <Text style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
      <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text>
    </View>
    <Toggle accessibilityLabel={label} accessibilityHint={description} value={enabled} disabled={disabled} onValueChange={onChange} />
  </View></Panel>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md }, actions: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm }, fill: { flex: 1 } });
