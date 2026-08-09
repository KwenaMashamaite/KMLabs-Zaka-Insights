import { useCallback, useEffect, useRef, useState } from 'react';
import { AuthApiError } from '../services/AuthApiClient';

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

  const showError = useCallback((error: unknown) => {
    if (error instanceof Error && error.name === 'AbortError') {
      return;
    }

    if (error instanceof AuthApiError) {
      setErrorMessage(error.message);
      return;
    }

    setErrorMessage('Something went wrong. Please try again.');
  }, []);

  const runRequest = useCallback(
    async (request: (signal: AbortSignal) => Promise<void>): Promise<void> => {
      activeRequest.current?.abort();
      const controller = new AbortController();
      activeRequest.current = controller;
      setIsBusy(true);
      clearMessages();

      try {
        await request(controller.signal);
      } catch (error) {
        showError(error);
      } finally {
        if (activeRequest.current === controller) {
          activeRequest.current = null;
          setIsBusy(false);
        }
      }
    },
    [clearMessages, showError],
  );

  useEffect(() => () => activeRequest.current?.abort(), []);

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
