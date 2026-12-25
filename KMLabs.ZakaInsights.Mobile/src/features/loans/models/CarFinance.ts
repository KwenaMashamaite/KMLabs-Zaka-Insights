/** The latest lender-reported finance position for an owned agreement. */
export interface CarFinanceAccount {
  id: number;
  provider: string;
  maskedAccountNumber: string;
  latestStatement: CarFinanceStatement;
}

/** One statement's agreement terms and reported capital movements. */
export interface CarFinanceStatement {
  id: number;
  accountId: number;
  documentId: number | null;
  vehicleDescription: string;
  registrationNumber: string | null;
  statementDate: string;
  periodStart: string;
  periodEnd: string;
  commencedOn: string;
  expiryDate: string;
  originalTermMonths: number;
  remainingInstalments: number;
  originalCapital: number;
  outstandingCapital: number;
  actualContractBalance: number;
  instalmentAmount: number;
  frequency: string;
  balloonResidual: number;
  advanceAmount: number;
  arrearAmount: number;
  instalmentDueDate: string;
  instalmentDueAmount: number;
  amountDue: number;
  paymentsReceived: number;
  interest: number;
  fees: number;
  openingBalance: number;
}

/** Provider-reported movement; credits reduce capital and debits increase it. */
export interface CarFinanceTransaction {
  id: number;
  sequence: number;
  date: string;
  description: string;
  amount: number;
  isCredit: boolean;
  balance: number;
}
