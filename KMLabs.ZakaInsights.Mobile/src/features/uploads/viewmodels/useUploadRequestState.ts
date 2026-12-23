import { runWithBackgroundUpload } from '../services/backgroundUpload';
import { errorMessageOf } from '../../../shared/errors/errors';
import { useCallback, useEffect, useRef, useState } from 'react';

export interface UploadRequestState {
  isLoading: boolean;
  error: string | null;
}

export function useUploadRequestState(): UploadRequestState & {
  run: <T>(operation: (signal: AbortSignal) => Promise<T>) => Promise<T | undefined>;
} {
  const [state, setState] = useState<UploadRequestState>({ isLoading: false, error: null });
  const controllerRef = useRef<AbortController | null>(null);

  const run = useCallback(async <T,>(operation: (signal: AbortSignal) => Promise<T>): Promise<T | undefined> => {
    controllerRef.current?.abort();
    const controller = new AbortController();
    controllerRef.current = controller;
    setState({ isLoading: true, error: null });

    try {
      const result = await runWithBackgroundUpload(controller.signal, operation);
      if (!controller.signal.aborted) {
        setState({ isLoading: false, error: null });
      }
      return result;
    } catch (error) {
      if (controller.signal.aborted) {
        return undefined;
      }

      const message = errorMessageOf(error, 'The upload request could not be completed.') || null;
      setState({ isLoading: false, error: message });
      return undefined;
    }
  }, []);

  useEffect(() => () => controllerRef.current?.abort(), []);

  return { ...state, run };
}
