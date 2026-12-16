export interface PetrolCardTransaction {
  id: number;
  transactionDate: string;
  transactionTime?: string | null;
  description: string;
  merchant?: string | null;
  town?: string | null;
  oilCompany?: string | null;
  odometer?: number | null;
  distanceKilometres?: number | null;
  litres?: number | null;
  totalAmount: number;
  vatInclusiveAmount?: number | null;
  interestAmount?: number | null;
  costPerLitre?: number | null;
  litresPer100Kilometres?: number | null;
  kilometresPerLitre?: number | null;
}
