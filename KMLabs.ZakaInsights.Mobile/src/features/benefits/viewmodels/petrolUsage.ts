import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { benefitProviderName, benefitStatementMonth } from './petrolCardStatements.ts';

export type PetrolUsageKind = 'fuel' | 'distance';

export type PetrolUsageView = PetrolUsageKind | 'history';

export interface PetrolUsageRow {
  key: string;
  month: string;
  cardLabel: string;
  fuel: number | undefined;
  distance: number | undefined;
}

const measured = (value: number | null | undefined) =>
  typeof value === 'number' && Number.isFinite(value) && value >= 0 ? value : undefined;

function statementUsage(card: PetrolCardBenefit, statement: PetrolCardStatement, cardNumber: number): PetrolUsageRow {
  return {
    key: JSON.stringify([card.provider, card.id, statement.id, statement.statementMonth]),
    month: statement.statementMonth,
    cardLabel: benefitProviderName(card.provider) + ' · Card ' + cardNumber,
    fuel: measured(statement.usage?.litresFuelled),
    distance: measured(statement.usage?.kilometresCovered),
  };
}

export function petrolUsageStatements(cards: readonly PetrolCardBenefit[]) {
  return cards.flatMap((card, index) => card.statements.map((statement) => statementUsage(card, statement, index + 1)))
    .sort((a, b) => a.month.localeCompare(b.month) || a.key.localeCompare(b.key));
}

export function petrolUsageComparison(card: PetrolCardBenefit, current: PetrolCardStatement) {
  const month = current.statementMonth.slice(0, 7);
  const previous = card.statements.filter((statement) => statement.statementMonth.slice(0, 7) < month)
    .sort((a, b) => b.statementMonth.localeCompare(a.statementMonth) || b.id - a.id)[0];
  return [...(previous ? [statementUsage(card, previous, 1)] : []), statementUsage(card, current, 1)];
}

const fullMonth = new Intl.DateTimeFormat('en-ZA', { month: 'long', timeZone: 'UTC' });
const shortMonth = new Intl.DateTimeFormat('en-ZA', { month: 'short', timeZone: 'UTC' });
const monthDate = (value: string) => new Date(value.slice(0, 7) + '-01T12:00:00Z');

export function petrolUsageAxisLabel(month: string, includeYear: boolean) {
  const parsed = monthDate(month);
  return Number.isFinite(parsed.getTime()) ? shortMonth.format(parsed) + (includeYear ? ' ' + parsed.getUTCFullYear() : '') : month;
}

export function petrolUsageRange(rows: readonly PetrolUsageRow[]) {
  const first = rows[0]?.month;
  const last = rows.at(-1)?.month;
  if (!first || !last) return 'All time';
  const start = benefitStatementMonth(first);
  const end = benefitStatementMonth(last);
  if (!start || !end) return 'All time';
  if (start === end) return end;
  return first.slice(0, 4) === last.slice(0, 4) ? fullMonth.format(monthDate(first)) + ' – ' + end : start + ' – ' + end;
}

export const petrolUsageNumber = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 });
export const petrolUsageUnits = { fuel: 'L', distance: 'km' } as const;
export function petrolUsageValue(kind: PetrolUsageKind, value: number | undefined) {
  return value === undefined ? 'Unavailable' : petrolUsageNumber.format(value) + ' ' + petrolUsageUnits[kind];
}

export function petrolUsageDifference(rows: readonly PetrolUsageRow[], kind: PetrolUsageKind) {
  const current = rows.at(-1);
  const previous = rows.length === 2 ? rows[0] : undefined;
  if (!current || !previous) return 'No earlier statement to compare.';
  if (current[kind] === undefined || previous[kind] === undefined) return 'Both statements need a reading to compare.';
  const delta = Math.round((current[kind] - previous[kind]) * 100) / 100;
  if (delta === 0) return 'No change from the previous statement.';
  const month = benefitStatementMonth(current.month);
  return petrolUsageValue(kind, Math.abs(delta)) + (delta > 0 ? ' more' : ' less') + (month ? ' in ' + month : '');
}
