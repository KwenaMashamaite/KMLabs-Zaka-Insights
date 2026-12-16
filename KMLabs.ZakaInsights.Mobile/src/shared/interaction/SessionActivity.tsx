import { createContext, type ReactNode, useContext } from 'react';

const SessionActivity = createContext<() => void>(() => undefined);

export function SessionActivityProvider({ record, children }: { record: () => void; children: ReactNode }) {
  return <SessionActivity.Provider value={record}>{children}</SessionActivity.Provider>;
}

/** Only invoke from native events caused by a person, not re-renders or effects. */
export function useSessionInteraction(): () => void { return useContext(SessionActivity); }
