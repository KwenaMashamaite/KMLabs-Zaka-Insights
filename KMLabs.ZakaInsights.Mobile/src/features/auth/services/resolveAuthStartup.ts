import type { BiometricAvailability } from '../models/BiometricAvailability';

export interface AuthStartupDependencies {
  restoreSession: () => Promise<boolean>;
  getAvailability: () => Promise<BiometricAvailability>;
  isBiometricEnabled: () => Promise<boolean>;
  hasAccountData: () => Promise<boolean>;
}

export type AuthStartupDecision = 'restored' | 'biometric' | 'login' | 'welcome';

/** Restores the session before checking whether a native biometric prompt is appropriate. */
export async function resolveAuthStartup(dependencies: AuthStartupDependencies): Promise<AuthStartupDecision> {
  if (await dependencies.restoreSession()) {
    return 'restored';
  }

  const [availability, enabled, hasAccount] = await Promise.all([
    dependencies.getAvailability(),
    dependencies.isBiometricEnabled(),
    dependencies.hasAccountData(),
  ]);

  if (availability.isAvailable && enabled) {
    return 'biometric';
  }

  return enabled || hasAccount ? 'login' : 'welcome';
}
