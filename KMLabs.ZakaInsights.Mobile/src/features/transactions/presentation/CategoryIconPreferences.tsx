import { createContext, type ReactNode, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { AppState } from 'react-native';
import type { AuthSession } from '../../auth/models/AuthSession';
import { useOnReconnect } from '../../../shared/connectivity/ConnectivityProvider';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import type { BankCategoryIcon } from '../models/BankCategoryIcon';
import type { CustomTransactionCategory } from '../models/CustomTransactionCategory';
import { TransactionsApiClient } from '../services/TransactionsApiClient';
import { bankCategoryIconFor, bankCategoryIconKey, replaceBankCategoryIcon } from '../viewmodels/bankCategoryIcons';

interface Preferences {
  iconFor: (category: string) => string | undefined;
  acceptBankIcon: (icon: BankCategoryIcon) => void;
  acceptCustom: (category: CustomTransactionCategory) => void;
  removeCustom: (id: number) => void;
  acceptSnapshot: (bank: BankCategoryIcon[] | undefined, custom: CustomTransactionCategory[]) => void;
}

const noOp = () => {};
const PreferencesContext = createContext<Preferences>({
  iconFor: () => undefined, acceptBankIcon: noOp, acceptCustom: noOp, removeCustom: noOp, acceptSnapshot: noOp,
});

export function useCategoryIconPreferences() {
  return useContext(PreferencesContext);
}

/** Keep presentation metadata once per signed-in account; never block financial views on icon loading. */
export function CategoryIconPreferencesProvider({ session, children }: { session: AuthSession; children: ReactNode }) {
  const client = useMemo(() => new TransactionsApiClient(createAuthenticatedApiHttpClient(session.accessToken)), [session.accessToken]);
  const currentClient = useRef(client);
  currentClient.current = client;
  const [bank, setBank] = useState<BankCategoryIcon[]>([]);
  const [custom, setCustom] = useState<CustomTransactionCategory[]>([]);
  const read = useRef<AbortController | null>(null);
  const revision = useRef(0);

  const invalidateRead = useCallback(() => {
    revision.current++;
    read.current?.abort();
    read.current = null;
  }, []);

  const refresh = useCallback(() => {
    if (read.current) return;
    const request = new AbortController();
    read.current = request;
    const startingRevision = revision.current;
    const api = currentClient.current;
    void Promise.allSettled([api.getBankCategoryIcons(request.signal), api.getCustomCategories(request.signal)])
      .then(([bankResult, customResult]) => {
        if (request.signal.aborted || startingRevision !== revision.current) return;
        if (bankResult.status === 'fulfilled' && Array.isArray(bankResult.value)) setBank(bankResult.value);
        if (customResult.status === 'fulfilled' && Array.isArray(customResult.value)) setCustom(customResult.value);
      }).finally(() => { if (read.current === request) read.current = null; });
  }, []);

  useOnReconnect(refresh);
  useEffect(() => {
    refresh();
    const subscription = AppState.addEventListener('change', (state) => { if (state === 'active') refresh(); });
    return () => { subscription.remove(); invalidateRead(); };
  }, [refresh, invalidateRead]);

  const acceptBankIcon = useCallback((icon: BankCategoryIcon) => {
    invalidateRead();
    setBank((previous) => replaceBankCategoryIcon(previous, icon));
  }, [invalidateRead]);
  const acceptCustom = useCallback((category: CustomTransactionCategory) => {
    invalidateRead();
    setCustom((previous) => [...previous.filter((item) => item.id !== category.id), category]);
  }, [invalidateRead]);
  const removeCustom = useCallback((id: number) => {
    invalidateRead();
    setCustom((previous) => previous.filter((item) => item.id !== id));
  }, [invalidateRead]);
  const acceptSnapshot = useCallback((bankIcons: BankCategoryIcon[] | undefined, customCategories: CustomTransactionCategory[]) => {
    invalidateRead();
    if (bankIcons) setBank(bankIcons);
    setCustom(customCategories);
  }, [invalidateRead]);
  const preferences = useMemo<Preferences>(() => ({
    iconFor: (category) => {
      const own = custom.find((item) => bankCategoryIconKey(item.name) === bankCategoryIconKey(category));
      return (own ? own.icon : bankCategoryIconFor(bank, category)) ?? undefined;
    },
    acceptBankIcon, acceptCustom, removeCustom, acceptSnapshot,
  }), [bank, custom, acceptBankIcon, acceptCustom, removeCustom, acceptSnapshot]);
  return <PreferencesContext.Provider value={preferences}>{children}</PreferencesContext.Provider>;
}
