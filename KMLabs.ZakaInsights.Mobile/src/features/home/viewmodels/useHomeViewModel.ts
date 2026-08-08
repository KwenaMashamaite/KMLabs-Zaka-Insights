import { useMemo } from 'react';
import { AuthSession } from '../../auth/models/AuthSession';

export interface HomeViewModel {
  displayName: string;
  hasFinancialData: boolean;
}

export function useHomeViewModel(
  session: AuthSession | null,
): HomeViewModel {
  return useMemo(
    () => ({
      displayName: session?.profile.name || 'there',
      hasFinancialData: false,
    }),
    [session?.profile.name],
  );
}
