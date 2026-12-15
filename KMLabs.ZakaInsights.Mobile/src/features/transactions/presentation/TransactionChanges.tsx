import { createContext, ReactNode, useContext, useEffect, useMemo, useRef } from 'react';
import { TransactionRecord } from '../models/TransactionApiTypes';

export type TransactionChangeKind = 'description' | 'category';

type Listener = (transaction: TransactionRecord, kind: TransactionChangeKind) => void;

interface TransactionChanges {
  subscribe: (routeKey: string, listener: Listener) => () => void;
  publish: (routeKey: string, transaction: TransactionRecord, kind?: TransactionChangeKind) => void;
}

const Context = createContext<TransactionChanges | null>(null);

export function TransactionChangesProvider({ children }: { children: ReactNode }) {
  const listeners = useRef(new Map<string, Listener>());
  const changes = useMemo<TransactionChanges>(() => ({
    subscribe(routeKey, listener) {
      listeners.current.set(routeKey, listener);
      return () => {
        if (listeners.current.get(routeKey) === listener) {
          listeners.current.delete(routeKey);
        }
      };
    },
    publish(routeKey, transaction, kind = 'description') {
      listeners.current.get(routeKey)?.(transaction, kind);
    },
  }), []);

  return <Context.Provider value={changes}>{children}</Context.Provider>;
}

export function useTransactionChanges(): TransactionChanges {
  const changes = useContext(Context);
  if (!changes) {
    throw new Error('Transaction changes are unavailable.');
  }
  return changes;
}

export function useTransactionChangeListener(routeKey: string, listener: Listener) {
  const { subscribe } = useTransactionChanges();
  useEffect(() => subscribe(routeKey, listener), [listener, routeKey, subscribe]);
}
