import type { AuthSessionActivator, AuthTokenResponse } from '../models/AuthApiTypes';
import type { BiometricCredential } from '../models/BiometricCredential';
import type { BiometricSignInPreference } from '../models/BiometricSignInPreference';

/** Determines the change to apply after a successful sign-in. Google cannot supply a password. */
export function resolveBiometricPreference(
  selected: boolean,
  previouslyEnabled: boolean,
  credential: BiometricCredential | null,
): BiometricSignInPreference {
  if (selected && credential) {
    return { kind: 'enable', credential };
  }

  if (previouslyEnabled && (!selected || !credential)) {
    return { kind: 'disable' };
  }

  return { kind: 'unchanged' };
}

interface CompleteAuthenticatedSignInDependencies {
  rememberAccount: () => Promise<void>;
  authenticate: AuthSessionActivator;
  applyPreference: () => Promise<void>;
  onPreferenceError: () => void;
}

/** Finishes optional biometric setup after saving the verified session, but before activating Home. */
export async function completeAuthenticatedSignIn(
  token: AuthTokenResponse,
  dependencies: CompleteAuthenticatedSignInDependencies,
): Promise<void> {
  await dependencies.rememberAccount();
  await dependencies.authenticate(token, async () => {
    try {
      await dependencies.applyPreference();
    } catch {
      dependencies.onPreferenceError();
    }
  });
}