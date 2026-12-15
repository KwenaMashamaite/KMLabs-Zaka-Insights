export interface PersonalTransferRule {
  id: number;
  name: string;
  type: number | string;
  sourceProvider: string;
  sourceAccountNumber: string;
  sourceDescription: string;
  sourceCategory: string;
  destinationProvider: string;
  destinationAccountNumber: string;
  destinationDescription: string;
  destinationCategory: string;
  applyToExistingTransactions: boolean;
  applyToFutureTransactions: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}
