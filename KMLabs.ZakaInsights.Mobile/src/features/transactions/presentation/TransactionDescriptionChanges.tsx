import { createContext, ReactNode, useContext, useEffect, useMemo, useRef } from 'react';
import { TransactionRecord } from '../models/TransactionApiTypes';

type Listener = (transaction: TransactionRecord) => void;

interface DescriptionChanges {
  subscribe: (routeKey: string, listener: Listener) => () => void;
  publish: (routeKey: string, transaction: TransactionRecord) => void;
}

const Context = createContext<DescriptionChanges | null>(null);

export function TransactionDescriptionChangesProvider({ children }: { children: ReactNode }) {
  const listeners = useRef(new Map<string, Listener>());
  const changes = useMemo<DescriptionChanges>(() => ({
    subscribe(routeKey, listener) {
      listeners.current.set(routeKey, listener);
      return () => {
        if (listeners.current.get(routeKey) === listener) {
          listeners.current.delete(routeKey);
        }
      };
    },
    publish(routeKey, transaction) {
      listeners.current.get(routeKey)?.(transaction);
    },
  }), []);

  return <Context.Provider value={changes}>{children}</Context.Provider>;
}

export function useTransactionDescriptionChanges(): DescriptionChanges {
  const changes = useContext(Context);
  if (!changes) {
    throw new Error('Transaction description changes are unavailable.');
  }
  return changes;
}

export function useTransactionDescriptionListener(routeKey: string, listener: Listener) {
  const { subscribe } = useTransactionDescriptionChanges();
  useEffect(() => subscribe(routeKey, listener), [listener, routeKey, subscribe]);
}
