// Offline/older-server fallback, using the product name until identity is available.
export const financialChatProductName = 'ZakaInsights';

export function readFinancialChatIdentity(value: unknown): string {
  const name = typeof value === 'object' && value !== null && 'displayName' in value
    ? value.displayName : null;
  return typeof name === 'string' && name.trim() && name.trim().length <= 80 && !/[\u0000-\u001f\u007f]/u.test(name)
    ? name.trim() : financialChatProductName;
}
