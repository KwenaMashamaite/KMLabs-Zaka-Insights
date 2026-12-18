import { useFocusEffect } from '@react-navigation/native';
import { useCallback, useRef, useState } from 'react';
import { errorMessageOf } from '../../../shared/errors/errors';

export function useOpenBudgetRecord() {
  const [pending, setPending] = useState<number | null>(null);
  const [failure, setFailure] = useState<string | null>(null);
  const request = useRef<AbortController | null>(null);

  useFocusEffect(useCallback(() => {
    setPending(null);
    return () => {
      request.current?.abort();
      request.current = null;
    };
  }, []));

  async function open(id: number, resolve: (signal: AbortSignal) => Promise<(() => void) | null>) {
    if (request.current) return;
    const controller = new AbortController();
    request.current = controller;
    setFailure(null);
    setPending(id);
    try {
      const navigate = await resolve(controller.signal);
      if (controller.signal.aborted) return;
      if (navigate) navigate();
      else setFailure('This budget item is no longer available.');
    } catch (error) {
      if (!controller.signal.aborted) setFailure(errorMessageOf(error, 'Couldn’t open this budget item. Try again.'));
    } finally {
      if (request.current === controller) request.current = null;
      if (!controller.signal.aborted) setPending(null);
    }
  }

  return { open, pending, failure };
}
