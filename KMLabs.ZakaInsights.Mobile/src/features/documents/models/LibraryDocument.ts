export interface LibraryDocument {
  id: string;
  name: string;
  description: string;
  fileName: string;
  contentType: string;
  periodStart: string;
  periodEnd: string;
  kind: number | string;
  isStored: boolean;
  documentMonth?: string | null;
  provider?: string | null;
  accountType?: string | null;
  accountLastFour?: string | null;
}

export type LibraryDocumentGroup = 'budgets' | 'payslips' | 'statements' | 'carFinance';
