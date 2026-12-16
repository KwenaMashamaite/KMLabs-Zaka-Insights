import { useCallback, useEffect, useRef, useState } from 'react';
import { authRequestFailure } from '../services/authRequestFailure';

export interface AuthRequestState {
  isBusy: boolean;
  errorMessage?: string;
  noticeMessage?: string;
  clearMessages: () => void;
  showErrorMessage: (message: string) => void;
  showNotice: (message: string) => void;
  runRequest: (request: (signal: AbortSignal) => Promise<void>) => Promise<void>;
}

export function useAuthRequestState(): AuthRequestState {
  const [isBusy, setIsBusy] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string>();
  const [noticeMessage, setNoticeMessage] = useState<string>();
  const activeRequest = useRef<AbortController | null>(null);

  const clearMessages = useCallback(() => {
    setErrorMessage(undefined);
    setNoticeMessage(undefined);
  }, []);

  const showNotice = useCallback((message: string) => {
    setErrorMessage(undefined);
    setNoticeMessage(message);
  }, []);

  const showErrorMessage = useCallback((message: string) => {
    setErrorMessage(message);
    setNoticeMessage(undefined);
  }, []);

  const runRequest = useCallback(
    async (request: (signal: AbortSignal) => Promise<void>): Promise<void> => {
      if (activeRequest.current) return;
      const controller = new AbortController();
      activeRequest.current = controller;
      setIsBusy(true);
      clearMessages();

      try {
        await request(controller.signal);
      } catch (error) {
        if (activeRequest.current === controller && !controller.signal.aborted) {
          const failure = authRequestFailure(error);
          if (failure.kind !== 'cancelled') setErrorMessage(failure.message);
        }
      } finally {
        if (activeRequest.current === controller) {
          activeRequest.current = null;
          setIsBusy(false);
        }
      }
    },
    [clearMessages],
  );

  useEffect(() => () => {
    const controller = activeRequest.current;
    activeRequest.current = null;
    controller?.abort();
  }, []);

  return {
    isBusy,
    errorMessage,
    noticeMessage,
    clearMessages,
    showErrorMessage,
    showNotice,
    runRequest,
  };
}
