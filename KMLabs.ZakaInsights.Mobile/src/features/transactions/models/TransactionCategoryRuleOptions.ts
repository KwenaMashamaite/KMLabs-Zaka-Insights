export interface TransactionCategoryRuleOptions {
  provider: string;
  transactionTypes: string[];
  descriptions?: string[];
  descriptionsByTransactionType?: Array<{ category: string; descriptions: string[] }>;
}
