import type { PetrolCardStatement } from './PetrolCardStatement';

export interface PetrolCardBenefit {
  id: number;
  provider: string;
  companyLimit: number;
  statements: PetrolCardStatement[];
}
