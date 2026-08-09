import { useCallback, useEffect, useMemo, useState } from 'react';
import { Budget } from '../models/Budget';
import { BudgetAmountEntryMode } from '../models/BudgetAmountEntryMode';
import { BudgetIconOption } from '../models/BudgetIconOption';
import { BudgetItem } from '../models/BudgetItem';
import { BudgetRule } from '../models/BudgetRule';
import { BudgetRuleOptions } from '../models/BudgetRuleOptions';
import { CreateBudgetItemRequest } from '../models/CreateBudgetItemRequest';
import { CreateBudgetRuleRequest } from '../models/CreateBudgetRuleRequest';
import { DescriptionMatchType } from '../models/DescriptionMatchType';
import { BudgetTransactionCategory } from '../models/BudgetTransactionCategory';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { monthInputDate } from './budgetFormatting';

export const budgetIconOptions: BudgetIconOption[] = [
  { glyph: '⌂', key: 'home', label: 'Home' },
  { glyph: '▣', key: 'budget', label: 'Budget' },
  { glyph: '▤', key: 'groceries', label: 'Groceries' },
  { glyph: '▥', key: 'transportation', label: 'Transportation' },
  { glyph: '◈', key: 'entertainment', label: 'Entertainment' },
  { glyph: '◇', key: 'healthcare', label: 'Healthcare' },
  { glyph: '✦', key: 'savings', label: 'Savings' },
  { glyph: '▦', key: 'phone', label: 'Phone' },
  { glyph: '◌', key: 'family', label: 'Family' },
  { glyph: '◆', key: 'shopping', label: 'Shopping' },
];

export interface BudgetItemFormViewModel {
  amount: string;
  amountEntryMode: BudgetAmountEntryMode;
  availableComponents: BudgetItem[];
  categories: BudgetTransactionCategory[];
  categoryId: number | null;
  componentBudgetIds: number[];
  descriptionMatchType: DescriptionMatchType | null;
  descriptionSearch: string;
  error: string | null;
  excludedComponentBudgetItemIds: number[];
  fromDate: string;
  icon: string;
  iconSearch: string;
  isLoadingOptions: boolean;
  isSaving: boolean;
  isMinimumAmount: boolean;
  isRecurring: boolean;
  name: string;
  percentage: string;
  ruleCategory: string;
  ruleName: string;
  ruleOptions: BudgetRuleOptions[];
  ruleProviders: string[];
  rules: CreateBudgetRuleRequest[];
  toDate: string;
  filteredCategories: string[];
  filteredDescriptions: string[];
  filteredIcons: BudgetIconOption[];
  isSaveDisabled: boolean;
  providers: string[];
  resolvedAmount: number;
  addRule: () => void;
  editRule: (index: number) => void;
  removeRule: (index: number) => void;
  ruleDescription: string;
  save: () => Promise<BudgetItem | null>;
  setAmount: (value: string) => void;
  setAmountEntryMode: (value: BudgetAmountEntryMode) => void;
  setCategoryId: (value: number | null) => void;
  setComponentBudgetIds: (value: number[]) => void;
  setDescriptionMatchType: (value: DescriptionMatchType | null) => void;
  setDescriptionSearch: (value: string) => void;
  setExcludedComponentBudgetItemIds: (value: number[]) => void;
  setFromDate: (value: string) => void;
  setIcon: (value: string) => void;
  setIconSearch: (value: string) => void;
  setIsMinimumAmount: (value: boolean) => void;
  setIsRecurring: (value: boolean) => void;
  setName: (value: string) => void;
  setPercentage: (value: string) => void;
  setRuleCategory: (value: string) => void;
  setRuleDescription: (value: string) => void;
  setRuleName: (value: string) => void;
  setRuleProviders: (value: string[]) => void;
  setToDate: (value: string) => void;
}

export function useBudgetItemFormViewModel(client: IBudgetsApiClient, budget: Budget, availableItems: BudgetItem[], initialItem?: BudgetItem): BudgetItemFormViewModel {
  const [name, setName] = useState(initialItem?.name ?? '');
  const [amount, setAmount] = useState(initialItem ? String(initialItem.amount) : '');
  const [percentage, setPercentage] = useState('');
  const [amountEntryMode, setAmountEntryMode] = useState<BudgetAmountEntryMode>('amount');
  const [fromDate, setFromDate] = useState(initialItem?.fromDate?.slice(0, 10) ?? budget.periodStartDate.slice(0, 10));
  const [toDate, setToDate] = useState(initialItem?.toDate?.slice(0, 10) ?? budget.periodEndDate.slice(0, 10));
  const [icon, setIcon] = useState(initialItem?.icon || 'budget');
  const [iconSearch, setIconSearch] = useState('');
  const [isMinimumAmount, setIsMinimumAmount] = useState(initialItem?.isMinimumAmount ?? false);
  const [isRecurring, setIsRecurring] = useState(initialItem?.isRecurring ?? false);
  const [categoryId, setCategoryId] = useState<number | null>(initialItem?.transactionCategoryId ?? null);
  const [componentBudgetIds, setComponentBudgetIds] = useState<number[]>(initialItem?.components.filter((component) => !component.isExcluded).map((component) => component.budgetItemId) ?? []);
  const [excludedComponentBudgetItemIds, setExcludedComponentBudgetItemIds] = useState<number[]>(initialItem?.components.filter((component) => component.isExcluded).map((component) => component.budgetItemId) ?? []);
  const [rules, setRules] = useState<CreateBudgetRuleRequest[]>(initialItem?.rules.map(toCreateRule) ?? []);
  const [ruleOptions, setRuleOptions] = useState<BudgetRuleOptions[]>([]);
  const [categories, setCategories] = useState<BudgetTransactionCategory[]>([]);
  const [isLoadingOptions, setIsLoadingOptions] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [ruleName, setRuleName] = useState('');
  const [ruleProviders, setRuleProviders] = useState<string[]>([]);
  const [ruleCategory, setRuleCategory] = useState('');
  const [ruleDescription, setRuleDescription] = useState('');
  const [descriptionMatchType, setDescriptionMatchType] = useState<DescriptionMatchType | null>(null);
  const [descriptionSearch, setDescriptionSearch] = useState('');
  const [editingRuleIndex, setEditingRuleIndex] = useState<number | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setIsLoadingOptions(true);
    Promise.all([client.getRuleOptions(controller.signal), client.getTransactionCategories(controller.signal)])
      .then(([options, transactionCategories]) => {
        setRuleOptions(options);
        setCategories(transactionCategories);
      })
      .catch((requestError: unknown) => {
        if (requestError instanceof Error && requestError.name === 'AbortError') {
          return;
        }
        setError(requestError instanceof Error ? requestError.message : 'Budget form options could not be loaded.');
      })
      .finally(() => setIsLoadingOptions(false));
    return () => controller.abort();
  }, [client]);

  const providers = useMemo(() => ruleOptions.map((option) => option.provider).sort(), [ruleOptions]);
  const filteredCategories = useMemo(() => unique(
    ruleOptions.filter((option) => ruleProviders.includes(option.provider)).flatMap((option) => option.categories),
  ).filter((value) => value.toLowerCase().includes(ruleCategory.toLowerCase())), [ruleCategory, ruleOptions, ruleProviders]);
  const filteredDescriptions = useMemo(() => unique(
    ruleOptions.filter((option) => ruleProviders.includes(option.provider)).flatMap((option) => {
      if (!ruleCategory) {
        return option.descriptions;
      }
      return option.descriptionsByCategory.filter((group) => group.category.toLowerCase() === ruleCategory.toLowerCase()).flatMap((group) => group.descriptions);
    }),
  ).filter((value) => value.toLowerCase().includes(descriptionSearch.toLowerCase())), [descriptionSearch, ruleCategory, ruleOptions, ruleProviders]);
  const filteredIcons = useMemo(() => budgetIconOptions.filter((option) => option.label.toLowerCase().includes(iconSearch.trim().toLowerCase())), [iconSearch]);

  const resolvedAmount = amountEntryMode === 'percentage'
    ? round((Number(percentage) || 0) * budget.availableAmount / 100)
    : Number(amount) || 0;
  const selectedComponentTotal = availableItems.filter((item) => componentBudgetIds.includes(item.id)).reduce((total, item) => total + item.amount, 0);
  const isSaveDisabled = isLoadingOptions || isSaving || !name.trim() || resolvedAmount <= 0 || (amountEntryMode === 'percentage' && ((Number(percentage) || 0) <= 0 || (Number(percentage) || 0) > 100)) || (!categoryId && rules.length === 0 && componentBudgetIds.length === 0 && excludedComponentBudgetItemIds.length === 0) || selectedComponentTotal > resolvedAmount;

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
      setError('Choose at least one provider and a category or description. A description match type is required when using a description.');
      return;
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
    setError(null);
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
    if (isSaveDisabled) {
      setError('Complete the required budget item fields before saving.');
      return null;
    }

    const controller = new AbortController();
    const request: CreateBudgetItemRequest = {
      amount: round(resolvedAmount),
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

    setIsSaving(true);
    setError(null);
    try {
      return initialItem
        ? await client.updateBudgetItem(initialItem.id, request, controller.signal)
        : await client.createBudgetItem(request, controller.signal);
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'The budget item could not be saved.');
      return null;
    } finally {
      setIsSaving(false);
    }
  }, [amountEntryMode, budget, categoryId, client, componentBudgetIds, excludedComponentBudgetItemIds, fromDate, icon, initialItem, isMinimumAmount, isRecurring, isSaveDisabled, name, resolvedAmount, rules, toDate]);

  return {
    addRule,
    amount,
    amountEntryMode,
    availableComponents: availableItems.filter((item) => item.id !== initialItem?.id && !item.isSystemGenerated && !item.isComponent),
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
    filteredIcons,
    fromDate,
    icon,
    iconSearch,
    isLoadingOptions,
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
    setIconSearch,
    setIsMinimumAmount,
    setIsRecurring,
    setName,
    setPercentage,
    setRuleCategory,
    setRuleDescription,
    setRuleName,
    setRuleProviders,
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

function round(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}
