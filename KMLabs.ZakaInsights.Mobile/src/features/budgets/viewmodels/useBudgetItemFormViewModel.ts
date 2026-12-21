import { useCallback, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { budgetRuleCategoryKey, isBudgetRuleCategoryAvailable, isBudgetRuleValid, resolveBudgetAmount, roundBudgetAmount, sharedBankRuleCategories, sharedRuleDescriptions, validateItemDates } from './budgetItemFormRules';
import { Budget } from '../models/Budget';
import { BudgetAmountEntryMode } from '../models/BudgetAmountEntryMode';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetRule } from '../models/BudgetRule';
import { BudgetRuleOptions } from '../models/BudgetRuleOptions';
import { CreateBudgetItemRequest } from '../models/CreateBudgetItemRequest';
import { CreateBudgetRuleRequest } from '../models/CreateBudgetRuleRequest';
import { DescriptionMatchType } from '../models/DescriptionMatchType';
import { BudgetTransactionCategory } from '../models/BudgetTransactionCategory';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { monthInputDate } from './budgetFormatting';
import { defaultBudgetIconKey } from './budgetIconCatalog';

export function useBudgetItemFormViewModel(client: IBudgetsApiClient, budget: Budget, availableItems: BudgetItem[], initialItem?: BudgetItem, picker?: 'category' | 'rule', componentDataAvailable = true) {
  const [name, setName] = useState(initialItem?.name ?? '');
  const [amount, setAmount] = useState(initialItem ? String(initialItem.amount) : '');
  const [percentage, setPercentage] = useState('');
  const [amountEntryMode, setAmountEntryMode] = useState<BudgetAmountEntryMode>('amount');
  const [fromDate, setFromDate] = useState(initialItem?.fromDate?.slice(0, 10) ?? budget.periodStartDate.slice(0, 10));
  const [toDate, setToDate] = useState(initialItem?.toDate?.slice(0, 10) ?? budget.periodEndDate.slice(0, 10));
  const [icon, setIcon] = useState(initialItem?.icon || defaultBudgetIconKey);
  const [isMinimumAmount, setIsMinimumAmount] = useState(initialItem?.isMinimumAmount ?? false);
  const [isRecurring, setIsRecurring] = useState(initialItem?.isRecurring ?? false);
  const [categoryId, setCategoryId] = useState<number | null>(initialItem?.transactionCategoryId ?? null);
  const [componentBudgetIds, setComponentBudgetIds] = useState<number[]>(initialItem?.components.filter((component) => !component.isExcluded).map((component) => component.budgetItemId) ?? []);
  const [excludedComponentBudgetItemIds, setExcludedComponentBudgetItemIds] = useState<number[]>(initialItem?.components.filter((component) => component.isExcluded).map((component) => component.budgetItemId) ?? []);
  const [rules, setRules] = useState<CreateBudgetRuleRequest[]>(initialItem?.rules.map(toCreateRule) ?? []);

  const saving = useRef(false);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [ruleName, setRuleName] = useState('');
  const [ruleProviders, setRuleProviders] = useState<string[]>([]);
  const [ruleCategory, setRuleCategory] = useState('');
  const [ruleDescription, setRuleDescription] = useState('');
  const [descriptionMatchType, setDescriptionMatchType] = useState<DescriptionMatchType | null>(null);
  const [descriptionSearch, setDescriptionSearch] = useState('');
  const [editingRuleIndexes, setEditingRuleIndexes] = useState<number[]>([]);
  const editingRuleIndex = editingRuleIndexes[0] ?? null;

  const loadRuleOptions = useCallback((signal: AbortSignal) => client.getRuleOptions(signal), [client]);
  const loadCustomCategories = useCallback((signal: AbortSignal) => client.getCustomCategories(signal), [client]);
  const customCategoriesState = useLoadBoundary(`budget-rule-custom-categories:${budget.id}:${budget.month}`, loadCustomCategories, picker === 'rule');
  const loadCategories = useCallback((signal: AbortSignal) => client.getTransactionCategories(signal), [client]);
  const rulesState = useLoadBoundary(`budget-rule-options:${budget.id}:${budget.month}`, loadRuleOptions, picker === 'rule');
  const categoriesState = useLoadBoundary(`budget-categories:${budget.id}:${budget.month}`, loadCategories, picker === 'category');
  const ruleOptions: BudgetRuleOptions[] = rulesState.data ?? [];
  const categories: BudgetTransactionCategory[] = categoriesState.data ?? [];
  const providers = unique(ruleOptions.map((option) => option.provider));
  const filteredCategories = sharedBankRuleCategories(ruleProviders, ruleOptions);
  const filteredDescriptions = sharedRuleDescriptions(ruleProviders, ruleOptions, ruleCategory);


  const resolvedAmount = resolveBudgetAmount(amountEntryMode, amount, percentage, budget.availableAmount);
  const selectedComponentTotal = roundBudgetAmount(availableItems.filter((item) => componentBudgetIds.includes(item.id)).reduce((total, item) => total + item.amount, 0));
  const datesError = validateItemDates(fromDate, toDate, budget.periodStartDate, budget.periodEndDate);
  const selectedIds = new Set([...componentBudgetIds, ...excludedComponentBudgetItemIds]);
  const componentDatesValid = (item: BudgetItem) => !!item.fromDate && !!item.toDate &&
    item.fromDate.slice(0, 10) >= fromDate && item.toDate.slice(0, 10) <= toDate;
  const componentDatesError = availableItems.some((item) => selectedIds.has(item.id) && !componentDatesValid(item))
    ? 'Selected components must fall within this item’s dates.' : undefined;
  const readOnly = budget.isFinalized || !!initialItem?.isSystemGenerated;
  const isSaveDisabled = readOnly || (!componentDataAvailable && selectedIds.size > 0) || isSaving || !name.trim() || resolvedAmount <= 0 || !!datesError || !!componentDatesError ||
    (!categoryId && rules.length === 0 && componentBudgetIds.length === 0 && excludedComponentBudgetItemIds.length === 0) ||
    selectedComponentTotal > resolvedAmount;
  const ruleCategoryAvailable = isBudgetRuleCategoryAvailable(ruleCategory, filteredCategories, customCategoriesState.data ?? []);
  const canAddRule = ruleCategoryAvailable && isBudgetRuleValid(ruleProviders, ruleCategory, ruleDescription, descriptionMatchType, filteredDescriptions);

  function changeRuleProviders(next: string[]) {
    if (next.length === ruleProviders.length && next.every((provider) => ruleProviders.includes(provider))) return;
    setRuleProviders(next);
    const nextCategory = isBudgetRuleCategoryAvailable(ruleCategory, sharedBankRuleCategories(next, ruleOptions), customCategoriesState.data ?? [])
      ? ruleCategory : '';
    if (nextCategory !== ruleCategory) setRuleCategory('');
    if (descriptionMatchType !== 1 || !sharedRuleDescriptions(next, ruleOptions, nextCategory)
      .some((option) => budgetRuleCategoryKey(option) === budgetRuleCategoryKey(ruleDescription))) {
      setRuleDescription('');
    }
  }

  const resetRule = useCallback(() => {
    setRuleName('');
    setRuleProviders([]);
    setRuleCategory('');
    setRuleDescription('');
    setDescriptionMatchType(null);
    setDescriptionSearch('');
    setEditingRuleIndexes([]);
  }, []);

  const addRule = useCallback(() => {
    const value = ruleDescription.trim();
    if (!canAddRule) {
      return false;
    }

    const newRules = [...ruleProviders].sort().map((provider) => ({
      category: ruleCategory.trim() || null,
      descriptionMatchType: value ? descriptionMatchType : null,
      descriptionValue: value || null,
      name: ruleName.trim() || null,
      provider,
    }));
    setRules((current) => {
      if (editingRuleIndex == null) {
        return [...current, ...newRules];
      }
      return current.flatMap((rule, index) => index === editingRuleIndex ? newRules : editingRuleIndexes.includes(index) ? [] : [rule]);
    });
    resetRule();
    return true;
  }, [canAddRule, descriptionMatchType, editingRuleIndex, editingRuleIndexes, resetRule, ruleCategory, ruleDescription, ruleName, ruleProviders]);

  const editRule = useCallback((index: number, relatedIndexes = [index]) => {
    const rule = rules[index];
    if (!rule) {
      return;
    }
    setEditingRuleIndexes(relatedIndexes);
    setRuleName(rule.name ?? '');
    setRuleProviders(unique(relatedIndexes.map((itemIndex) => rules[itemIndex]?.provider ?? '')));
    setRuleCategory(rule.category ?? '');
    setRuleDescription(rule.descriptionValue ?? '');
    setDescriptionMatchType(rule.descriptionMatchType ?? null);
    setError(null);
  }, [rules]);

  const removeEditingRules = useCallback(() => setRules((current) => current.filter((_, index) => !editingRuleIndexes.includes(index))), [editingRuleIndexes]);
  const removeRule = useCallback((index: number) => setRules((current) => current.filter((_, itemIndex) => itemIndex !== index)), []);

  const save = useCallback(async () => {
    if (isSaveDisabled || saving.current) {
      return null;
    }

    const controller = new AbortController();
    const request: CreateBudgetItemRequest = {
      amount: roundBudgetAmount(resolvedAmount),
      budgetId: budget.id,
      budgetMonth: monthInputDate(budget.month),
      componentBudgetItemIds: componentBudgetIds,
      excludedComponentBudgetItemIds,
      fromDate: fromDate || null,
      icon,
      isMinimumAmount,
      isRecurring,
      name: name.trim(),
      rules,
      toDate: toDate || null,
      transactionCategoryId: categoryId,
    };

    saving.current = true;
    setIsSaving(true);
    setError(null);
    try {
      return initialItem
        ? await client.updateBudgetItem(initialItem.id, request, controller.signal)
        : await client.createBudgetItem(request, controller.signal);
    } catch (requestError) {
      const message = requestError instanceof Error ? requestError.message.toLowerCase() : '';
      setError(message.includes('overlap') ? 'This item overlaps another budget item’s transaction matching rules.'
        : message.includes('finalized') || message.includes('system-generated') ? 'This budget item is read-only.'
        : message.includes('exceed') ? 'The allocation is too high for the selected budget or items.'
        : 'Couldn’t save the budget item. Check the details and try again.');
      return null;
    } finally {
      saving.current = false;
      setIsSaving(false);
    }
  }, [amountEntryMode, budget, categoryId, client, componentBudgetIds, excludedComponentBudgetItemIds, fromDate, icon, initialItem, isMinimumAmount, isRecurring, isSaveDisabled, name, resolvedAmount, rules, toDate]);

  return {
    addRule,
    canAddRule,
    datesError,
    editingRuleIndex,
    amount,
    amountEntryMode,
    availableComponents: availableItems.filter((item) => item.id !== initialItem?.id && !item.isSystemGenerated &&
      (selectedIds.has(item.id) || (componentDatesValid(item) && !item.components.some((component) => !component.isExcluded)))),
    componentDatesError,
    categories,
    categoryId,
    componentBudgetIds,
    descriptionMatchType,
    descriptionSearch,
    editRule,
    error,
    excludedComponentBudgetItemIds,
    filteredCategories,
    filteredDescriptions,
    fromDate,
    icon,
    rulesState,
    categoriesState,
    customCategoriesState,
    readOnly,
    resetRule,
    selectedComponentTotal,
    isMinimumAmount,
    isRecurring,
    isSaveDisabled,
    isSaving,
    name,
    percentage,
    providers,
    removeRule,
    removeEditingRules,
    resolvedAmount,
    ruleCategory,
    ruleCategoryAvailable,
    ruleDescription,
    ruleName,
    ruleOptions,
    ruleProviders,
    rules,
    save,
    setAmount,
    setAmountEntryMode,
    setCategoryId,
    setComponentBudgetIds,
    setDescriptionMatchType,
    setDescriptionSearch,
    setExcludedComponentBudgetItemIds,
    setFromDate,
    setIcon,
    setIsMinimumAmount,
    setIsRecurring,
    setName,
    setPercentage,
    setRuleCategory,
    setRuleDescription,
    setRuleName,
    setRuleProviders: changeRuleProviders,
    setRules,
    setToDate,
    toDate,
  };
}

function toCreateRule(rule: BudgetRule): CreateBudgetRuleRequest {
  return {
    category: rule.category ?? null,
    descriptionMatchType: rule.descriptionMatchType ?? null,
    descriptionValue: rule.descriptionValue ?? null,
    name: rule.name ?? null,
    provider: rule.provider ?? null,
  };
}

function unique(values: string[]): string[] {
  return Array.from(new Set(values.filter((value) => value.trim()))).sort((left, right) => left.localeCompare(right));
}


export type BudgetItemFormViewModel = ReturnType<typeof useBudgetItemFormViewModel>;
