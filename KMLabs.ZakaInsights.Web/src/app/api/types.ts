export interface Budget {
  id: number;
  amount: number;
  payDay: number;
  month: string;
  periodStartDate: string;
  periodEndDate: string;
  allocatedAmount: number;
  availableAmount: number;
  budgetItemCount: number;
  isCommitted: boolean;
  isFinalized: boolean;
}
export interface BudgetItem {
  id: number;
  name: string;
  icon: string;
  amount: number;
  spentAmount: number;
  remainingAmount: number;
  transactionCount: number;
  isRecurring: boolean;
  isSystemGenerated: boolean;
  isMinimumAmount: boolean;
  isComponent: boolean;
  parentBudgetItemId: number | null;
  fromDate: string | null;
  toDate: string | null;
  transactionCategoryId: number | null;
  transactionCategoryName: string | null;
  rules: Array<{ id: number; provider: string; category: string | null; descriptionValue: string | null; descriptionMatchType: number | null; name: string | null }>;
  components: Array<{ budgetItemId: number; name: string; isExcluded: boolean }>;
}
export interface BudgetTransaction {
  provider: string;
  date: string;
  description: string;
  category: string;
  amount: number;
  accountNumber: string | null;
  isMoneyIn: boolean;
  name: string | null;
}
export interface Account {
  provider: string;
  accountNumber: string;
  accountType: string;
  kind: number;
  name: string;
  currentBalance: number | null;
  openingBalance: number | null;
  availableBalance: number | null;
  statementFromDate: string | null;
  statementToDate: string | null;
  creditLimit: number | null;
  minimumAmountDue: number | null;
  fullPaymentDue: number | null;
  paymentDate: string | null;
  noticePeriodDays: number | null;
  creditInterestRatePercent: number | null;
  statementMonths: string[];
  statementHistory: Array<{ month: string; uploadedAtUtc: string; documentId: number | null }>;
}
export interface SavingsGoal {
  id: number;
  accountNumber: string;
  accountName: string;
  name: string;
  status: string;
  targetAmount: number;
  savedAmount: number;
  openingBalance: number;
  closingBalance: number | null;
  allocationBudget: number;
  autoCommitAllocations: boolean;
  createdAtUtc: string;
  completedAtUtc: string | null;
  startDate: string;
  targetDate: string;
  targets: Array<{ id: number; name: string; targetAmount: number; savedAmount: number; targetDate: string }>;
}
export interface SavingsAccount {
  provider: string;
  accountNumber: string;
  accountType: string;
  accountName: string;
  displayName: string;
  currentBalance: number;
}
export interface SavingsContribution {
  accountNumber: string;
  accountName: string;
  date: string;
  amount: number;
}
export interface PaySlip {
  id: number;
  provider: string;
  salaryMonth: string;
  costToCompany: number;
  grossPay: number;
  totalDeductions: number;
  nettPay: number;
  uploadedAtUtc: string;
  documentId: number | null;
  costToCompanyItems: PaySlipItem[];
  earnings: PaySlipItem[];
  deductions: PaySlipItem[];
}
export interface PaySlipItem { id: number; name: string; description: string | null; amount: number }
export interface PetrolCardBenefit {
  id: number; provider: string; companyLimit: number; statements: PetrolCardStatement[];
}
export interface PetrolCardStatement {
  id: number; statementMonth: string; companyName: string; totalAmount: number; uploadedAtUtc: string; documentId: number | null;
  vehicle: { vehicleDescription: string; registrationNumber: string; openingOdometer: number; closingOdometer: number; distanceTravelledKilometres: number; tankCapacityLitres: number; fuelType: string };
  usage: { kilometresCovered: number; litresFuelled: number; averageLitresPer100Kilometres: number; averageKilometresPerLitre: number };
  transactions: Array<{ id: number; transactionDate: string; description: string; merchant: string | null; town: string | null; odometer: number | null; litres: number | null; totalAmount: number }>;
}
export interface LoanOverview {
  totalDebt: number;
  categories: Array<{
    name?: string;
    category?: string;
    totalDebt?: number;
    amount?: number;
    count?: number;
    displayName?: string;
    amountOwed?: number;
    percentage?: number;
  }>;
}
export interface CreditCardOverview {
  combinedCreditLimit: number;
  totalOwed: number;
  availableCredit: number;
  overallUtilizationPercent: number;
  creditCards: Array<{ provider: string; providerName: string; accountName: string; maskedAccountNumber: string; creditLimit: number; amountOwed: number; availableCredit: number; utilizationPercent: number; dataThrough: string }>;
}
export interface DocumentInfo {
  id: string;
  name: string;
  description: string;
  fileName: string;
  contentType: string;
  periodStart: string;
  periodEnd: string;
  kind: string;
  isStored: boolean;
}
export interface Transaction {
  provider: string;
  id: number;
  accountNumber: string;
  date: string;
  description: string;
  category: string;
  moneyIn: number | null;
  moneyOut: number | null;
  fee: number | null;
  balance: number | null;
  isMatchedInternalTransfer: boolean;
  isMatchedCrossBankTransfer: boolean;
  parentTransactionId: number | null;
  isSplitParent: boolean;
  originalDescription: string;
  descriptionOverride: string | null;
  originalCategory: string;
  categoryOverride: string | null;
  nameOverride: string | null;
  descriptionOverrideChangedAtUtc: string | null;
  categoryOverrideChangedAtUtc: string | null;
}
export interface TransactionQueryResult {
  transactions: Transaction[];
  summaries: TransactionSummary[];
}
export interface TransactionSummary {
  name: string;
  total: number;
  items: Array<{ name: string; amount: number }>;
}
export interface TransactionCategoryRule {
  id: number;
  provider: string;
  category: string | null;
  descriptionValue: string | null;
  descriptionMatchType: number | null;
  name: string | null;
  isExcluded: boolean;
}
export interface TransactionCategoryComponent {
  categoryId: number;
  name: string;
  isExcluded: boolean;
}
export interface TransactionCategory {
  id: number;
  name: string;
  icon: string;
  createdAtUtc: string;
  parentCategoryId: number | null;
  parentCategoryName: string | null;
  rules: TransactionCategoryRule[];
  components: TransactionCategoryComponent[];
  parents: TransactionCategoryComponent[];
  subcategories: TransactionCategoryComponent[];
}
export interface CustomTransactionCategory {
  id: number;
  name: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}
export interface TransactionOverrideRule {
  provider: string;
  id: number;
  description: string;
  category: string;
  overrideCategory: string;
  createdAtUtc: string;
}
export interface TransactionNameRule {
  provider: string;
  id: number;
  transactionId: number | null;
  name: string;
  description: string;
  applyToFutureTransactions: boolean;
  createdAtUtc: string;
}
export interface TransferRule {
  id: number;
  name: string;
  type: number;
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
export interface SystemTransferRule {
  key: string;
  name: string;
  provider: string;
  type: number;
  sourcePattern: string;
  destinationPattern: string;
  matchRequirements: string;
  isEnabled: boolean;
}
