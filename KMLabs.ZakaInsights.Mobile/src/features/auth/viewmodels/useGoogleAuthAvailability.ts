import { useFocusEffect } from '@react-navigation/native';
import { useCallback, useState } from 'react';
import { authApiClient } from '../services/AuthApiClient';

export function useGoogleAuthAvailability(): boolean {
  const [enabled, setEnabled] = useState(false);

  useFocusEffect(useCallback(() => {
    const request = new AbortController();
    setEnabled(false);

    async function loadAvailability() {
      try {
        const available = await authApiClient.getGoogleAvailability(request.signal);
        if (!request.signal.aborted) {
          setEnabled(available);
        }
      } catch {
        // Leave Google hidden when availability cannot be verified. Password auth remains available.
      }
    }

    void loadAvailability();
    return () => request.abort();
  }, []));

  return enabled;
}
