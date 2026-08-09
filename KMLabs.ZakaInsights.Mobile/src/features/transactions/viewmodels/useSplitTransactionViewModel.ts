import { useCallback, useEffect, useMemo, useState } from 'react';
import { SaveSplitRequest, SplitChildInput, TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { absoluteAmountFor, monthEnd, monthStart } from './transactionFormatting';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface SplitTransactionViewModel {
  children: SplitChildInput[];
  parentAmount: number;
  childrenTotal: number;
  isBalanced: boolean;
  isLoading: boolean;
  error: string | null;
  setChild: (index: number, child: SplitChildInput) => void;
  addChild: () => void;
  removeChild: (index: number) => void;
  revert: () => Promise<boolean>;
  save: () => Promise<boolean>;
}

export function useSplitTransactionViewModel(client: ITransactionsApiClient, transaction: TransactionRecord): SplitTransactionViewModel {
  const [children, setChildren] = useState<SplitChildInput[]>([]);
  const request = useTransactionRequestState();
  const parentAmount = absoluteAmountFor(transaction);
  const childrenTotal = useMemo(() => children.reduce((total, child) => total + (Number(child.amount.replace(',', '.')) || 0), 0), [children]);
  const isBalanced = children.length > 0 && Math.abs(childrenTotal - parentAmount) < 0.01;

  useEffect(() => {
    void request.run(async (signal) => {
      const result = await client.queryTransactions([{
        provider: transaction.provider,
        filter: {
          accountNumbers: [transaction.accountNumber],
          fromDate: monthStart(transaction.date.slice(0, 7)),
          toDate: monthEnd(transaction.date.slice(0, 7)),
          sort: { sortBy: 1, direction: 1 },
        },
      }], signal);
      const existingChildren = result.transactions
        .filter((item) => item.parentTransactionId === transaction.id)
        .map((item) => ({
          description: item.description,
          amount: String(Math.abs(item.moneyIn ?? item.moneyOut ?? item.fee ?? 0)),
          category: item.categoryOverride || item.category,
        }));
      setChildren(existingChildren);
      return existingChildren;
    });
  }, [client, request.run, transaction.accountNumber, transaction.date, transaction.id, transaction.provider]);

  const setChild = useCallback((index: number, child: SplitChildInput) => {
    setChildren((current) => current.map((item, itemIndex) => itemIndex === index ? child : item));
  }, []);

  const addChild = useCallback(() => {
    setChildren((current) => [...current, { description: '', amount: '', category: '' }]);
  }, []);

  const removeChild = useCallback((index: number) => {
    setChildren((current) => current.filter((_, itemIndex) => itemIndex !== index));
  }, []);

  const toRequest = useCallback((): SaveSplitRequest | null => {
    if (!isBalanced || children.some((child) => !child.description.trim() || !child.category.trim())) {
      return null;
    }

    return { children: children.map((child) => ({ description: child.description.trim(), amount: Number(child.amount.replace(',', '.')), category: child.category.trim() })) };
  }, [children, isBalanced]);

  const save = useCallback(async () => {
    const payload = toRequest();
    if (!payload) {
      return false;
    }

    const result = await request.run(async (signal) => {
      await client.saveSplit(transaction.provider, transaction.id, payload, signal);
      return true;
    });
    return result === true;
  }, [client, request.run, toRequest, transaction.id, transaction.provider]);

  const revert = useCallback(async () => {
    const result = await request.run(async (signal) => {
      await client.removeSplit(transaction.provider, transaction.id, signal);
      return true;
    });
    if (result) {
      setChildren([]);
    }
    return result === true;
  }, [client, request.run, transaction.id, transaction.provider]);

  return { children, parentAmount, childrenTotal, isBalanced, isLoading: request.isLoading, error: request.error, setChild, addChild, removeChild, revert, save };
}
