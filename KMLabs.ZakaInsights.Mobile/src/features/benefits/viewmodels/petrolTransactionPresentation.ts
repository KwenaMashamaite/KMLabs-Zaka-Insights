import type { PetrolCardTransaction } from '../models/PetrolCardTransaction';
import type { PetrolSort } from './petrolStatementDetail';

export const petrolSortFields = [
  { field: 'date', label: 'Date', icon: 'calendar', descending: 'recent', ascending: 'oldest' },
  { field: 'odometer', label: 'Odometer', icon: 'vehicle', descending: 'odometer', ascending: 'odometerLowest' },
  { field: 'litres', label: 'Litres', icon: 'fuel', descending: 'litres', ascending: 'litresLowest' },
  { field: 'amount', label: 'Amount', icon: 'wallet', descending: 'highest', ascending: 'lowest' },
] as const satisfies readonly { field: string; label: string; icon: string; descending: PetrolSort; ascending: PetrolSort }[];

export type PetrolSortField = typeof petrolSortFields[number]['field'];
export type PetrolSortOrder = 'descending' | 'ascending';

export function petrolSortSelection(sort: PetrolSort) {
  const option = petrolSortFields.find(({ descending, ascending }) => sort === descending || sort === ascending) ?? petrolSortFields[0];
  const order: PetrolSortOrder = option.ascending === sort ? 'ascending' : 'descending';
  return { field: option.field, order };
}

export function petrolSortFor(field: PetrolSortField, order: PetrolSortOrder) {
  return (petrolSortFields.find((option) => option.field === field) ?? petrolSortFields[0])[order];
}

export function petrolSortOrderLabel(field: PetrolSortField, order: PetrolSortOrder) {
  if (field === 'date') return order === 'descending' ? 'Newest first' : 'Oldest first';
  return order === 'descending' ? 'Highest first' : 'Lowest first';
}

export function petrolSortLabel(sort: PetrolSort) {
  const { field, order } = petrolSortSelection(sort);
  const label = petrolSortFields.find((option) => option.field === field)?.label;
  return label + ' · ' + petrolSortOrderLabel(field, order).toLowerCase();
}

const number = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });

export function petrolUnit(value: number | null | undefined, suffix: string) {
  return typeof value === 'number' && Number.isFinite(value) ? number.format(value) + ' ' + suffix : undefined;
}

export function petrolTransactionLabel(item: PetrolCardTransaction) {
  return item.merchant?.trim() || item.description?.trim() || 'Statement transaction';
}

export function petrolTransactionDate(value: string) {
  const day = value.slice(0, 10);
  const parsed = new Date(day + 'T12:00:00Z');
  return Number.isFinite(parsed.getTime()) ? date.format(parsed) : day;
}

export function petrolTransactionArtwork(item: PetrolCardTransaction) {
  const description = item.description ?? '';
  if (item.litres != null && item.litres > 0) return 'fuel';
  if (/\binterest\b/i.test(description) || (item.interestAmount != null && item.interestAmount !== 0)) return 'chart';
  if (/\b(fees?|charges?)\b/i.test(description)) return 'bankFees';
  return 'transactions';
}
