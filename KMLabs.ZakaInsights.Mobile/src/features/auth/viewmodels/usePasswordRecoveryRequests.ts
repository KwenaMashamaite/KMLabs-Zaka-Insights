import { useCallback, useState } from 'react';
import { AuthApiError } from '../services/AuthApiClient';
import {
  PasswordRecoveryFeedback, PasswordRecoveryOperation, PasswordRecoveryRequestGate, passwordRecoveryFailure,
} from '../services/passwordRecovery';
import { useAuthRequestState } from './useAuthRequestState';

export function usePasswordRecoveryRequests() {
  const requestState = useAuthRequestState();
  const [gate] = useState(() => new PasswordRecoveryRequestGate());
  const [operation, setOperation] = useState<PasswordRecoveryOperation>();
  const [feedback, setFeedback] = useState<PasswordRecoveryFeedback>();
  const [notice, setNotice] = useState<string>();

  const clearFeedback = useCallback(() => {
    setFeedback(undefined);
    setNotice(undefined);
  }, []);

  const run = useCallback(async (
    nextOperation: PasswordRecoveryOperation,
    request: (signal: AbortSignal) => Promise<void>,
  ) => {
    await gate.run(async () => {
      setOperation(nextOperation);
      clearFeedback();
      try {
        await requestState.runRequest(async (signal) => {
          try {
            await request(signal);
          } catch (error) {
            if (error instanceof Error && error.name === 'AbortError') {
              throw error;
            }

            setFeedback(passwordRecoveryFailure(
              nextOperation,
              error instanceof AuthApiError ? error.statusCode : undefined,
            ));
          }
        });
      } finally {
        setOperation(undefined);
      }
    });
  }, [clearFeedback, gate, requestState.runRequest]);

  return {
    isBusy: requestState.isBusy,
    operation,
    feedback,
    notice,
    clearFeedback,
    run,
    setNotice,
  };
}
