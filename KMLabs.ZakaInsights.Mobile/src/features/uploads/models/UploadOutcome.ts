export type UploadOutcomeState = 'queued' | 'working' | 'imported' | 'failed' | 'uncertain' | 'not-started';

export interface UploadOutcome {
  key: string;
  fileName: string;
  state: UploadOutcomeState;
  message: string;
}
