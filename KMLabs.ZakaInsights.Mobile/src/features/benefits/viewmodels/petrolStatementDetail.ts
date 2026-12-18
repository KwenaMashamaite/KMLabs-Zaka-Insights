import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolCardTransaction } from '../models/PetrolCardTransaction';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';

export type PetrolSort = 'recent' | 'oldest' | 'odometer' | 'odometerLowest' | 'litres' | 'litresLowest' | 'highest' | 'lowest';

export function exactPetrolStatement(cards: PetrolCardBenefit[], identity: PetrolStatementIdentity) {
  const card = cards.find((item) => item.id === identity.cardId && item.provider.toLowerCase() === identity.provider.toLowerCase());
  const statement = card?.statements.find(({ id }) => id === identity.statementId);
  return card && statement ? { card, statement } : null;
}

export function sortedPetrolTransactions(transactions: PetrolCardTransaction[], sort: PetrolSort): PetrolCardTransaction[] {
  const date = (row: PetrolCardTransaction) => row.transactionDate.slice(0, 10) + 'T' + (row.transactionTime ?? '');
  const newAscending = sort === 'odometerLowest' || sort === 'litresLowest';
  const pick = (row: PetrolCardTransaction) => sort === 'odometer' || sort === 'odometerLowest' ? row.odometer
    : sort === 'litres' || sort === 'litresLowest' ? row.litres : row.totalAmount;
  return [...transactions].sort((a, b) => {
    const chronological = date(b).localeCompare(date(a)) || b.id - a.id;
    if (sort === 'recent' || sort === 'oldest') return sort === 'recent' ? chronological : -chronological;
    const left = pick(a), right = pick(b);
    if (left == null && right == null) return newAscending ? 0 : chronological;
    if (left == null) return 1;
    if (right == null) return -1;
    if (newAscending) return left - right;
    return (sort === 'lowest' ? left - right : right - left) || chronological;
  });
}

export function petrolStatementDocumentId(statement: PetrolCardStatement | undefined): number | undefined {
  const id = statement?.documentId;
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 && id <= 2147483647 ? id : undefined;
}
