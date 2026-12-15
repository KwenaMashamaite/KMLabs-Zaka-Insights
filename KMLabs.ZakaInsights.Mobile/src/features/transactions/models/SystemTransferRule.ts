export interface SystemTransferRule {
  key: string;
  name: string;
  provider: string;
  type: number | string;
  sourcePattern: string;
  destinationPattern: string;
  matchRequirements: string;
  isEnabled: boolean;
}
