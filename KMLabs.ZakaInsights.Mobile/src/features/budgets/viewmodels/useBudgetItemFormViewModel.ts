import { useCallback, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { resolveBudgetAmount, roundBudgetAmount, validateItemDates } from './budgetItemFormRules';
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
  const [editingRuleIndex, setEditingRuleIndex] = useState<number | null>(null);

  const loadRuleOptions = useCallback((signal: AbortSignal) => client.getRuleOptions(signal), [client]);
  const loadCategories = useCallback((signal: AbortSignal) => client.getTransactionCategories(signal), [client]);
  const rulesState = useLoadBoundary(`budget-rule-options:${budget.id}:${budget.month}`, loadRuleOptions, picker === 'rule');
  const categoriesState = useLoadBoundary(`budget-categories:${budget.id}:${budget.month}`, loadCategories, picker === 'category');
  const ruleOptions: BudgetRuleOptions[] = rulesState.data ?? [];
  const categories: BudgetTransactionCategory[] = categoriesState.data ?? [];
  const providers = unique(ruleOptions.map((option) => option.provider));
  const filteredCategories = unique(ruleOptions.filter((option) => ruleProviders.includes(option.provider)).flatMap((option) => option.categories));
  const filteredDescriptions = unique(ruleOptions.filter((option) => ruleProviders.includes(option.provider)).flatMap((option) => {
    if (!ruleCategory) return option.descriptions;
    return option.descriptionsByCategory.filter((group) => group.category.toLowerCase() === ruleCategory.toLowerCase()).flatMap((group) => group.descriptions);
  }));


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
  const canAddRule = ruleProviders.length > 0 && (!!ruleCategory.trim() || !!ruleDescription.trim()) &&
    (!ruleDescription.trim() || descriptionMatchType !== null);

  const resetRule = useCallback(() => {
    setRuleName('');
    setRuleProviders([]);
    setRuleCategory('');
    setRuleDescription('');
    setDescriptionMatchType(null);
    setDescriptionSearch('');
    setEditingRuleIndex(null);
  }, []);

  const addRule = useCallback(() => {
    const value = ruleDescription.trim();
    if (ruleProviders.length === 0 || (!ruleCategory.trim() && !value) || (value && !descriptionMatchType)) {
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
      return current.flatMap((rule, index) => index === editingRuleIndex ? newRules : [rule]);
    });
    resetRule();
    return true;
  }, [descriptionMatchType, editingRuleIndex, resetRule, ruleCategory, ruleDescription, ruleName, ruleProviders]);

  const editRule = useCallback((index: number) => {
    const rule = rules[index];
    if (!rule) {
      return;
    }
    setEditingRuleIndex(index);
    setRuleName(rule.name ?? '');
    setRuleProviders(rule.provider ? [rule.provider] : []);
    setRuleCategory(rule.category ?? '');
    setRuleDescription(rule.descriptionValue ?? '');
    setDescriptionMatchType(rule.descriptionMatchType ?? null);
    setError(null);
  }, [rules]);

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
    resolvedAmount,
    ruleCategory,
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
    setRuleProviders,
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
