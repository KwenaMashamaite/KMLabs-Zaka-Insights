import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import * as DocumentPicker from 'expo-document-picker';
import { useCallback, useMemo, useRef, useState } from 'react';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import type { LoadSnapshot } from '../../../shared/feedback/LoadController';
import { DocumentPasswordStatus, UploadFile, UploadMode } from '../models/UploadApiTypes';
import { defaultProviderId, supportsUploadProvider, uploadProviders, uploadTypeDetails } from '../models/uploadOptions';
import { UploadOutcome } from '../models/UploadOutcome';
import { mergeUploadOutcomes, queueAfterUpload, retryableUploadFiles, runUploadBatch } from '../services/uploadBatch';
import { documentPasswordGate } from './documentPasswordRules';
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
  fileResults: UploadOutcome[];
  progress: UploadOutcome[];
  passwordGate: ReturnType<typeof documentPasswordGate>;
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
  retryFile: (key: string) => Promise<boolean>;
  retryableFileKeys: string[];
  markPasswordConfigured: () => void;
}

export function useUploadsViewModel(client: IUploadsApiClient, initialMode: UploadMode = 'statements'): UploadsViewModel {
  const [mode, setModeState] = useWorkspacePosition<UploadMode>('uploadPanel', initialMode);
  const [providerId, setProviderId] = useWorkspacePosition('uploadProvider', defaultProviderId(initialMode));
  const [files, setFiles] = useState<UploadFile[]>([]);
  const [fileResults, setFileResults] = useState<UploadOutcome[]>([]);
  const [progress, setProgress] = useState<UploadOutcome[]>([]);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [selectionError, setSelectionError] = useState<string | null>(null);
  const request = useUploadRequestState();
  const pickerOpen = useRef(false);
  const uploadInFlight = useRef(false);
  const [isPicking, setPicking] = useState(false);

  const loadPasswordStatus = useCallback((signal: AbortSignal) => client.getDocumentPasswordStatus(signal), [client]);
  const passwordStatus = useLoadBoundary('uploads-password-status', loadPasswordStatus);
  const passwordGate = documentPasswordGate(passwordStatus);
  const canUpload = passwordGate === 'ready' &&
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

  const upload = useCallback(async (retryKey?: string) => {
    if (!canUpload || pickerOpen.current || uploadInFlight.current) return false;
    const selectedFiles = retryKey === undefined ? [...files] : retryableUploadFiles(files, fileResults).filter(({ uri }) => uri === retryKey);
    if (!selectedFiles.length) return false;
    uploadInFlight.current = true;

    setStatusMessage(null);
    setSelectionError(null);
    setProgress(selectedFiles.map((file) => ({ key: file.uri, fileName: file.name, state: 'queued', message: 'Waiting to import' })));
    const result = await request.run(async (signal) => {
      const results = await runUploadBatch(selectedFiles, signal, (file, requestSignal) => client.uploadFile(mode, providerId, file, requestSignal),
        (rows) => { if (!signal.aborted) setProgress(rows); });

      if (!signal.aborted) {
        setFileResults((previous) => mergeUploadOutcomes(previous, results));
        setFiles((current) => queueAfterUpload(current, results));
      }
      return !signal.aborted && results.length > 0;
    }).finally(() => {
      uploadInFlight.current = false;
    });

    if (result) void passwordStatus.refresh();
    return result === true;
  }, [canUpload, client, files, fileResults, mode, providerId, request.run, passwordStatus.refresh]);

  const retryableFileKeys = useMemo(() => canUpload ? retryableUploadFiles(files, fileResults).map(({ uri }) => uri) : [], [canUpload, files, fileResults]);
  const retryFile = useCallback((key: string) => upload(key), [upload]);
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
    progress,
    passwordGate,
    isUploading: request.isLoading,
    isPicking,
    error: selectionError ?? (request.error ? 'Couldn’t confirm the import. Check your records before trying again.' : null),
    statusMessage,
    setMode,
    setProvider,
    pickFiles,
    removeFile,
    clearFiles,
    upload,
    retryFile,
    retryableFileKeys,
    markPasswordConfigured: () => { void passwordStatus.refresh(); },
  }), [canUpload, passwordStatus, fileResults, progress, files, passwordGate, isPicking, mode, pickFiles, providerId, providers, removeFile, request.error, request.isLoading, selectionError, setMode, setProvider, statusMessage, upload, retryFile, retryableFileKeys, clearFiles]);
}
