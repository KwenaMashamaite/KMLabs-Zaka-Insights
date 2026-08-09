import { useCallback, useEffect, useMemo, useState } from 'react';
import { SaveSplitRequest, SplitChildInput, TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { absoluteAmountFor, monthEnd, monthStart } from './transactionFormatting';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface SplitTransactionViewModel {
  parentTransaction: TransactionRecord | null;
  categoryOptions: string[];
  children: SplitChildInput[];
  parentAmount: number;
  childrenTotal: number;
  isBalanced: boolean;
  isLoading: boolean;
  error: string | null;
  setChild: (index: number, child: SplitChildInput) => void;
  setChildAmount: (index: number, amount: string) => void;
  addChild: () => void;
  removeChild: (index: number) => void;
  revert: () => Promise<boolean>;
  save: () => Promise<boolean>;
}

function amountFromInput(value: string): number | null {
  const normalized = value.replace(',', '.').trim();
  if (!normalized) {
    return null;
  }

  const amount = Number(normalized);
  return Number.isFinite(amount) ? amount : null;
}

function cents(value: number): number {
  return Math.round(value * 100);
}

function amountText(value: number): string {
  return value.toFixed(2);
}

function providerCategoryOptions(
  options: Array<{ provider: string; transactionTypes: string[] }>,
  provider: string,
): string[] {
  const values = options
    .filter((option) => option.provider.toLowerCase() === provider.toLowerCase())
    .flatMap((option) => option.transactionTypes)
    .map((value) => value.trim())
    .filter((value) => value && value.toLowerCase() !== 'no category');

  return Array.from(new Set(values)).sort((left, right) => left.localeCompare(right));
}

export function useSplitTransactionViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): SplitTransactionViewModel {
  const [parentTransaction, setParentTransaction] = useState<TransactionRecord | null>(transaction);
  const [categoryOptions, setCategoryOptions] = useState<string[]>([]);
  const [children, setChildren] = useState<SplitChildInput[]>([]);
  const [validationError, setValidationError] = useState<string | null>(null);
  const request = useTransactionRequestState();
  const parentAmount = parentTransaction ? absoluteAmountFor(parentTransaction) : 0;
  const childrenTotal = useMemo(
    () => children.reduce((total, child) => total + (amountFromInput(child.amount) ?? 0), 0),
    [children],
  );
  const isBalanced = children.length >= 2 && cents(childrenTotal) === cents(parentAmount);

  useEffect(() => {
    void request.run(async (signal) => {
      const [result, ruleOptions] = await Promise.all([
        client.queryTransactions([{
          provider: transaction.provider,
          filter: {
            accountNumbers: [transaction.accountNumber],
            fromDate: monthStart(transaction.date.slice(0, 7)),
            toDate: monthEnd(transaction.date.slice(0, 7)),
            sort: { sortBy: 1, direction: 1 },
          },
        }], signal),
        client.getCategoryRuleOptions(signal),
      ]);

      const selectedParent = transaction.parentTransactionId
        ? result.transactions.find((item) => item.id === transaction.parentTransactionId && item.provider.toLowerCase() === transaction.provider.toLowerCase())
        : result.transactions.find((item) => item.id === transaction.id && item.provider.toLowerCase() === transaction.provider.toLowerCase()) ?? transaction;

      if (!selectedParent || selectedParent.parentTransactionId) {
        setParentTransaction(null);
        setChildren([]);
        setValidationError('The imported parent transaction could not be found in the current view.');
        return null;
      }

      const existingChildren = result.transactions
        .filter((item) => item.parentTransactionId === selectedParent.id && item.provider.toLowerCase() === selectedParent.provider.toLowerCase())
        .sort((left, right) => left.id - right.id)
        .map((item) => ({
          description: item.description,
          amount: amountText(absoluteAmountFor(item)),
          category: item.category,
        }));

      const selectedParentAmount = absoluteAmountFor(selectedParent);
      if (existingChildren.length === 0 && selectedParentAmount < 0.02) {
        setParentTransaction(null);
        setChildren([]);
        setValidationError('This transaction is too small to split into two positive amounts.');
        return null;
      }

      const initialChildren = existingChildren.length > 0
        ? existingChildren
        : (() => {
          const firstAmount = Math.floor((selectedParentAmount / 2) * 100) / 100;
          return [
            { description: selectedParent.description, amount: amountText(firstAmount), category: selectedParent.category },
            { description: selectedParent.description, amount: amountText(selectedParentAmount - firstAmount), category: selectedParent.category },
          ];
        })();

      setParentTransaction(selectedParent);
      setChildren(initialChildren);
      setCategoryOptions(Array.from(new Set([
        selectedParent.category,
        ...initialChildren.map((child) => child.category),
        ...providerCategoryOptions(ruleOptions, selectedParent.provider),
      ].filter(Boolean))).sort((left, right) => left.localeCompare(right)));
      setValidationError(null);
      return initialChildren;
    });
  }, [client, request.run, transaction.accountNumber, transaction.date, transaction.id, transaction.parentTransactionId, transaction.provider]);

  const setChild = useCallback((index: number, child: SplitChildInput) => {
    setValidationError(null);
    setChildren((current) => current.map((item, itemIndex) => itemIndex === index ? child : item));
  }, []);

  const setChildAmount = useCallback((index: number, amount: string) => {
    setValidationError(null);
    setChildren((current) => {
      const next = current.map((item, itemIndex) => itemIndex === index ? { ...item, amount } : item);
      const enteredAmount = amountFromInput(amount);
      const parent = parentTransaction ? absoluteAmountFor(parentTransaction) : 0;
      const maximumChildAmount = parent - 0.01;

      if (next.length === 2 && enteredAmount != null && enteredAmount >= 0.01 && enteredAmount <= maximumChildAmount) {
        const otherIndex = index === 0 ? 1 : 0;
        next[otherIndex] = { ...next[otherIndex], amount: amountText(parent - Math.round(enteredAmount * 100) / 100) };
        next[index] = { ...next[index], amount: amountText(Math.round(enteredAmount * 100) / 100) };
      }

      return next;
    });
  }, [parentTransaction]);

  const addChild = useCallback(() => {
    if (!parentTransaction) {
      return;
    }

    setValidationError(null);
    setChildren((current) => [...current, {
      description: parentTransaction.description,
      amount: '0.00',
      category: parentTransaction.category,
    }]);
  }, [parentTransaction]);

  const removeChild = useCallback((index: number) => {
    setChildren((current) => current.length > 2 ? current.filter((_, itemIndex) => itemIndex !== index) : current);
    setValidationError(null);
  }, []);

  const toRequest = useCallback((): SaveSplitRequest | null => {
    if (!parentTransaction || children.length < 2) {
      return null;
    }

    if (children.some((child) => !child.description.trim() || !child.category.trim() || (amountFromInput(child.amount) ?? 0) <= 0)) {
      return null;
    }

    if (cents(childrenTotal) !== cents(parentAmount)) {
      return null;
    }

    return {
      children: children.map((child) => ({
        description: child.description.trim(),
        amount: Math.round((amountFromInput(child.amount) ?? 0) * 100) / 100,
        category: child.category.trim(),
      })),
    };
  }, [children, childrenTotal, parentAmount, parentTransaction]);

  const save = useCallback(async () => {
    if (!parentTransaction) {
      return false;
    }

    if (children.length < 2) {
      setValidationError('Add at least two child transactions.');
      return false;
    }

    if (children.some((child) => !child.description.trim() || !child.category.trim() || (amountFromInput(child.amount) ?? 0) <= 0)) {
      setValidationError('Each child needs a description, category and positive amount.');
      return false;
    }

    if (cents(childrenTotal) !== cents(parentAmount)) {
      setValidationError(`Child amounts must total ${formatCurrency(parentAmount)} exactly.`);
      return false;
    }

    const payload = toRequest();
    if (!payload) {
      return false;
    }

    setValidationError(null);
    const result = await request.run(async (signal) => {
      await client.saveSplit(parentTransaction.provider, parentTransaction.id, payload, signal);
      return true;
    });
    return result === true;
  }, [children, childrenTotal, client, parentAmount, parentTransaction, request.run, toRequest]);

  const revert = useCallback(async () => {
    if (!parentTransaction?.isSplitParent) {
      return false;
    }

    setValidationError(null);
    const result = await request.run(async (signal) => {
      await client.removeSplit(parentTransaction.provider, parentTransaction.id, signal);
      return true;
    });
    if (result) {
      setChildren([]);
    }
    return result === true;
  }, [client, parentTransaction, request.run]);

  return {
    parentTransaction,
    categoryOptions,
    children,
    parentAmount,
    childrenTotal,
    isBalanced,
    isLoading: request.isLoading,
    error: validationError ?? request.error,
    setChild,
    setChildAmount,
    addChild,
    removeChild,
    revert,
    save,
  };
}

function formatCurrency(amount: number): string {
  return new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR', maximumFractionDigits: 2 }).format(amount);
}
