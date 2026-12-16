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
}

export type LibraryDocumentGroup = 'budgets' | 'payslips' | 'statements';
