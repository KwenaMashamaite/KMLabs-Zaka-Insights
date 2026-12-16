import { useCallback, useState } from 'react';
import { authRequestFailure, authRequestWasCancelled } from '../services/authRequestFailure';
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
            if (authRequestWasCancelled(error, signal)) return;
            const failure = authRequestFailure(error);
            const acceptedCode = error instanceof VerificationSessionError;
            setFeedback(acceptedCode || failure.status === 400
              ? verificationFailure(operation, failure.status, acceptedCode)
              : { title: failure.title, message: failure.message });
          }
        });
      } finally {
        setActiveOperation(undefined);
      }
    });
  }, [gate, requestState.runRequest]);

  return { ...requestState, activeOperation, feedback, clearFeedback, showFeedback, run };
}
