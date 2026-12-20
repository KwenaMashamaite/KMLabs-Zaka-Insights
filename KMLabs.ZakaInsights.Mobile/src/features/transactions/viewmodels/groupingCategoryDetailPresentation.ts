import type { GroupingCategoryRule } from '../models/GroupingCategoryRule';
import type { TransactionCategory } from '../models/TransactionCategory';
import type { TransactionRecord } from '../models/TransactionRecord';
import type { CategorySpendingItem } from './derivedCategoryData';

/** Join authoritative effective rules to their saved owner, not to rule names or matching conditions. */
export function groupingRuleSources(group: TransactionCategory, groups: readonly TransactionCategory[], effective: readonly GroupingCategoryRule[]) {
  const owners = new Map<number, TransactionCategory>();
  const groupOrder = new Map((group.components ?? []).map(({ categoryId }, index) => [categoryId, index + 1]));
  for (const category of [...groups, group]) {
    for (const rule of category.rules ?? []) owners.set(rule.id, category);
  }
  const directOrder = new Map((group.rules ?? []).map(({ id }, index) => [id, index]));
  const position = (owner?: TransactionCategory) => owner?.id === group.id ? 0 : groupOrder.get(owner?.id ?? -1) ?? Number.MAX_SAFE_INTEGER;
  return effective.map((rule) => {
    const owner = owners.get(rule.id);
    const direct = owner?.id === group.id;
    const isDirectExclusion = !!owner && !!group.components?.some((item) => item.categoryId === owner.id && item.isExcluded);
    const origin = rule.isExcluded
      ? isDirectExclusion ? 'Excluded by ' + owner?.name : owner && !direct ? 'Excluded · From ' + owner.name : 'Excluded'
      : owner && !direct ? 'From ' + owner.name : undefined;
    return { rule, owner, origin };
  }).sort((left, right) => Number(!!left.rule.isExcluded) - Number(!!right.rule.isExcluded)
    || position(left.owner) - position(right.owner)
    || (left.owner?.id === group.id && right.owner?.id === group.id
      ? (directOrder.get(left.rule.id) ?? 0) - (directOrder.get(right.rule.id) ?? 0) : 0));
}

/** The grouped-category chart shows distinct outgoing transactions; the bank-category chart keeps its existing aggregation. */
export function groupedCategorySpending(transactions: readonly TransactionRecord[]) {
  const rows: Omit<CategorySpendingItem, 'percentage'>[] = [];
  let total = 0;
  for (const row of transactions) {
    const amount = Math.abs(row.moneyOut ?? 0);
    if (!Number.isFinite(amount) || amount <= 0) continue;
    const customName = row.nameOverride?.trim();
    const description = row.descriptionOverride?.trim() || row.description?.trim() || 'Unnamed transaction';
    // Display a separable bank reference on a second line, without changing or exposing another description for renamed transactions.
    const prefixAndReference = !customName ? /^(.+?)[\s·]+(\d{6,}(?:[\s·:_-]+\d[\d_:-]*)*)$/u.exec(description) : null;
    const category = (row.categoryOverride || row.category)?.trim();
    const title = customName || (prefixAndReference ? [prefixAndReference[1], category].filter(Boolean).join(' · ') : description);
    const card = row.cardReference?.replace(/[^0-9]/g, '').slice(-4);
    const suffix = card?.length === 4 ? card : row.accountNumber?.trim().slice(-4);
    rows.push({
      key: JSON.stringify([row.provider, row.id]), name: title, detail: prefixAndReference?.[2],
      provider: row.provider, cardLabel: suffix?.length === 4 ? 'Card ' + suffix : undefined, amount,
    });
    total += amount;
  }
  return {
    total,
    items: rows.sort((a, b) => b.amount - a.amount)
      .map((row) => ({ ...row, percentage: row.amount / total })),
  };
}
