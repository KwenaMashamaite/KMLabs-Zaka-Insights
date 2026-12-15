/** Statement fields used by the petrol-card list. */
export interface PetrolCardStatement {
  id: number;
  statementMonth: string;
  companyName: string;
  totalAmount: number;
  uploadedAtUtc: string;
  documentId?: number | null;
}
