import { useCallback, useState } from 'react';
import { AuthApiError } from '../services/AuthApiClient';
import {
  VerificationFeedback, VerificationOperation, VerificationRequestGate, VerificationSessionError, verificationFailure,
} from '../services/verificationCode';
import { useAuthRequestState } from './useAuthRequestState';

export function useVerificationRequestState() {
  const requestState = useAuthRequestState();
  const [gate] = useState(() => new VerificationRequestGate());
  const [feedback, setFeedback] = useState<VerificationFeedback>();
  const [activeOperation, setActiveOperation] = useState<VerificationOperation>();

  const clearFeedback = useCallback(() => {
    setFeedback((current) => current?.restartRequired ? current : undefined);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const showFeedback = useCallback((next: VerificationFeedback) => {
    setFeedback(next);
    requestState.clearMessages();
  }, [requestState.clearMessages]);

  const run = useCallback(async (
    operation: VerificationOperation,
    request: (signal: AbortSignal) => Promise<void>,
  ) => {
    await gate.run(async () => {
      setActiveOperation(operation);
      try {
        await requestState.runRequest(async (signal) => {
          setFeedback(undefined);
          try {
            await request(signal);
          } catch (error) {
            if (error instanceof Error && error.name === 'AbortError') {
              throw error;
            }

            setFeedback(verificationFailure(
              operation,
              error instanceof AuthApiError ? error.statusCode : undefined,
              error instanceof VerificationSessionError,
            ));
          }
        });
      } finally {
        setActiveOperation(undefined);
      }
    });
  }, [gate, requestState.runRequest]);

  return { ...requestState, activeOperation, feedback, clearFeedback, showFeedback, run };
}
