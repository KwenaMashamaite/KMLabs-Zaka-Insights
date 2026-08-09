import { useCallback, useEffect, useState } from 'react';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { PaySlip } from '../models/SalaryApiTypes';

export interface SalaryDocumentViewModel {
  error: string | null;
  isLoading: boolean;
  isDownloading: boolean;
  document: ArrayBuffer | null;
  download: () => Promise<string | null>;
}

export function useSalaryDocumentViewModel(client: ISalaryApiClient, paySlip: PaySlip): SalaryDocumentViewModel {
  const [document, setDocument] = useState<ArrayBuffer | null>(null);
  const [isLoading, setLoading] = useState(paySlip.documentId != null);
  const [isDownloading, setDownloading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (paySlip.documentId == null) {
      setLoading(false);
      return;
    }

    const controller = new AbortController();
    setLoading(true);
    setError(null);

    void client.getPaySlipDocument(paySlip.documentId, controller.signal)
      .then(setDocument)
      .catch((requestError: unknown) => {
        if (requestError instanceof Error && requestError.name === 'AbortError') {
          return;
        }

        setError(requestError instanceof Error ? requestError.message : 'The payslip document could not be loaded.');
      })
      .finally(() => setLoading(false));

    return () => controller.abort();
  }, [client, paySlip.documentId]);

  const download = useCallback(async () => {
    if (!document) {
      return null;
    }

    setDownloading(true);
    setError(null);

    try {
      return arrayBufferToBase64(document);
    } catch (downloadError) {
      setError(downloadError instanceof Error ? downloadError.message : 'The payslip could not be prepared for download.');
      return null;
    } finally {
      setDownloading(false);
    }
  }, [document]);

  return { document, download, error, isDownloading, isLoading };
}

function arrayBufferToBase64(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';
  let result = '';

  for (let index = 0; index < bytes.length; index += 3) {
    const first = bytes[index];
    const second = bytes[index + 1];
    const third = bytes[index + 2];
    const combined = (first << 16) | ((second ?? 0) << 8) | (third ?? 0);
    result += alphabet[(combined >> 18) & 63];
    result += alphabet[(combined >> 12) & 63];
    result += second === undefined ? '=' : alphabet[(combined >> 6) & 63];
    result += third === undefined ? '=' : alphabet[combined & 63];
  }

  return result;
}
