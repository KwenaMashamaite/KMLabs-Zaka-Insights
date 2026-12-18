import type { LoadSnapshot } from '../../../shared/feedback/LoadController';
import type { DocumentPasswordStatus } from '../models/DocumentPasswordStatus';
import type { UpdateDocumentPasswordRequest } from '../models/UpdateDocumentPasswordRequest';

export function documentPasswordGate(state: LoadSnapshot<DocumentPasswordStatus>, retentionEnabled?: boolean) {
  if (retentionEnabled === false) return 'ready';
  if (state.activity !== 'idle') return 'checking';
  if (state.failure) return 'unavailable';
  if (state.data?.isSet === true) return 'ready';
  if (state.data?.isSet === false) return 'required';
  return state.data === undefined ? 'checking' : 'unavailable';
}

export function validateDocumentPassword(password: string, confirmation: string, required: boolean, current: string) {
  return {
    password: password.length < 8 ? 'Use at least 8 characters.' : undefined,
    confirmation: password !== confirmation ? 'Passwords don’t match.' : undefined,
    current: !required && !current.trim() ? 'Enter your current password or one-time code.' : undefined,
  };
}

export function documentPasswordPayload(password: string, confirmation: string, required: boolean, current: string,
  reprotect: boolean): UpdateDocumentPasswordRequest | null {
  if (Object.values(validateDocumentPassword(password, confirmation, required, current)).some(Boolean)) return null;
  return {
    currentPasswordOrOtp: required ? null : current.trim(),
    password,
    confirmPassword: confirmation,
    reprotectExistingDocuments: required || reprotect,
  };
}
