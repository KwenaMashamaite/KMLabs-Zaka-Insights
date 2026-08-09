export interface UpdateDocumentPasswordRequest {
  currentPasswordOrOtp: string | null;
  password: string;
  confirmPassword: string;
  reprotectExistingDocuments: boolean;
}
