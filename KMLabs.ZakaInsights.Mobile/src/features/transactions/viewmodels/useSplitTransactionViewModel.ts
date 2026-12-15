import { useCallback, useEffect, useRef, useState } from 'react';
import { classifyLoadFailure, LoadFailure } from '../../../shared/feedback/LoadController';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { providerCategoryOptions } from './transactionCategoryOperations';
import { absoluteAmountFor, monthEnd, monthStart } from './transactionFormatting';
import { newSplitLine, removeSplitLine, replaceSplitLine, splitBalance, splitDraftRequest, splitLineRequest, SplitDraftLine } from './transactionSplitDraft';
import { useTransactionRequestState } from './useTransactionRequestState';

interface LoadedSplit {
  parent: TransactionRecord;
  categoryOptions: string[];
  existing: SplitDraftLine[];
}

export function useSplitTransactionViewModel(client: ITransactionsApiClient, transaction: TransactionRecord) {
  const [loaded, setLoaded] = useState<LoadedSplit | null>(null);
  const [children, setChildren] = useState<SplitDraftLine[]>([]);
  const [loadFailure, setLoadFailure] = useState<LoadFailure | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [writeFailure, setWriteFailure] = useState<LoadFailure | null>(null);
  const load = useTransactionRequestState();
  const write = useTransactionRequestState();
  const nextDraftKey = useRef(0);
  const writing = useRef(false);
  const parent = loaded?.parent;
  const parentAmount = absoluteAmountFor(parent ?? transaction);
  const balance = splitBalance(children, parentAmount);
  const request = splitDraftRequest(children, parentAmount);

  const reload = useCallback(async () => {
    setLoadError(null);
    setLoadFailure(null);
    await load.run(async (signal) => {
      try {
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
        if (signal.aborted) {
          return;
        }

        const records = result.transactions.filter((item) =>
          item.provider.toLowerCase() === transaction.provider.toLowerCase() && item.accountNumber === transaction.accountNumber);
        const selectedParentId = transaction.parentTransactionId ?? transaction.id;
        const selectedParent = records.find((item) => item.id === selectedParentId && item.parentTransactionId == null)
          ?? (!transaction.isSplitParent && transaction.parentTransactionId == null ? transaction : undefined);
        if (!selectedParent) {
          setLoadError('The imported parent transaction could not be found.');
          return;
        }
        const existing = records
          .filter((item) => item.parentTransactionId === selectedParent.id)
          .sort((left, right) => left.id - right.id)
          .map((item): SplitDraftLine => ({
            key: 'saved-' + item.id, transactionId: item.id,
            description: item.descriptionOverride || item.description,
            amount: absoluteAmountFor(item).toFixed(2),
            category: item.categoryOverride || item.category,
          }));
        if ((transaction.parentTransactionId != null && !existing.some((line) => line.transactionId === transaction.id))
          || (selectedParent.isSplitParent && existing.length < 2)) {
          setLoadError('The saved split lines could not be loaded.');
          return;
        }
        if (!selectedParent.isSplitParent && existing.length === 0 && absoluteAmountFor(selectedParent) < 0.02) {
          setLoadError('This transaction is too small to split into two positive amounts.');
          return;
        }
        const categoryOptions = [...new Set([
          ...providerCategoryOptions(selectedParent.provider, ruleOptions),
          selectedParent.category,
          ...existing.map((line) => line.category),
        ].filter((value) => typeof value === 'string' && value.trim() && value.trim().toLowerCase() !== 'no category'))].sort((a, b) => a.localeCompare(b));
        setLoaded({ parent: selectedParent, categoryOptions, existing });
        setChildren(existing.length ? existing : [newSplitLine('draft-1'), newSplitLine('draft-2')]);
        nextDraftKey.current = 3;
      } catch (error) {
        if (!signal.aborted) {
          setLoadFailure(classifyLoadFailure(error));
        }
        throw error;
      }
    });
  }, [client, load.run, transaction]);

  useEffect(() => { void reload(); }, [reload]);

  async function runWrite(operation: (signal: AbortSignal) => Promise<unknown>): Promise<boolean> {
    if (writing.current) {
      return false;
    }
    writing.current = true;
    setWriteFailure(null);
    try {
      return await write.run(async (signal) => {
        try {
          await operation(signal);
          return !signal.aborted;
        } catch (error) {
          if (!signal.aborted) {
            setWriteFailure(classifyLoadFailure(error));
          }
          throw error;
        }
      }) === true;
    } finally {
      writing.current = false;
    }
  }

  function changedLineFits(line: SplitDraftLine): boolean {
    return Boolean(loaded && loaded.existing.some((item) => item.key === line.key && item.transactionId === line.transactionId)
      && splitDraftRequest(loaded.existing.map((item) => item.key === line.key ? line : item), parentAmount));
  }

  return {
    parent, parentAmount, balance, children, categoryOptions: loaded?.categoryOptions ?? [],
    isLoading: load.isLoading || (!loaded && !loadFailure && !loadError),
    isSaving: write.isLoading, canSave: Boolean(parent && request),
    loadFailure, loadError, writeFailure, reload, changedLineFits,
    clearWriteFailure: () => setWriteFailure(null),
    addChild: () => {
      const key = 'draft-' + nextDraftKey.current++;
      setChildren((current) => [...current, newSplitLine(key)]);
    },
    removeChild: (key: string) => setChildren((current) => removeSplitLine(current, key)),
    setChild: (line: SplitDraftLine) => setChildren((current) => replaceSplitLine(current, line, parentAmount)),
    save: () => parent && request
      ? runWrite((signal) => client.saveSplit(parent.provider, parent.id, request, signal))
      : Promise.resolve(false),
    saveLine: (line: SplitDraftLine) => {
      const values = splitLineRequest(line);
      const id = line.transactionId;
      return parent && id != null && values && changedLineFits(line)
        ? runWrite((signal) => client.updateSplitLine(parent.provider, id, values, signal))
        : Promise.resolve(false);
    },
    revert: () => parent?.isSplitParent
      ? runWrite((signal) => client.removeSplit(parent.provider, parent.id, signal))
      : Promise.resolve(false),
  };
}
