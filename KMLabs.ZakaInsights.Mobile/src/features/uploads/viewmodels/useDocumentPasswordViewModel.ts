import { useCallback, useMemo, useState } from 'react';
import { UpdateDocumentPasswordRequest } from '../models/UploadApiTypes';
import { IUploadsApiClient } from '../services/IUploadsApiClient';
import { useUploadRequestState } from './useUploadRequestState';

export interface DocumentPasswordViewModel {
  currentPasswordOrOtp: string;
  password: string;
  confirmPassword: string;
  reprotectExistingDocuments: boolean;
  otpMessage: string | null;
  isSaving: boolean;
  isRequestingOtp: boolean;
  error: string | null;
  canSave: boolean;
  setCurrentPasswordOrOtp: (value: string) => void;
  setPassword: (value: string) => void;
  setConfirmPassword: (value: string) => void;
  setReprotectExistingDocuments: (value: boolean) => void;
  requestOtp: () => Promise<boolean>;
  save: () => Promise<boolean>;
}

export function useDocumentPasswordViewModel(client: IUploadsApiClient, required: boolean): DocumentPasswordViewModel {
  const [currentPasswordOrOtp, setCurrentPasswordOrOtp] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [reprotectExistingDocuments, setReprotectExistingDocuments] = useState(true);
  const [otpMessage, setOtpMessage] = useState<string | null>(null);
  const [validationError, setValidationError] = useState<string | null>(null);
  const [isRequestingOtp, setIsRequestingOtp] = useState(false);
  const request = useUploadRequestState();

  const canSave = password.length >= 8 && password === confirmPassword && (required || Boolean(currentPasswordOrOtp.trim())) && !request.isLoading && !isRequestingOtp;

  const requestOtp = useCallback(async () => {
    setIsRequestingOtp(true);
    setValidationError(null);
    setOtpMessage(null);
    const result = await request.run((signal) => client.requestDocumentPasswordResetCode(signal));
    setIsRequestingOtp(false);
    if (result) {
      setOtpMessage(result);
      return true;
    }

    return false;
  }, [client, request.run]);

  const save = useCallback(async () => {
    if (password.length < 8) {
      setValidationError('Use at least 8 characters.');
      return false;
    }

    if (password !== confirmPassword) {
      setValidationError('Passwords do not match.');
      return false;
    }

    if (!required && !currentPasswordOrOtp.trim()) {
      setValidationError('Enter your current password or one-time code.');
      return false;
    }

    setValidationError(null);
    const payload: UpdateDocumentPasswordRequest = {
      currentPasswordOrOtp: required ? null : currentPasswordOrOtp.trim(),
      password,
      confirmPassword,
      reprotectExistingDocuments: required || reprotectExistingDocuments,
    };
    const result = await request.run(async (signal) => {
      await client.updateDocumentPassword(payload, signal);
      return true;
    });
    return result === true;
  }, [client, confirmPassword, currentPasswordOrOtp, password, reprotectExistingDocuments, request.run, required]);

  return useMemo(() => ({
    currentPasswordOrOtp,
    password,
    confirmPassword,
    reprotectExistingDocuments,
    otpMessage,
    isSaving: request.isLoading && !isRequestingOtp,
    isRequestingOtp,
    error: validationError ?? request.error,
    canSave,
    setCurrentPasswordOrOtp: (value: string) => { setValidationError(null); setCurrentPasswordOrOtp(value); },
    setPassword: (value: string) => { setValidationError(null); setPassword(value); },
    setConfirmPassword: (value: string) => { setValidationError(null); setConfirmPassword(value); },
    setReprotectExistingDocuments,
    requestOtp,
    save,
  }), [canSave, confirmPassword, currentPasswordOrOtp, isRequestingOtp, otpMessage, password, request.error, request.isLoading, requestOtp, reprotectExistingDocuments, save, validationError]);
}
