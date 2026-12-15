import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';

export const allBenefitProviders = 'All';

export function benefitProviderName(provider: string) {
  return provider.toLowerCase() === 'standardbank' ? 'Standard Bank' : provider;
}

const month = new Intl.DateTimeFormat('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
export function benefitStatementMonth(value: string): string {
  const date = new Date(value.slice(0, 10) + 'T12:00:00Z');
  return Number.isFinite(date.getTime()) ? month.format(date) : '';
}

export function benefitProviders(cards: PetrolCardBenefit[]): string[] {
  const providers = new Map<string, string>();
  for (const { provider } of cards) if (provider && !providers.has(provider.toLowerCase())) providers.set(provider.toLowerCase(), provider);
  return [allBenefitProviders, ...[...providers.values()].sort((a, b) => benefitProviderName(a).localeCompare(benefitProviderName(b)))];
}

export function filterBenefitStatements(cards: PetrolCardBenefit[], provider: string, search: string) {
  const query = search.trim().toLowerCase();
  return cards.filter((card) => provider === allBenefitProviders || card.provider.toLowerCase() === provider.toLowerCase())
    .flatMap((card) => card.statements.map((statement) => ({ cardId: card.id, provider: card.provider, statement })))
    .filter(({ provider: source, statement }) => [source, benefitProviderName(source), statement.companyName,
      benefitStatementMonth(statement.statementMonth), statement.statementMonth.slice(0, 7)].some((value) => value.toLowerCase().includes(query)))
    .sort((left, right) => right.statement.statementMonth.localeCompare(left.statement.statementMonth)
      || left.provider.localeCompare(right.provider) || left.cardId - right.cardId || right.statement.id - left.statement.id);
}
