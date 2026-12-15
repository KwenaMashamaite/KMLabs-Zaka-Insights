import * as DocumentPicker from 'expo-document-picker';
import { useCallback, useMemo, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { DocumentPasswordStatus, UploadFile, UploadFileResult, UploadMode } from '../models/UploadApiTypes';
import { defaultProviderId, supportsUploadProvider, uploadProviders, uploadTypeDetails } from '../models/uploadOptions';
import { addPickedUploadFiles, maxUploadFiles, queueFileType } from '../models/uploadQueue';
import { IUploadsApiClient } from '../services/IUploadsApiClient';
import { useUploadRequestState } from './useUploadRequestState';

export interface UploadsViewModel {
  mode: UploadMode;
  providerId: string;
  passwordStatus: LoadSnapshot<DocumentPasswordStatus>;
  refreshPasswordStatus: () => Promise<void>;
  providers: typeof uploadProviders[UploadMode];
  files: UploadFile[];
  fileResults: UploadFileResult[];
  isLoadingPasswordStatus: boolean;
  isPasswordRequired: boolean;
  canUpload: boolean;
  isUploading: boolean;
  isPicking: boolean;
  error: string | null;
  statusMessage: string | null;
  setMode: (mode: UploadMode) => void;
  setProvider: (providerId: string) => void;
  pickFiles: () => Promise<void>;
  removeFile: (uri: string) => void;
  clearFiles: () => void;
  upload: () => Promise<boolean>;
  markPasswordConfigured: () => void;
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
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [selectionError, setSelectionError] = useState<string | null>(null);
  const request = useUploadRequestState();
  const pickerOpen = useRef(false);
  const uploadInFlight = useRef(false);
  const [isPicking, setPicking] = useState(false);

  const loadPasswordStatus = useCallback((signal: AbortSignal) => client.getDocumentPasswordStatus(signal), [client]);
  const passwordStatus = useLoadBoundary('uploads-password-status', loadPasswordStatus);
  const isLoadingPasswordStatus = passwordStatus.activity !== 'idle';
  const isPasswordRequired = passwordStatus.data?.isSet === false && passwordStatus.failure === null;
  const canUpload = passwordStatus.data?.isSet === true && !isLoadingPasswordStatus && !passwordStatus.failure &&
    !request.isLoading && !isPicking && files.length > 0 && files.length <= maxUploadFiles &&
    files.every((file) => queueFileType(mode, file) !== null) && supportsUploadProvider(mode, providerId);

  const setMode = useCallback((nextMode: UploadMode) => {
    if (nextMode === mode || uploadInFlight.current || pickerOpen.current) {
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
    if (nextProviderId === providerId || uploadInFlight.current || pickerOpen.current || !supportsUploadProvider(mode, nextProviderId)) {
      return;
    }

    setProviderId(nextProviderId);
    setFiles([]);
    setFileResults([]);
    setStatusMessage(null);
    setSelectionError(null);
  }, [mode, providerId]);

  const pickFiles = useCallback(async () => {
    if (pickerOpen.current || uploadInFlight.current || files.length >= maxUploadFiles) return;
    pickerOpen.current = true;
    setPicking(true);

    try {
      const result = await DocumentPicker.getDocumentAsync({
        copyToCacheDirectory: true,
        multiple: true,
        type: uploadTypeDetails[mode].mimeTypes,
      });
      if (result.canceled) return;

      const picked = addPickedUploadFiles(files, result.assets, mode);
      setFiles(picked.queue);
      const format = mode === 'transactions' ? 'CSV exports' : 'PDFs';
      setSelectionError(picked.rejected ? `${picked.rejected} unsupported or empty ${picked.rejected === 1 ? 'file was' : 'files were'} skipped. Choose ${format} for this upload type.` : null);
      setStatusMessage(picked.excess ? `Only the first ${maxUploadFiles} selected files were kept.`
        : picked.duplicates ? 'Already selected files were not added again.' : null);
    } catch {
      setSelectionError('Couldn’t open the file picker. Try browsing again.');
    } finally {
      pickerOpen.current = false;
      setPicking(false);
    }
  }, [files, mode]);

  const removeFile = useCallback((uri: string) => {
    if (pickerOpen.current || uploadInFlight.current) return;
    setFiles((current) => current.filter((file) => file.uri !== uri));
    setStatusMessage(null);
  }, []);

  const clearFiles = useCallback(() => {
    if (pickerOpen.current || uploadInFlight.current) return;
    setFiles([]);
    setStatusMessage(null);
    setSelectionError(null);
  }, []);

  const upload = useCallback(async () => {
    if (!canUpload || pickerOpen.current || uploadInFlight.current) return false;
    uploadInFlight.current = true;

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
    }).finally(() => { uploadInFlight.current = false; });

    return Boolean(result?.some((item) => item.success));
  }, [canUpload, client, files, mode, providerId, request.run]);

  const providers = uploadProviders[mode];
  return useMemo(() => ({
    mode,
    providerId,
    passwordStatus,
    refreshPasswordStatus: passwordStatus.refresh,
    canUpload,
    providers,
    files,
    fileResults,
    isLoadingPasswordStatus,
    isPasswordRequired,
    isUploading: request.isLoading,
    isPicking,
    error: selectionError ?? request.error,
    statusMessage,
    setMode,
    setProvider,
    pickFiles,
    removeFile,
    clearFiles,
    upload,
    markPasswordConfigured: () => { void passwordStatus.refresh(); },
  }), [canUpload, passwordStatus, fileResults, files, isLoadingPasswordStatus, isPasswordRequired, isPicking, mode, pickFiles, providerId, providers, removeFile, request.error, request.isLoading, selectionError, setMode, setProvider, statusMessage, upload, clearFiles]);
}
