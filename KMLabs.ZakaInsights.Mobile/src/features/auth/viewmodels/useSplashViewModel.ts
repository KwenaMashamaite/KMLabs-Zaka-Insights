import { useEffect } from 'react';

const splashDurationMs = 1500;

export interface SplashViewModel {
  isLoading: boolean;
}

export function useSplashViewModel(onComplete: () => void): SplashViewModel {
  useEffect(() => {
    const timer = setTimeout(onComplete, splashDurationMs);
    return () => clearTimeout(timer);
  }, [onComplete]);

  return { isLoading: true };
}
