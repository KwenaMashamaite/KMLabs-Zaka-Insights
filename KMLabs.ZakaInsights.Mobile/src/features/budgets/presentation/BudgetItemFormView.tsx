import { InformationHelp, type InformationDocument } from 'kmlabs.components.reactnative';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { usePreventRemove } from '@react-navigation/native';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useCallback, useEffect, useState } from 'react';
import { Keyboard, Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { SearchField } from '../../../shared/components/SearchField';
import { SelectionMark } from '../../../shared/components/SelectionMark';
import { SheetAction } from '../../../shared/components/SheetAction';
import { SheetActionFooter } from '../../../shared/components/SheetActionFooter';
import { TextField } from '../../../shared/components/TextField';
import { Toggle } from '../../../shared/components/Toggle';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { toggleHelp } from '../../settings/presentation/SettingsHelpFormats';
import { TransactionCategoryArtwork } from '../../transactions/presentation/components/TransactionCategoryBadge';
import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { groupMatchingRules } from '../viewmodels/budgetItemFormRules';
import { formatCurrency, formatLongMonth } from '../viewmodels/budgetFormatting';
import { resolveBudgetItemIcon } from '../viewmodels/budgetItemIconCatalog';
import { canonicalBudgetMonth } from '../viewmodels/budgetPeriodRules';
import { useBudgetItemFormViewModel } from '../viewmodels/useBudgetItemFormViewModel';
import { getBudgetKey } from '../viewmodels/useBudgetsOverviewViewModel';
import { descriptionMatchTypes } from '../models/DescriptionMatchType';
import type { BudgetStackParamList } from './BudgetNavigation';
import { BudgetIconPicker } from './components/BudgetIconPicker';
import { BudgetItemDatePicker } from './components/BudgetItemDatePicker';
import { BudgetItemIcon } from './components/BudgetItemIcon';
import { BudgetRuleSheet } from './components/BudgetRuleSheet';
import { BudgetSetupChoice } from './components/BudgetSetupChoice';
import { BudgetSetupField } from './components/BudgetSetupField';

const dayMonth = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', timeZone: 'UTC' });
const monthName = new Intl.DateTimeFormat('en-ZA', { month: 'long', timeZone: 'UTC' });
const dayMonthYear = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });

function displayDate(value: string, includeYear = false) {
  const date = new Date(`${value.slice(0, 10)}T00:00:00Z`);
  return Number.isNaN(date.getTime()) ? 'Not set' : (includeYear ? dayMonthYear : dayMonth).format(date);
}

type Picker = 'from' | 'to' | 'icon' | 'category' | 'include' | 'exclude' | 'rule';
interface BudgetItemFormViewProps {
  budget: Budget;
  budgetItem?: BudgetItem;
  client: IBudgetsApiClient;
  items?: BudgetItem[];
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemForm'>;
}

const minimumTargetHelp = toggleHelp(
  'minimum target',
  'Choose whether the budget amount is a target to reach or a spending limit.',
  'The amount is a minimum target. Aim to reach or exceed it.',
  'The amount is a spending limit. Aim to stay at or below it.',
);

const recurringItemHelp = toggleHelp(
  'recurring item',
  'Choose whether this item should carry over to the next budget month.',
  'The item carries over when the next consecutive budget period is created. It does not carry over if a month is skipped.',
  'The item stays in this budget period only.',
);

export function BudgetItemFormView({ budget, budgetItem, client, items, navigation }: BudgetItemFormViewProps) {
  const { colors } = useAppTheme();
  const isEditing = budgetItem !== undefined;
  const [matching, setMatching] = useState(false);
  const [picker, setPicker] = useState<Picker | null>(null);
  const [saved, setSaved] = useState<BudgetItem | null>(null);
  const [categoryDraft, setCategoryDraft] = useState<number | null>(null);
  const [componentDraft, setComponentDraft] = useState<number[]>([]);
  const [rulesExpanded, setRulesExpanded] = useState(true);
  const [query, setQuery] = useState('');
  const month = canonicalBudgetMonth(budget.month);
  const periodLabel = formatLongMonth(budget.month);
  const loadItems = useCallback((signal: AbortSignal) => client.getBudgetItems(budget.id, month, signal), [client, budget.id, month]);
  const itemState = useLoadBoundary(`budget-component-options:${budget.id}:${month}`, loadItems,
    !items && matching && !budget.isFinalized && !budgetItem?.isSystemGenerated);
  const model = useBudgetItemFormViewModel(client, budget, items ?? itemState.data ?? [], budgetItem,
    picker === 'rule' || picker === 'category' ? picker : undefined, !!(items ?? itemState.data));
  const { isSaving } = model;
  const categoryRefresh = useLoadRefreshControl(model.categoriesState.activity, () => { void model.categoriesState.refresh(); });
  const componentRefresh = useLoadRefreshControl(itemState.activity, () => { void itemState.refresh(); });
  usePreventRemove(isSaving, () => {});
  useEffect(() => {
    if (saved && !isSaving) navigation.popTo('Overview', { savedItemId: saved.id, savedItemName: saved.name, itemBudgetKey: getBudgetKey(budget) });
  }, [budget, isSaving, navigation, saved]);

  const closePicker = () => { setPicker(null); setQuery(''); };
  const search = query.trim().toLowerCase();
  const componentItems = items ?? itemState.data;
  const componentsLoaded = componentItems !== undefined;
  const hasOtherItems = Boolean(componentItems?.some(({ id, isSystemGenerated }) => id !== budgetItem?.id && !isSystemGenerated));
  const componentNames = (ids: number[]) => ids.flatMap((id) => {
    const item = componentItems?.find((entry) => entry.id === id);
    return item ? [item.name] : [];
  }).join(', ');
  const includedNames = componentNames(model.componentBudgetIds);
  const excludedNames = componentNames(model.excludedComponentBudgetItemIds);
  const selection = model.categories.find(({ id }) => id === model.categoryId);
  const savedCategoryName = model.categoryId !== null && model.categoryId === budgetItem?.transactionCategoryId
    ? budgetItem?.transactionCategoryName : undefined;
  const categoryName = selection?.name ?? savedCategoryName;
  const openComponents = (mode: 'include' | 'exclude') => {
    setComponentDraft(mode === 'include' ? model.componentBudgetIds : model.excludedComponentBudgetItemIds);
    setPicker(mode);
  };
  const apply = (label: string, onPress: () => void, disabled = false) => <SheetActionFooter>
    <ActionButton label={label} onPress={onPress} disabled={disabled} />
  </SheetActionFooter>;

  if (picker === 'from' || picker === 'to') {
    return <BudgetItemDatePicker key={picker} title={picker === 'from' ? 'Start date' : 'End date'}
      subtitle={`Choose a date within your budget period, from ${displayDate(budget.periodStartDate)} to ${displayDate(budget.periodEndDate, true)}.`}
      actionLabel="Apply" value={picker === 'from' ? model.fromDate : model.toDate} start={budget.periodStartDate}
      end={budget.periodEndDate} onClose={closePicker} onSelect={picker === 'from' ? model.setFromDate : model.setToDate} />;
  }
  if (picker === 'icon') return <BudgetIconPicker selected={model.icon} onSelect={model.setIcon} actionLabel="Apply" onClose={closePicker} />;
  if (picker === 'category') return (
    <BottomSheet visible title="Category group" subtitle="Use a group’s existing rules to match transactions to this budget item."
      onClose={closePicker} refreshControl={categoryRefresh} footer={apply('Apply', () => { model.setCategoryId(categoryDraft); closePicker(); }, !model.categoriesState.data || (categoryDraft !== null && !model.categories.some(({ id }) => id === categoryDraft)))}>
      <LoadBoundary state={model.categoriesState} loadingLabel="Loading category groups" failureTitle="Couldn’t load category groups"
        empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void model.categoriesState.refresh(); }}>
        <View style={styles.choices}>
          <SearchField placeholder="Search category groups" value={query} onChangeText={setQuery} />
          {!search || 'none'.includes(search) ? <BudgetSetupChoice label="None" description="Use your own rules or other budget items"
            selected={categoryDraft === null} onPress={() => setCategoryDraft(null)} /> : null}
          {model.categories.filter(({ name }) => name.toLowerCase().includes(search)).map(({ id, icon, name }) =>
            <BudgetSetupChoice key={id} label={name} leading={<TransactionCategoryArtwork category={name} icon={icon} />}
              selected={categoryDraft === id} onPress={() => setCategoryDraft(id)} />)}
          {search && !'none'.includes(search) && !model.categories.some(({ name }) => name.toLowerCase().includes(search))
            ? <Text style={[typography.body, { color: colors.muted }]}>No matching category groups.</Text> : null}
        </View>
      </LoadBoundary>
    </BottomSheet>
  );
  if (picker === 'include' || picker === 'exclude') {
    const include = picker === 'include';
    const current = include ? model.componentBudgetIds : model.excludedComponentBudgetItemIds;
    const choices = model.availableComponents.filter((item) => item.name.toLowerCase().includes(search)
      && (!include || !item.parentBudgetItemId || item.parentBudgetItemId === budgetItem?.id || current.includes(item.id)));
    const commit = () => {
      if (include) {
        model.setComponentBudgetIds(componentDraft);
        model.setExcludedComponentBudgetItemIds(model.excludedComponentBudgetItemIds.filter((id) => !componentDraft.includes(id)));
      } else {
        model.setExcludedComponentBudgetItemIds(componentDraft);
        model.setComponentBudgetIds(model.componentBudgetIds.filter((id) => !componentDraft.includes(id)));
      }
      closePicker();
    };
    return <BottomSheet visible title={include ? 'Include budget items' : 'Exclude budget items'}
      subtitle={include ? `Include transactions from these items in ${model.name.trim()}.`
        : `Leave transactions from these items out of ${model.name.trim()}.`} onClose={closePicker}
      refreshControl={items ? undefined : componentRefresh} footer={apply('Apply', commit, !(items ?? itemState.data))}>
      <LoadBoundary state={items ? { ...itemState, data: items } : itemState} loadingLabel="Loading budget items" failureTitle="Couldn’t load budget items"
        empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void itemState.refresh(); }}>
        <View style={styles.choices}>
          <SearchField placeholder="Search budget items" value={query} onChangeText={setQuery} />
          {choices.length ? <Text accessibilityRole="header" style={[typography.compactLabel, { color: colors.informationText }]}>{periodLabel}</Text> : null}
          {choices.map((item) => <BudgetSetupChoice key={item.id} label={item.name} leading={<BudgetItemIcon icon={item.icon} size={32} />}
            multiple selected={componentDraft.includes(item.id)} onPress={() => setComponentDraft((ids) =>
              ids.includes(item.id) ? ids.filter((id) => id !== item.id) : [...ids, item.id])} />)}
          {!choices.length ? <Text style={[typography.body, { color: colors.muted }]}>{search ? 'No matching budget items.' : 'No eligible budget items.'}</Text> : null}
        </View>
      </LoadBoundary>
    </BottomSheet>;
  }
  if (picker === 'rule') {
    const dismissRule = () => { model.resetRule(); closePicker(); };
    return <BudgetRuleSheet model={model} itemName={model.name} onClose={dismissRule}
      onRemove={model.editingRuleIndex === null ? undefined : () => {
        model.removeEditingRules();
        dismissRule();
      }} />;
  }

  const percentage = model.amountEntryMode === 'percentage';
  const amountInput = percentage ? model.percentage : model.amount;
  const nextDisabled = model.readOnly || !model.name.trim() || model.resolvedAmount <= 0 || !!model.datesError;
  const minimumHelp = 'When off, the amount is a spending limit.';
  const recurringHelp = 'Add this item to the next salary month.';
  return (
    <BottomSheet visible title={isEditing ? 'Edit budget item' : 'New budget item'} subtitle={!matching ? periodLabel : undefined}
      refreshControl={matching && !items && !isSaving && !saved && !model.readOnly ? componentRefresh : undefined}
      dismissible={!isSaving && !saved} onClose={navigation.goBack}
      pinned={<View style={styles.progress}>
        {matching ? <Pressable accessibilityRole="button" accessibilityLabel="Back to details" disabled={isSaving || !!saved}
          onPress={() => setMatching(false)} style={styles.back}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>‹</Text>
        </Pressable> : null}
        <WizardStep label="Details" number={1} active={!matching} complete={matching} />
        <View style={[styles.stepLine, { backgroundColor: colors.softBorder }]} />
        <WizardStep label="Matching" number={2} active={matching} />
      </View>}
      footer={model.readOnly ? undefined : <SheetActionFooter>{matching ? <ActionButton label={isEditing ? 'Update item' : 'Create budget item'} busy={isSaving}
        disabled={model.isSaveDisabled || !!saved} onPress={async () => {
          Keyboard.dismiss();
          const result = await model.save();
          if (result) setSaved(result);
        }} /> : <ActionButton label="Continue" disabled={nextDisabled} onPress={() => { Keyboard.dismiss(); setMatching(true); }} />}</SheetActionFooter>}>
      <View key={matching ? 'matching' : 'details'} style={styles.stack}>
        {model.readOnly ? <EmptyState icon="lock" compact title={isEditing ? 'Budget item is read-only' : 'Budget is finalized'}
          message={isEditing ? 'System-managed items and finalized budgets can’t be edited.' : 'You can’t add items to a finalized budget.'} /> : matching ? <>
          <View style={[styles.summary, { borderColor: colors.softBorder }]}>
            <BudgetItemIcon icon={model.icon} size={38} />
            <View style={styles.fill}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{model.name.trim()}</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>{periodLabel}</Text>
            </View>
            <Text style={[typography.contentHeading, styles.amount, { color: colors.text }]}>{formatCurrency(model.resolvedAmount)}</Text>
          </View>
          <View style={styles.row}>
            <ControlIcon name="info" size={16} color={colors.informationText} />
            <Text style={[typography.caption, styles.fill, { color: colors.informationText }]}>
              {hasOtherItems ? 'Choose a category group, add a rule or include other budget items. You can combine these options.'
                : 'Choose a category group or add a rule to match transactions.'}
            </Text>
          </View>
          <BudgetSetupField label="Category group (optional)" value={categoryName ?? 'Choose a category group'}
            leading={categoryName ? <TransactionCategoryArtwork category={categoryName} icon={selection?.icon} /> : undefined}
            onPress={() => { if (!isSaving && !saved) { setCategoryDraft(model.categoryId); setPicker('category'); } }} />
          {componentsLoaded && hasOtherItems ? <Panel>
            <SheetAction icon="plus" label="Include budget items"
              hint={includedNames || 'Count their transactions here'}
              onPress={() => { if (!isSaving && !saved) openComponents('include'); }} />
            <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
            <SheetAction leading={<Text style={[typography.contentHeading, { color: colors.informationText }]}>−</Text>} label="Exclude budget items"
              hint={excludedNames || 'Leave their transactions out'}
              onPress={() => { if (!isSaving && !saved) openComponents('exclude'); }} />
          </Panel> : componentsLoaded ? <EmptyState icon="budgets" compact title="No other budget items yet"
            message={`Once you have other items in ${monthName.format(new Date(budget.month.slice(0, 10) + 'T00:00:00Z'))}, you can include or exclude them here.`} /> : <LoadBoundary state={itemState} loadingLabel="Loading budget items"
              failureTitle="Couldn’t load budget items" empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void itemState.refresh(); }}>{null}</LoadBoundary>}
          <View style={styles.row}>
            {model.rules.length ? <Pressable accessibilityRole="button" accessibilityLabel="Matching rules" accessibilityState={{ expanded: rulesExpanded }}
              style={[styles.row, styles.fill, styles.ruleToggle]} onPress={() => setRulesExpanded((expanded) => !expanded)}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>Matching rules</Text>
              <View style={rulesExpanded ? styles.up : undefined}><ControlIcon name="chevron-down" color={colors.muted} size={16} /></View>
            </Pressable> : <Text accessibilityRole="header" style={[typography.contentHeading, styles.fill, { color: colors.text }]}>Matching rules</Text>}
            <ActionButton label="Add rule" icon="plus" variant="secondary" disabled={isSaving || !!saved}
              onPress={() => { model.resetRule(); setRulesExpanded(true); setPicker('rule'); }} />
          </View>
          {!model.rules.length ? <Text style={[typography.caption, { color: colors.muted }]}>Match transactions by bank category, description or both.</Text> : null}
          {rulesExpanded ? groupMatchingRules(model.rules).map(({ rule, indexes, providers }) => {
            const label = rule.name || rule.category || rule.descriptionValue || 'Matching rule';
            const provider = providers.map((name) => bankProviderPresentation(name).label).join(', ');
            const match = descriptionMatchTypes.find(({ value }) => value === rule.descriptionMatchType)?.label;
            return <Panel key={indexes[0]} style={styles.row}>
              {providers.length ? <View style={styles.ruleProviders}>{providers.slice(0, 3).map((name) =>
                <BankProviderIcon key={name} provider={name} size={providers.length > 1 ? 24 : 36} />)}</View> : <ControlIcon name="category" color={colors.muted} />}
              <View style={styles.fill}>
                <Text style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
                {provider || rule.category ? <Text style={[typography.caption, { color: colors.muted }]}>{[provider, rule.category].filter(Boolean).join(' · ')}</Text> : null}
                {match && rule.descriptionValue ? <Text style={[typography.caption, { color: colors.muted }]}>{match} “{rule.descriptionValue}”</Text> : null}
              </View>
              <Pressable accessibilityRole="button" accessibilityLabel={`Edit rule: ${label}`} disabled={isSaving || !!saved}
                style={styles.edit} onPress={() => { model.editRule(indexes[0], indexes); setPicker('rule'); }}>
                <ControlIcon name="edit" color={colors.text} size={20} />
              </Pressable>
            </Panel>;
          }) : null}
          {model.selectedComponentTotal > model.resolvedAmount ? <FeedbackNotice title="Included items exceed the planned amount" /> : null}
          {model.componentDatesError ? <FeedbackNotice title={model.componentDatesError} /> : null}
          {model.error ? <FeedbackNotice title={model.error} message="Your draft is still here." /> : null}
        </> : <>
          <TextField label="Budget item name" placeholder="Enter a name" value={model.name} onChangeText={model.setName} />
          <Panel style={styles.choices}>
            <View style={styles.row}>
              {(['amount', 'percentage'] as const).map((mode) => (
                <Pressable key={mode} accessibilityRole="radio" accessibilityState={{ checked: model.amountEntryMode === mode }}
                  onPress={() => model.setAmountEntryMode(mode)} style={[styles.row, styles.amountOption]}>
                  <SelectionMark selected={model.amountEntryMode === mode} />
                  <Text style={[typography.body, styles.fill, { color: colors.text }]}>{mode === 'amount' ? 'Amount' : 'Percentage'}</Text>
                </Pressable>
              ))}
            </View>
            <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
            <TextField key={model.amountEntryMode} label={percentage ? 'Percentage of salary' : 'Budget amount'}
              value={amountInput} placeholder="0" keyboardType="decimal-pad"
              leadingContent={!percentage ? <Text style={[typography.body, { color: colors.muted }]}>R</Text> : undefined}
              trailing={percentage ? <Text style={[typography.caption, { color: colors.muted }]}>
                {model.resolvedAmount > 0 ? `%  ·  ${formatCurrency(model.resolvedAmount)}` : '%'}
              </Text> : undefined}
              onChangeText={percentage ? model.setPercentage : model.setAmount}
              error={amountInput && model.resolvedAmount <= 0 ? (percentage ? 'Enter a percentage above zero and up to 100%.' : 'Enter an amount greater than zero.') : undefined} />
          </Panel>
          <View style={styles.row}>
            <View style={styles.fill}><BudgetSetupField label="From" value={displayDate(model.fromDate)}
              leading={<ControlIcon name="calendar" size={18} color={colors.muted} />} onPress={() => setPicker('from')} /></View>
            <View style={styles.fill}><BudgetSetupField label="To" value={displayDate(model.toDate)}
              leading={<ControlIcon name="calendar" size={18} color={colors.muted} />} onPress={() => setPicker('to')} /></View>
          </View>
          {model.datesError ? <FeedbackNotice title={model.datesError} compact /> : null}
          <BudgetSetupField label="Icon" value={resolveBudgetItemIcon(model.icon).label}
            leading={<BudgetItemIcon icon={model.icon} size={28} />} onPress={() => setPicker('icon')} />
          <Panel style={styles.choices}>
            <WizardToggle label="Minimum target" description={minimumHelp} enabled={model.isMinimumAmount} onChange={model.setIsMinimumAmount}
              information={minimumTargetHelp} />
            <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
            <WizardToggle label="Recurring item" description={recurringHelp} enabled={model.isRecurring} onChange={model.setIsRecurring}
              information={recurringItemHelp} />
          </Panel>
        </>}
      </View>
    </BottomSheet>
  );
}

function WizardStep({ label, number, active, complete = false }: { label: string; number: number; active: boolean; complete?: boolean }) {
  const { colors } = useAppTheme();
  return <View style={styles.row} accessibilityLabel={`Step ${number}: ${label}`} accessibilityState={{ selected: active }}>
    <View style={[styles.stepBadge, { borderColor: active ? colors.informationText : colors.softBorder,
      backgroundColor: active ? colors.informationSurface : 'transparent' }]}>
      {complete ? <ControlIcon name="check" color={colors.muted} size={13} /> :
        <Text style={[typography.compactLabel, { color: active ? colors.informationText : colors.muted }]}>{number}</Text>}
    </View>
    <Text style={[active ? typography.compactLabel : typography.caption, { color: active ? colors.text : colors.muted }]}>{label}</Text>
  </View>;
}

function WizardToggle({ label, description, enabled, onChange, information }: {
  label: string; description: string; enabled: boolean; onChange: (value: boolean) => void; information: InformationDocument;
}) {
  const { colors } = useAppTheme();
  return <View style={styles.row}>
    <View style={styles.fill}>
      <View style={styles.row}>
        <Text style={[typography.body, styles.strong, { color: colors.text }]}>{label}</Text>
        <InformationHelp document={information} subject={label} />
      </View>
      <Text style={[typography.caption, { color: colors.muted }]}>{description}</Text>
    </View>
    <Toggle accessibilityLabel={label} accessibilityHint={description} value={enabled} onValueChange={onChange} />
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  choices: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  summary: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingBottom: spacing.md, borderBottomWidth: StyleSheet.hairlineWidth },
  amount: { flexShrink: 1, textAlign: 'right', maxWidth: '44%' },
  fill: { flex: 1, minWidth: 0 },
  strong: { fontWeight: '700' },
  amountOption: { flex: 1, minHeight: 44 },
  divider: { height: StyleSheet.hairlineWidth },
  progress: { minHeight: 44, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: spacing.sm },
  ruleProviders: { flexDirection: 'row', gap: spacing.xs },
  ruleToggle: { minHeight: 44 },
  up: { transform: [{ rotate: '180deg' }] },
  edit: { width: 44, minHeight: 44, alignItems: 'center', justifyContent: 'center' },
  stepBadge: { width: 22, height: 22, borderRadius: 11, borderWidth: 1, alignItems: 'center', justifyContent: 'center' },
  stepLine: { width: 24, height: StyleSheet.hairlineWidth },
  back: { position: 'absolute', left: 0, paddingHorizontal: spacing.md, height: 44, justifyContent: 'center', borderRadius: radius.sm },
});
