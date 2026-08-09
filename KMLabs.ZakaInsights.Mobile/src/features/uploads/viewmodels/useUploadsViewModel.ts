import * as DocumentPicker from 'expo-document-picker';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { UploadFile, UploadFileResult, UploadMode } from '../models/UploadApiTypes';
import { defaultProviderId, uploadProviders } from '../models/uploadOptions';
import { IUploadsApiClient } from '../services/IUploadsApiClient';
import { useUploadRequestState } from './useUploadRequestState';

export interface UploadsViewModel {
  mode: UploadMode;
  providerId: string;
  providerLabel: string;
  providers: typeof uploadProviders[UploadMode];
  files: UploadFile[];
  fileResults: UploadFileResult[];
  isLoadingPasswordStatus: boolean;
  isPasswordRequired: boolean;
  isUploading: boolean;
  error: string | null;
  statusMessage: string | null;
  setMode: (mode: UploadMode) => void;
  setProvider: (providerId: string) => void;
  pickFiles: () => Promise<void>;
  removeFile: (index: number) => void;
  clearFiles: () => void;
  upload: () => Promise<boolean>;
  markPasswordConfigured: () => void;
}

const MAX_FILE_COUNT = 20;

function acceptedTypes(mode: UploadMode): string[] {
  return mode === 'transactions' ? ['text/csv', 'text/comma-separated-values', 'application/vnd.ms-excel'] : ['application/pdf'];
}

function uploadFailureMessage(mode: UploadMode, importedCount: number, failedCount: number, totalCount: number): string {
  const singular = mode === 'statements' ? 'statement' : mode === 'transactions' ? 'transaction file' : 'payslip';
  const plural = mode === 'statements' ? 'statements' : mode === 'transactions' ? 'transaction files' : 'payslips';

  if (failedCount === 0) {
    return importedCount === 1 ? `${singular[0].toUpperCase()}${singular.slice(1)} imported successfully.` : `${importedCount} ${plural} imported successfully.`;
  }

  if (importedCount === 0) {
    return failedCount === 1 ? `The ${singular} could not be imported.` : `No ${plural} could be imported.`;
  }

  return `${importedCount} of ${totalCount} ${plural} imported. ${failedCount} failed.`;
}

export function useUploadsViewModel(client: IUploadsApiClient): UploadsViewModel {
  const [mode, setModeState] = useState<UploadMode>('statements');
  const [providerId, setProviderId] = useState(defaultProviderId('statements'));
  const [files, setFiles] = useState<UploadFile[]>([]);
  const [fileResults, setFileResults] = useState<UploadFileResult[]>([]);
  const [isLoadingPasswordStatus, setIsLoadingPasswordStatus] = useState(true);
  const [isPasswordRequired, setIsPasswordRequired] = useState(false);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [selectionError, setSelectionError] = useState<string | null>(null);
  const request = useUploadRequestState();

  useEffect(() => {
    setIsLoadingPasswordStatus(true);
    void request.run(async (signal) => {
      const status = await client.getDocumentPasswordStatus(signal);
      setIsPasswordRequired(!status.isSet);
      return status;
    }).finally(() => setIsLoadingPasswordStatus(false));
  }, [client, request.run]);

  const setMode = useCallback((nextMode: UploadMode) => {
    if (nextMode === mode) {
      return;
    }

    setModeState(nextMode);
    setProviderId(defaultProviderId(nextMode));
    setFiles([]);
    setFileResults([]);
    setStatusMessage(null);
    setSelectionError(null);
  }, [mode]);

  const setProvider = useCallback((nextProviderId: string) => {
    if (nextProviderId === providerId) {
      return;
    }

    setProviderId(nextProviderId);
    setFiles([]);
    setFileResults([]);
    setStatusMessage(null);
    setSelectionError(null);
  }, [providerId]);

  const pickFiles = useCallback(async () => {
    setSelectionError(null);

    try {
      const result = await DocumentPicker.getDocumentAsync({
        copyToCacheDirectory: true,
        multiple: true,
        type: acceptedTypes(mode),
      });

      if (result.canceled) {
        return;
      }

      const pickedFiles = result.assets.map((asset) => ({
        uri: asset.uri,
        name: asset.name,
        size: asset.size,
        mimeType: asset.mimeType,
      }));
      const combinedFiles = [...files, ...pickedFiles].slice(0, MAX_FILE_COUNT);
      setFiles(combinedFiles);
      setFileResults([]);
      setStatusMessage(combinedFiles.length < files.length + pickedFiles.length ? 'You can select up to 20 files.' : null);
    } catch (error) {
      setSelectionError(error instanceof Error ? error.message : 'The file picker could not be opened.');
    }
  }, [files, mode]);

  const removeFile = useCallback((index: number) => {
    setFiles((current) => current.filter((_, fileIndex) => fileIndex !== index));
    setFileResults([]);
    setStatusMessage(null);
  }, []);

  const clearFiles = useCallback(() => {
    setFiles([]);
    setFileResults([]);
    setStatusMessage(null);
    setSelectionError(null);
  }, []);

  const upload = useCallback(async () => {
    if (isPasswordRequired) {
      setStatusMessage('Set a document password before uploading documents.');
      return false;
    }

    if (files.length === 0) {
      setStatusMessage('Choose at least one document before uploading.');
      return false;
    }

    setStatusMessage(null);
    setSelectionError(null);
    const selectedFiles = [...files];
    const result = await request.run(async (signal) => {
      const results: UploadFileResult[] = [];
      for (const file of selectedFiles) {
        try {
          results.push(await client.uploadFile(mode, providerId, file, signal));
        } catch (error) {
          if (error instanceof Error && error.name === 'AbortError') {
            throw error;
          }

          results.push({
            fileName: file.name,
            success: false,
            message: error instanceof Error ? error.message : 'The file could not be imported.',
          });
        }
      }

      const importedCount = results.filter((item) => item.success).length;
      const failedCount = results.length - importedCount;
      setFileResults(results);
      setStatusMessage(failedCount > 0 && importedCount === 0 ? uploadFailureMessage(mode, importedCount, failedCount, results.length) : null);
      if (importedCount > 0) {
        setFiles([]);
      }

      return results;
    });

    return Boolean(result?.some((item) => item.success));
  }, [client, files, isPasswordRequired, mode, providerId, request.run]);

  const providers = uploadProviders[mode];
  return useMemo(() => ({
    mode,
    providerId,
    providerLabel: mode === 'payslips' ? 'Provider' : 'Bank',
    providers,
    files,
    fileResults,
    isLoadingPasswordStatus,
    isPasswordRequired,
    isUploading: request.isLoading && !isLoadingPasswordStatus,
    error: selectionError ?? request.error,
    statusMessage,
    setMode,
    setProvider,
    pickFiles,
    removeFile,
    clearFiles,
    upload,
    markPasswordConfigured: () => { setIsPasswordRequired(false); },
  }), [fileResults, files, isLoadingPasswordStatus, isPasswordRequired, mode, pickFiles, providerId, providers, removeFile, request.error, request.isLoading, selectionError, setMode, setProvider, statusMessage, upload, clearFiles]);
}
