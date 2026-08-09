export interface UploadFile {
  uri: string;
  name: string;
  size?: number | null;
  mimeType?: string | null;
}
