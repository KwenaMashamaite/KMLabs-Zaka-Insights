import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolCardTransaction } from '../models/PetrolCardTransaction';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';

export type PetrolSort = 'recent' | 'oldest' | 'odometer' | 'litres' | 'highest' | 'lowest';

export function exactPetrolStatement(cards: PetrolCardBenefit[], identity: PetrolStatementIdentity) {
  const card = cards.find((item) => item.id === identity.cardId && item.provider.toLowerCase() === identity.provider.toLowerCase());
  const statement = card?.statements.find(({ id }) => id === identity.statementId);
  return card && statement ? { card, statement } : null;
}

export function sortedPetrolTransactions(transactions: PetrolCardTransaction[], sort: PetrolSort): PetrolCardTransaction[] {
  const date = (row: PetrolCardTransaction) => row.transactionDate.slice(0, 10) + 'T' + (row.transactionTime ?? '');
  const pick = (row: PetrolCardTransaction) => sort === 'odometer' ? row.odometer : sort === 'litres' ? row.litres : row.totalAmount;
  return [...transactions].sort((a, b) => {
    const chronological = date(b).localeCompare(date(a)) || b.id - a.id;
    if (sort === 'recent' || sort === 'oldest') return sort === 'recent' ? chronological : -chronological;
    const left = pick(a), right = pick(b);
    if (left == null && right == null) return chronological;
    if (left == null) return 1;
    if (right == null) return -1;
    return (sort === 'lowest' ? left - right : right - left) || chronological;
  });
}
