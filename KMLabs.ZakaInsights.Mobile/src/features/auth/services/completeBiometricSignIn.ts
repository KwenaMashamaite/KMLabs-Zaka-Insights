import type { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import type { AuthStackParamList } from '../models/AuthNavigation';
import type { BiometricCredential } from '../models/BiometricCredential';

export interface BiometricSignInDependencies {
  readCredential: () => Promise<BiometricCredential | null>;
  clearCredential: () => Promise<void>;
  login: (credential: BiometricCredential) => Promise<AuthSignInResponse>;
  rememberAccount: () => Promise<void>;
  setPendingCredential: (credential: BiometricCredential) => void;
  onAuthenticated: (token: AuthTokenResponse) => Promise<void>;
  onVerificationRequired: (params: AuthStackParamList['VerifySignIn']) => void;
  onCancelled: () => void;
}

/** Completes one native biometric attempt and falls back to the password form on failure. */
export async function completeBiometricSignIn(dependencies: BiometricSignInDependencies): Promise<void> {
  try {
    const credential = await dependencies.readCredential();

    if (!credential) {
      await dependencies.clearCredential();
      dependencies.onCancelled();
      return;
    }

    const result = await dependencies.login(credential);

    if (result.requiresOtp) {
      if (!result.otpChallengeId) {
        dependencies.onCancelled();
        return;
      }

      dependencies.setPendingCredential(credential);
      dependencies.onVerificationRequired({
        email: credential.email,
        maskedEmail: result.maskedEmail || credential.email,
        otpChallengeId: result.otpChallengeId,
        otpCodeLength: result.otpCodeLength || 6,
        otpExpiresAt: result.otpExpiresAt ?? null,
      });
      return;
    }

    if (!result.token) {
      dependencies.onCancelled();
      return;
    }

    await dependencies.rememberAccount();
    await dependencies.onAuthenticated(result.token);
  } catch {
    dependencies.onCancelled();
  }
}
