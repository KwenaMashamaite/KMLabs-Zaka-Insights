import { createContext, ReactNode, useContext, useMemo, useSyncExternalStore } from 'react';
import { SignOutConfirmationController } from '../viewmodels/SignOutConfirmationController';
import { SignOutConfirmationSheet } from './components/SignOutConfirmationSheet';

interface SignOutConfirmationProviderProps {
  children: ReactNode;
  onSignOut: () => Promise<void>;
}

const SignOutConfirmationContext = createContext<(() => void) | null>(null);

export function SignOutConfirmationProvider({ children, onSignOut }: SignOutConfirmationProviderProps) {
  const controller = useMemo(() => new SignOutConfirmationController(onSignOut), [onSignOut]);
  const phase = useSyncExternalStore(controller.subscribe, controller.getSnapshot, controller.getSnapshot);

  return (
    <SignOutConfirmationContext.Provider value={controller.request}>
      {children}
      <SignOutConfirmationSheet phase={phase} onCancel={controller.cancel} onConfirm={() => { void controller.confirm(); }} />
    </SignOutConfirmationContext.Provider>
  );
}

export function useSignOutConfirmation(): () => void {
  const request = useContext(SignOutConfirmationContext);
  if (!request) {
    throw new Error('useSignOutConfirmation must be used inside SignOutConfirmationProvider.');
  }

  return request;
}