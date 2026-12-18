import type { UploadFeatureState } from '../models/uploadRetention';
import { DocumentPasswordStatus, UpdateDocumentPasswordRequest, UploadFile, UploadFileResult, UploadMode } from '../models/UploadApiTypes';

export interface IUploadsApiClient {
  getUploadFeatureStates(signal: AbortSignal): Promise<UploadFeatureState[]>;
  getDocumentPasswordStatus(signal: AbortSignal): Promise<DocumentPasswordStatus>;
  updateDocumentPassword(request: UpdateDocumentPasswordRequest, signal: AbortSignal): Promise<DocumentPasswordStatus>;
  requestDocumentPasswordResetCode(signal: AbortSignal): Promise<string>;
  uploadFile(mode: UploadMode, providerId: string, file: UploadFile, signal: AbortSignal): Promise<UploadFileResult>;
}
