import { useEffect, useState } from 'react';
import { AppState } from 'react-native';
import { verificationExpiryTime, verificationHasExpired } from '../services/verificationCode';

export function useVerificationExpiry(expiresAt: string | null): boolean {
  const [now, setNow] = useState(Date.now);
  const expiry = verificationExpiryTime(expiresAt);

  useEffect(() => {
    let timer: ReturnType<typeof setTimeout> | undefined;

    function updateTime() {
      const current = Date.now();
      setNow(current);
      if (timer) {
        clearTimeout(timer);
      }

      if (expiry !== null && expiry > current) {
        timer = setTimeout(updateTime, Math.min(expiry - current, 2_147_483_647));
      }
    }

    updateTime();
    const subscription = AppState.addEventListener('change', (state) => {
      if (state === 'active') {
        updateTime();
      }
    });

    return () => {
      if (timer) {
        clearTimeout(timer);
      }
      subscription.remove();
    };
  }, [expiry]);

  return verificationHasExpired(expiry, now);
}
