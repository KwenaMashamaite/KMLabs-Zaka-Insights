import { Alert } from 'react-native';

export function notifyBiometricPreferenceError() {
  Alert.alert(
    'Biometric sign-in',
    'You are signed in, but your biometric sign-in preference could not be updated on this phone.',
  );
}