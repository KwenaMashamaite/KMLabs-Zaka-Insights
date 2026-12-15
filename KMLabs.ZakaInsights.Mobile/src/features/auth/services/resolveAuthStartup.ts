import type { BiometricAvailability } from '../models/BiometricAvailability';

export interface AuthStartupDependencies {
  restoreSession: () => Promise<boolean>;
  getAvailability: () => Promise<BiometricAvailability>;
  isBiometricEnabled: () => Promise<boolean>;
  hasAccountData: () => Promise<boolean>;
}

export type AuthStartupDecision = 'restored' | 'biometric' | 'login' | 'welcome';

/** Requires biometric sign-in before any session restoration when the user has opted in. */
export async function resolveAuthStartup(dependencies: AuthStartupDependencies): Promise<AuthStartupDecision> {
  if (await dependencies.isBiometricEnabled()) {
    const availability = await dependencies.getAvailability();
    return availability.isAvailable ? 'biometric' : 'login';
  }

  if (await dependencies.restoreSession()) {
    return 'restored';
  }

  return await dependencies.hasAccountData() ? 'login' : 'welcome';
}
