import type { BiometricCredential } from './BiometricCredential';

export type BiometricSignInPreference =
  | { kind: 'unchanged' }
  | { kind: 'enable'; credential: BiometricCredential }
  | { kind: 'disable' };