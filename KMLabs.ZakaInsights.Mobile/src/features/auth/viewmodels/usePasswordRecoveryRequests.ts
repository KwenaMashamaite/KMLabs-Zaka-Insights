import { useCallback, useState } from 'react';
import { authRequestFailure, authRequestWasCancelled } from '../services/authRequestFailure';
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
            if (authRequestWasCancelled(error, signal)) return;
            const failure = authRequestFailure(error);
            const needsOperationCopy = nextOperation === 'open-email' || failure.status === 400;
            setFeedback(needsOperationCopy
              ? passwordRecoveryFailure(nextOperation, failure.status)
              : { title: failure.title, message: failure.message });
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
