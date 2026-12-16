import * as LocalAuthentication from 'expo-local-authentication';
import * as SecureStore from 'expo-secure-store';
import { runAuthCleanup } from './authCleanup';
import { BiometricAvailability, BiometricKind } from '../models/BiometricAvailability';
import { BiometricCredential } from '../models/BiometricCredential';
import { BiometricSignInPreference } from '../models/BiometricSignInPreference';

const credentialKey = 'zaka-insights.auth.biometric.credential';
const enabledKey = 'zaka-insights.auth.biometric.enabled';
const accountMarkerKey = 'zaka-insights.auth.account.exists';

const protectedCredentialOptions: SecureStore.SecureStoreOptions = {
  requireAuthentication: true,
  authenticationPrompt: 'Confirm your identity to use biometric sign-in.',
};

const unprotectedDeleteOptions: SecureStore.SecureStoreOptions = {
  requireAuthentication: false,
};

export class BiometricAuthenticationCancelledError extends Error {
  public constructor() {
    super('Biometric authentication was cancelled.');
    this.name = 'BiometricAuthenticationCancelledError';
  }
}

export class BiometricPreferenceReadError extends Error {
  public constructor() {
    super('Secure sign-in preferences could not be read.');
    this.name = 'BiometricPreferenceReadError';
  }
}

function isCancellationError(error: unknown): boolean {
  return error instanceof Error && /user[_ ]?cancel|cancelled|canceled/i.test(error.message);
}

function getBiometricLabel(types: LocalAuthentication.AuthenticationType[]): { kind: BiometricKind; label: string } {
  const hasFingerprint = types.includes(LocalAuthentication.AuthenticationType.FINGERPRINT);
  const hasFace = types.includes(LocalAuthentication.AuthenticationType.FACIAL_RECOGNITION);
  const hasIris = types.includes(LocalAuthentication.AuthenticationType.IRIS);

  if (hasFingerprint && hasFace) {
    return { kind: 'biometric', label: 'fingerprint or face unlock' };
  }

  if (hasFingerprint) {
    return { kind: 'fingerprint', label: 'fingerprint' };
  }

  if (hasFace) {
    return { kind: 'face', label: 'face unlock' };
  }

  if (hasIris) {
    return { kind: 'iris', label: 'iris scan' };
  }

  return { kind: 'biometric', label: 'biometrics' };
}

export interface IBiometricAuthService {
  getAvailability(): Promise<BiometricAvailability>;
  isEnabled(): Promise<boolean>;
  isEnabledForStartup(): Promise<boolean>;
  hasAccountData(): Promise<boolean>;
  rememberAccount(): Promise<void>;
  saveCredential(credential: BiometricCredential): Promise<void>;
  readEnrolledEmail(): Promise<string | null>;
  clearCredential(): Promise<void>;
  clearAll(): Promise<void>;
  setPendingCredential(credential: BiometricCredential): void;
  setPendingPreference(preference: BiometricSignInPreference): void;
  applyPreference(preference: BiometricSignInPreference): Promise<void>;
  finalizePendingPreference(): Promise<void>;
  clearPendingCredential(): void;
}

export class BiometricAuthService implements IBiometricAuthService {
  private pendingPreference: BiometricSignInPreference | null = null;

  public async getAvailability(): Promise<BiometricAvailability> {
    try {
      const [hasHardware, isEnrolled, supportedTypes] = await Promise.all([
        LocalAuthentication.hasHardwareAsync(),
        LocalAuthentication.isEnrolledAsync(),
        LocalAuthentication.supportedAuthenticationTypesAsync(),
      ]);
      const biometric = getBiometricLabel(supportedTypes);
      const isAvailable = hasHardware && isEnrolled && SecureStore.canUseBiometricAuthentication();

      return { ...biometric, isAvailable };
    } catch {
      return { isAvailable: false, kind: 'biometric', label: 'biometrics' };
    }
  }

  public async isEnabledForStartup(): Promise<boolean> {
    try {
      return (await SecureStore.getItemAsync(enabledKey)) === 'true';
    } catch {
      throw new BiometricPreferenceReadError();
    }
  }

  public async isEnabled(): Promise<boolean> {
    try {
      return await this.isEnabledForStartup();
    } catch {
      return false;
    }
  }

  public async hasAccountData(): Promise<boolean> {
    try {
      return (await SecureStore.getItemAsync(accountMarkerKey)) === 'true';
    } catch {
      return false;
    }
  }

  public async rememberAccount(): Promise<void> {
    await SecureStore.setItemAsync(accountMarkerKey, 'true');
  }

  public async saveCredential(credential: BiometricCredential): Promise<void> {
    await SecureStore.setItemAsync(credentialKey, JSON.stringify({ email: credential.email }), protectedCredentialOptions);
    await SecureStore.setItemAsync(enabledKey, 'true');
    await this.rememberAccount();
  }

  public async readEnrolledEmail(): Promise<string | null> {
    let value: string | null;

    try {
      value = await SecureStore.getItemAsync(credentialKey, protectedCredentialOptions);
    } catch (error) {
      if (isCancellationError(error)) {
        throw new BiometricAuthenticationCancelledError();
      }

      throw error;
    }

    if (!value) {
      return null;
    }

    try {
      const credential = JSON.parse(value) as Pick<BiometricCredential, 'email'>;

      if (typeof credential.email !== 'string' || !credential.email.trim()) {
        await this.clearCredential();
        return null;
      }

      return credential.email;
    } catch {
      await this.clearCredential();
      return null;
    }
  }

  public async clearCredential(): Promise<void> {
    await Promise.all([
      SecureStore.deleteItemAsync(credentialKey, unprotectedDeleteOptions),
      SecureStore.deleteItemAsync(enabledKey, unprotectedDeleteOptions),
    ]);
  }

  public async clearAll(): Promise<void> {
    this.clearPendingCredential();

    await runAuthCleanup([
      () => SecureStore.deleteItemAsync(credentialKey, unprotectedDeleteOptions),
      () => SecureStore.deleteItemAsync(enabledKey, unprotectedDeleteOptions),
      () => SecureStore.deleteItemAsync(accountMarkerKey, unprotectedDeleteOptions),
    ]);
  }

  public setPendingCredential(credential: BiometricCredential): void {
    this.setPendingPreference({ kind: 'enable', credential });
  }

  public setPendingPreference(preference: BiometricSignInPreference): void {
    this.pendingPreference = preference;
  }

  public async applyPreference(preference: BiometricSignInPreference): Promise<void> {
    if (preference.kind === 'enable') {
      await this.saveCredential(preference.credential);
    } else if (preference.kind === 'disable') {
      await this.clearCredential();
    }
  }

  public async finalizePendingPreference(): Promise<void> {
    const preference = this.pendingPreference;
    this.pendingPreference = null;

    if (preference) {
      await this.applyPreference(preference);
    }
  }

  public clearPendingCredential(): void {
    this.pendingPreference = null;
  }
}

export const biometricAuthService = new BiometricAuthService();
