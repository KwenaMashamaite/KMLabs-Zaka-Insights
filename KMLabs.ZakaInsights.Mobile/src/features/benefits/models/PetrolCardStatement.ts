import type { PetrolCardVehicle } from './PetrolCardVehicle';
import type { PetrolCardTransaction } from './PetrolCardTransaction';

/** Statement fields used by the petrol-card list. */
export interface PetrolCardStatement {
  id: number;
  statementMonth: string;
  companyName: string;
  totalAmount: number;
  uploadedAtUtc: string;
  documentId?: number | null;
  vehicle?: PetrolCardVehicle | null;
  usage?: { litresFuelled: number; kilometresCovered: number } | null;
  transactions?: PetrolCardTransaction[];
}
