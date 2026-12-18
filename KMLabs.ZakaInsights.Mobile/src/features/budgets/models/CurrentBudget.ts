import type { Budget } from './Budget';

export interface CurrentBudget {
  budget: Budget | null;
  offTrack: boolean;
}
