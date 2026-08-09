import { useCallback, useEffect, useMemo, useState } from 'react';
import { TransactionOverrideRule } from '../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../services/ITransactionsApiClient';
import { useTransactionRequestState } from './useTransactionRequestState';

export interface FutureOverridesViewModel {
  rules: TransactionOverrideRule[];
  search: string;
  isLoading: boolean;
  error: string | null;
  setSearch: (value: string) => void;
  cancel: (rule: TransactionOverrideRule) => Promise<boolean>;
  reload: () => void;
}

export function useFutureOverridesViewModel(client: ITransactionsApiClient): FutureOverridesViewModel {
  const [rules, setRules] = useState<TransactionOverrideRule[]>([]);
  const [search, setSearch] = useState('');
  const request = useTransactionRequestState();

  const load = useCallback(async () => {
    const result = await request.run(async (signal) => {
      const loadedRules = await client.getOverrideRules(signal);
      setRules(loadedRules);
      return loadedRules;
    });
    return result;
  }, [client, request.run]);

  useEffect(() => {
    void load();
  }, [load]);

  const cancel = useCallback(async (rule: TransactionOverrideRule) => {
    const result = await request.run(async (signal) => {
      await client.removeOverrideRule(rule.provider, rule.id, signal);
      return true;
    });
    if (result) {
      setRules((current) => current.filter((item) => item.id !== rule.id || item.provider !== rule.provider));
    }
    return result === true;
  }, [client, request.run]);

  const filteredRules = useMemo(() => rules.filter((rule) => `${rule.description} ${rule.overrideCategory} ${rule.provider}`.toLowerCase().includes(search.trim().toLowerCase())), [rules, search]);

  return { rules: filteredRules, search, isLoading: request.isLoading, error: request.error, setSearch, cancel, reload: () => void load() };
}
