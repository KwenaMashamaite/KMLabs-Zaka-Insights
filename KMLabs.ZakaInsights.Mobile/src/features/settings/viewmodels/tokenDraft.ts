export const tokenScopes = [
  { key: 'canReadBudgets', label: 'Read budget periods' },
  { key: 'canWriteBudgets', label: 'Create, edit or finalise budget periods' },
  { key: 'canReadBudgetProposal', label: 'Read budget proposals' },
  { key: 'canReadBudgetItems', label: 'Read budget items and rule options' },
  { key: 'canWriteBudgetItems', label: 'Create, edit or delete budget items' },
  { key: 'canReadBudgetItemTransactions', label: 'Read transactions matched to budget items' },
] as const;

export type AccessTokenScope = (typeof tokenScopes)[number]['key'];
export type TokenLifetime = 30 | 90 | 365 | null;

export function buildTokenRequest(name: string, selected: ReadonlySet<AccessTokenScope>, lifetime: TokenLifetime, now = Date.now()) {
  const trimmed = name.trim();
  if (trimmed.length < 2 || trimmed.length > 100 || !tokenScopes.some(({ key }) => selected.has(key))) return null;
  return { name: trimmed, ...Object.fromEntries(tokenScopes.map(({ key }) => [key, selected.has(key)])),
    expiresAt: lifetime === null ? null : new Date(now + lifetime * 86400000).toISOString() };
}

export type CreateTokenRequest = NonNullable<ReturnType<typeof buildTokenRequest>>;
