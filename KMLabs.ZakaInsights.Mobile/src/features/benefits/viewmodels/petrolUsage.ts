import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';

export type PetrolUsageKind = 'fuel' | 'distance';

export function petrolUsageHistory(statements: PetrolCardStatement[], kind: PetrolUsageKind) {
  return statements.flatMap((statement) => {
    const reading = kind === 'fuel' ? statement.usage?.litresFuelled : statement.usage?.kilometresCovered;
    return typeof reading === 'number' && Number.isFinite(reading) && reading >= 0
      ? [{ id: statement.id, month: statement.statementMonth, reading }] : [];
  }).sort((a, b) => a.month.localeCompare(b.month) || a.id - b.id);
}

export function petrolUsageAcrossCards(cards: PetrolCardBenefit[], kind: PetrolUsageKind) {
  return cards.flatMap((card, index) => petrolUsageHistory(card.statements, kind).map((point) => ({
    ...point,
    key: JSON.stringify([card.provider, card.id, point.id, point.month]),
    cardLabel: card.provider + ' · Card ' + (index + 1),
  }))).sort((a, b) => a.month.localeCompare(b.month) || a.key.localeCompare(b.key));
}
