import { useCallback, useEffect, useRef, useState } from 'react';
import { classifyLoadFailure, LoadFailure } from '../../../shared/feedback/LoadController';
import { TransactionRecord } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { hasTransactionCategoryChanges, providerCategoryOptions, saveTransactionCategory, selectedProviderCategory } from './transactionCategoryOperations';
import { categoryPickerNames, partitionFilterCategories, type FilterCategoryChoices } from './transactionFilterCategories';
import { useTransactionRequestState } from './useTransactionRequestState';

export function useChangeTransactionCategoryViewModel(client: ITransactionsApiClient, transaction: TransactionRecord) {
  const [categoryChoices, setCategoryChoices] = useState<FilterCategoryChoices>({ bank: [], custom: [] });
  const categoryOptions = categoryPickerNames(categoryChoices);
  const [categoriesLoaded, setCategoriesLoaded] = useState(false);
  const [draft, setDraft] = useState('');
  const [applyToMatching, setApplyToMatching] = useState(false);
  const [applyToFuture, setApplyToFuture] = useState(false);
  const [validationError, setValidationError] = useState<string | null>(null);
  const [loadFailure, setLoadFailure] = useState<LoadFailure | null>(null);
  const [saveFailure, setSaveFailure] = useState<LoadFailure | null>(null);
  const loadRequest = useTransactionRequestState();
  const saveRequest = useTransactionRequestState();
  const saving = useRef(false);
  const category = selectedProviderCategory(draft, categoryOptions);
  const currentCategory = transaction.categoryOverride || transaction.category;
  const canSave = categoriesLoaded && !loadRequest.isLoading && !loadFailure && !saveRequest.isLoading
    && hasTransactionCategoryChanges(currentCategory, category, applyToMatching, applyToFuture);


  const loadCategories = useCallback(async () => {
    setLoadFailure(null);
    await loadRequest.run(async (signal) => {
      try {
        const [options, custom] = await Promise.all([client.getCategoryOptions(signal, transaction.provider), client.getCustomCategories(signal)]);
        if (!signal.aborted) {
          setCategoryChoices(partitionFilterCategories(providerCategoryOptions(transaction.provider, options), custom));
          setCategoriesLoaded(true);
        }
      } catch (error) {
        if (!signal.aborted) {
          setLoadFailure(classifyLoadFailure(error));
        }
        throw error;
      }
    });
  }, [client, loadRequest.run, transaction.provider]);

  useEffect(() => { void loadCategories(); }, [loadCategories]);

  const save = async () => {
    if (saving.current || !canSave) {
      return undefined;
    }
    if (!category) {
      setValidationError('Choose an available category.');
      return undefined;
    }

    saving.current = true;
    setValidationError(null);
    setSaveFailure(null);
    try {
      return await saveRequest.run(async (signal) => {
        try {
          const updated = await saveTransactionCategory(client, transaction, category, categoryOptions, applyToMatching, applyToFuture, signal);
          return signal.aborted ? undefined : updated;
        } catch (error) {
          if (!signal.aborted) {
            setSaveFailure(classifyLoadFailure(error));
          }
          throw error;
        }
      });
    } finally {
      saving.current = false;
    }
  };

  return {
    category, categoryOptions, categoryChoices, categoriesLoaded, applyToMatching, applyToFuture, canSave,
    isLoadingCategories: loadRequest.isLoading, isSaving: saveRequest.isLoading,
    loadFailure, saveFailure, validationError,
    loadCategories, setApplyToMatching, setApplyToFuture, save,
    setCategory: (value: string) => {
      setValidationError(null);
      setSaveFailure(null);
      setDraft(value);
    },
  };
}
