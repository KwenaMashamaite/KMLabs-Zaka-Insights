import { PaySlipItem } from './PaySlipItem';

export interface PaySlip {
  costToCompany: number;
  costToCompanyItems: PaySlipItem[];
  deductions: PaySlipItem[];
  documentId: number | null;
  earnings: PaySlipItem[];
  grossPay: number;
  id: number;
  nettPay: number;
  provider: string;
  salaryMonth: string;
  totalDeductions: number;
  uploadedAtUtc: string;
}
