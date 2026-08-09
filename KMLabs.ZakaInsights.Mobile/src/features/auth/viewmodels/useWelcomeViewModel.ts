import { useCallback } from 'react';
import { AuthStackNavigation } from '../models/AuthNavigation';

export interface WelcomeViewModel {
  isBusy: boolean;
  goToLogin: () => void;
  goToRegister: () => void;
}

export function useWelcomeViewModel(navigation: AuthStackNavigation): WelcomeViewModel {
  const goToLogin = useCallback(() => navigation.replace('Login'), [navigation]);
  const goToRegister = useCallback(() => navigation.replace('Register'), [navigation]);

  return {
    isBusy: false,
    goToLogin,
    goToRegister,
  };
}
