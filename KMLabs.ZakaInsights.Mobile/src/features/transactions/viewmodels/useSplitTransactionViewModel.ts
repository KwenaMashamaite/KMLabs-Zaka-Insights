import { useCallback, useEffect, useRef, useState } from 'react';
import { classifyLoadFailure, LoadFailure } from '../../../shared/feedback/LoadController';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { providerCategoryOptions } from './transactionCategoryOperations';
import type { TransactionSplit } from '../models/TransactionSplit';
import { loadSplitEditorData, TransactionSplitLoadError } from './transactionSplitLoading';
import { absoluteAmountFor } from './transactionFormatting';
import { newSplitLine, removeSplitLine, replaceSplitLine, splitBalance, splitDraftRequest, splitLineRequest, SplitDraftLine } from './transactionSplitDraft';
import { useTransactionRequestState } from './useTransactionRequestState';

interface LoadedSplit {
  parent: TransactionRecord;
  categoryOptions: string[];
  existing: SplitDraftLine[];
}

export function useSplitTransactionViewModel(client: ITransactionsApiClient, transaction: TransactionRecord, snapshot?: TransactionSplit) {
  const [loaded, setLoaded] = useState<LoadedSplit | null>(null);
  const [children, setChildren] = useState<SplitDraftLine[]>([]);
  const [loadFailure, setLoadFailure] = useState<LoadFailure | null>(null);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [splitConflict, setSplitConflict] = useState(false);
  const [writeFailure, setWriteFailure] = useState<LoadFailure | null>(null);
  const load = useTransactionRequestState();
  const write = useTransactionRequestState();
  const refreshInFlight = useRef(false);
  const nextDraftKey = useRef(0);
  const writing = useRef(false);
  const parent = loaded?.parent;
  const parentAmount = absoluteAmountFor(parent ?? transaction);
  const balance = splitBalance(children, parentAmount);
  const request = splitDraftRequest(children, parentAmount);

  const reload = useCallback(async (initial = false) => {
    setLoadError(null);
    setLoadFailure(null);
    await load.run(async (signal) => {
      try {
        const [split, ruleOptions] = await loadSplitEditorData(client, transaction, signal, initial, snapshot);
        if (signal.aborted) {
          return;
        }

        const selectedParent = split.parent;
        const existing = split.lines.map((item): SplitDraftLine => ({
          key: 'saved-' + item.id, transactionId: item.id,
          description: item.descriptionOverride || item.description,
          amount: absoluteAmountFor(item).toFixed(2),
          category: item.categoryOverride || item.category,
        }));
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
          if (error instanceof TransactionSplitLoadError) {
            setLoadError(error.message);
          } else {
            setLoadFailure(classifyLoadFailure(error));
          }
        }
        throw error;
      }
    });
  }, [client, load.run, transaction, snapshot]);

  useEffect(() => { void reload(true); }, [reload]);

  const draftChanged = Boolean(loaded && (loaded.existing.length ? (
    children.length !== loaded.existing.length || children.some((line, index) => {
      const saved = loaded.existing[index];
      return !saved || line.key !== saved.key || line.description !== saved.description
        || line.amount !== saved.amount || line.category !== saved.category;
    })
  ) : children.length !== 2 || children.some((line) => line.description || line.amount || line.category)));

  async function refresh() {
    if (draftChanged || writing.current || load.isLoading || refreshInFlight.current) {
      return;
    }
    refreshInFlight.current = true;
    setIsRefreshing(true);
    try {
      await reload();
    } finally {
      refreshInFlight.current = false;
      setIsRefreshing(false);
    }
  }

  async function runWrite(operation: (signal: AbortSignal) => Promise<unknown>): Promise<boolean> {
    if (writing.current || refreshInFlight.current) {
      return false;
    }
    writing.current = true;
    setWriteFailure(null);
    setSplitConflict(false);
    try {
      return await write.run(async (signal) => {
        try {
          await operation(signal);
          return !signal.aborted;
        } catch (error) {
          if (!signal.aborted) {
            if (typeof error === 'object' && error !== null && 'statusCode' in error && error.statusCode === 409) {
              setSplitConflict(true);
            } else {
              setWriteFailure(classifyLoadFailure(error));
            }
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
    isLoading: (load.isLoading && !isRefreshing) || (!loaded && !loadFailure && !loadError && !isRefreshing),
    isRefreshing, refresh, draftChanged,
    isSaving: write.isLoading, canSave: Boolean(parent && request),
    loadFailure, loadError, writeFailure, splitConflict, reload, changedLineFits,
    clearWriteFailure: () => { setWriteFailure(null); setSplitConflict(false); },
    addChild: () => {
      const key = 'draft-' + nextDraftKey.current++;
      setChildren((current) => [...current, newSplitLine(key)]);
    },
    removeChild: (key: string) => setChildren((current) => removeSplitLine(current, key)),
    setChild: (line: SplitDraftLine) => setChildren((current) => replaceSplitLine(current, line, parentAmount)),
    save: () => parent && request
      ? runWrite((signal) => client.saveSplit(parent.provider, parent.id, { ...request, expectUnsplit: !parent.isSplitParent }, signal))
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
