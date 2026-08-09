export interface UploadApiResponse<T> {
  success: boolean;
  message: string;
  data?: T | null;
}
