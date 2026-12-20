import { useCallback, useEffect, useRef, useState } from 'react';
import { classifyLoadFailure, LoadFailure } from '../../../shared/feedback/LoadController';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { partitionFilterCategories, type FilterCategoryChoices } from './transactionFilterCategories';
import { providerCategoryOptions } from './transactionCategoryOperations';
import type { TransactionSplit } from '../models/TransactionSplit';
import { loadSplitEditorData, TransactionSplitLoadError } from './transactionSplitLoading';
import { absoluteAmountFor } from './transactionFormatting';
import { appendSplitLine, initialSplitLines, removeSplitLine, replaceSplitLine, splitBalance, splitDraftChanged, splitDraftRequest, splitLineRequest, SplitDraftLine } from './transactionSplitDraft';
import { useTransactionRequestState } from './useTransactionRequestState';

interface LoadedSplit {
  parent: TransactionRecord;
  categoryChoices: FilterCategoryChoices;
  existing: SplitDraftLine[];
  baseline: SplitDraftLine[];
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
        const [[split, ruleOptions], custom] = await Promise.all([loadSplitEditorData(client, transaction, signal, initial, snapshot), client.getCustomCategories(signal)]);
        if (signal.aborted) {
          return;
        }

        const selectedParent = split.parent;
        const existing = split.lines.map((item): SplitDraftLine => ({
          key: 'saved-' + item.id, transactionId: item.id,
          description: item.description,
          amount: absoluteAmountFor(item).toFixed(2),
          category: item.category,
        }));
        const baseline = existing.length ? existing : initialSplitLines(selectedParent, absoluteAmountFor(selectedParent));
        if (!baseline.length) {
          setLoadError('This transaction is too small to split into two positive amounts.');
          return;
        }
        const categoryChoices = partitionFilterCategories([
          ...providerCategoryOptions(selectedParent.provider, ruleOptions),
          selectedParent.category,
          ...existing.map((line) => line.category),
        ].filter((name) => typeof name === 'string' && name.trim().toLowerCase() !== 'no category'), custom);
        setLoaded({ parent: selectedParent, categoryChoices, existing, baseline });
        setChildren(baseline);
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

  const draftChanged = Boolean(loaded && splitDraftChanged(children, loaded.baseline));
  const canSave = Boolean(parent && request && (!parent.isSplitParent || draftChanged));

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
    parent, parentAmount, balance, children, categoryChoices: loaded?.categoryChoices ?? { bank: [], custom: [] },
    isLoading: (load.isLoading && !isRefreshing) || (!loaded && !loadFailure && !loadError && !isRefreshing),
    isRefreshing, refresh, draftChanged,
    isSaving: write.isLoading, canSave,
    loadFailure, loadError, writeFailure, splitConflict, reload, changedLineFits,
    clearWriteFailure: () => { setWriteFailure(null); setSplitConflict(false); },
    addChild: (line: SplitDraftLine) => {
      if (!parent || writing.current || refreshInFlight.current || !splitLineRequest(line)) {
        return false;
      }
      const key = 'draft-' + nextDraftKey.current++;
      setChildren((current) => appendSplitLine(current, key, line));
      return true;
    },
    removeChild: (key: string) => setChildren((current) => removeSplitLine(current, key)),
    setChild: (line: SplitDraftLine) => setChildren((current) => replaceSplitLine(current, line, parentAmount)),
    save: () => canSave && parent && request
      ? runWrite((signal) => client.saveSplit(parent.provider, parent.id, { ...request, expectUnsplit: !parent.isSplitParent }, signal))
      : Promise.resolve(false),
    saveLine: (line: SplitDraftLine) => {
      const values = splitLineRequest(line);
      const id = line.transactionId;
      const original = loaded?.existing.find((item) => item.transactionId === id);
      return parent && id != null && original && values && splitDraftChanged([line], [original]) && changedLineFits(line)
        ? runWrite((signal) => client.updateSplitLine(parent.provider, id, values, signal))
        : Promise.resolve(false);
    },
    revert: () => parent?.isSplitParent
      ? runWrite((signal) => client.removeSplit(parent.provider, parent.id, signal))
      : Promise.resolve(false),
  };
}
