export function parseCompanyLimit(input: string): number | undefined {
  const text = input.trim().replace(',', '.');
  if (!/^\d+(?:\.\d{1,2})?$/.test(text)) return undefined;
  const value = Number(text);
  return Number.isSafeInteger(Math.round(value * 100)) ? value : undefined;
}

export function petrolEmployeeContribution(statementTotal: number, companyLimit: number): number {
  return Math.max(statementTotal - companyLimit, 0);
}
