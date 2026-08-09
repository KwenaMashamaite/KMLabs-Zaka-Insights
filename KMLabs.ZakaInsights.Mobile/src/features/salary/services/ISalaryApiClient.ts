import { PaySlip } from '../models/SalaryApiTypes';

export interface ISalaryApiClient {
  deletePaySlip(id: number, signal: AbortSignal): Promise<string>;
  getPaySlipDocument(documentId: number, signal: AbortSignal): Promise<ArrayBuffer>;
  getPaySlips(signal: AbortSignal): Promise<PaySlip[]>;
}
