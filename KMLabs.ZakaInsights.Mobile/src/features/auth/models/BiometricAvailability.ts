export type BiometricKind = 'fingerprint' | 'face' | 'iris' | 'biometric';

export interface BiometricAvailability {
  isAvailable: boolean;
  kind: BiometricKind;
  label: string;
}
