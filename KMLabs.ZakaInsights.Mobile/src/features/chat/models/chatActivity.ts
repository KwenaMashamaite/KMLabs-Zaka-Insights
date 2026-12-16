const labels: Readonly<Record<string, string>> = {
  working: 'Reading your question…',
  checkingBudgets: 'Checking budget data…',
  checkingSavings: 'Checking savings data…',
  checkingTransactions: 'Checking transactions…',
  checkingFinancialData: 'Checking financial records…',
  preparingReply: 'Preparing your answer…',
};

export function financialChatActivityLabel(stage: unknown): string | undefined {
  return typeof stage === 'string' && Object.hasOwn(labels, stage) ? labels[stage] : undefined;
}
