import type { SaveSplitChildRequest, SaveSplitRequest, SplitChildInput } from '../models/TransactionApiTypes';

export interface SplitDraftLine extends SplitChildInput {
  key: string;
  transactionId?: number;
}

export function splitAmountCents(value: string): number | null {
  const normalized = value.trim().replace(',', '.');
  if (!/^(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)$/.test(normalized)) {
    return null;
  }
  const [whole, fraction = ''] = normalized.split('.');
  const base = Number(whole || '0') * 100 + Number(fraction.slice(0, 2).padEnd(2, '0'));
  // Match Web's decimal.Round(value, 2): exact decimal midpoint rounds to even.
  const third = Number(fraction[2] || '0');
  const roundUp = third > 5 || (third === 5 && (/[1-9]/.test(fraction.slice(3)) || base % 2 === 1));
  const cents = base + Number(roundUp);
  return Number.isSafeInteger(cents) ? cents : null;
}

export function splitBalance(lines: readonly SplitChildInput[], parentAmount: number) {
  const parentCents = Math.round(parentAmount * 100);
  const allocatedCents = lines.reduce((sum, line) => sum + (splitAmountCents(line.amount) ?? 0), 0);
  return { parentCents, allocatedCents, remainingCents: parentCents - allocatedCents };
}

export function splitLineRequest(line: SplitChildInput): SaveSplitChildRequest | null {
  const description = line.description.trim();
  const category = line.category.trim();
  const cents = splitAmountCents(line.amount);
  if (!description || description.length > 500 || !category || category.length > 200 || cents === null || cents <= 0) {
    return null;
  }
  return { description, category, amount: cents / 100 };
}

export function splitDraftRequest(lines: readonly SplitChildInput[], parentAmount: number): SaveSplitRequest | null {
  const children = lines.map(splitLineRequest);
  if (children.length < 2 || children.some((line) => line === null) || splitBalance(lines, parentAmount).remainingCents !== 0) {
    return null;
  }
  return { children: children.filter((line) => line !== null) };
}

type SplitLineDefaults = Pick<SplitChildInput, 'description' | 'category'>;

function formatSplitCents(cents: number): string {
  return `${Math.floor(cents / 100)}.${String(cents % 100).padStart(2, '0')}`;
}

export function newSplitLine(key: string, defaults?: SplitLineDefaults, cents = 0): SplitDraftLine {
  return { key, description: defaults?.description ?? '', category: defaults?.category ?? '', amount: formatSplitCents(cents) };
}

export function initialSplitLines(defaults: SplitLineDefaults, parentAmount: number): SplitDraftLine[] {
  const cents = Math.round(parentAmount * 100);
  if (!Number.isSafeInteger(cents) || cents < 2) {
    return [];
  }
  const first = Math.floor(cents / 2);
  return [newSplitLine('draft-1', defaults, first), newSplitLine('draft-2', defaults, cents - first)];
}

export function splitDraftChanged(lines: readonly SplitDraftLine[], baseline: readonly SplitDraftLine[]): boolean {
  return lines.length !== baseline.length || lines.some((line, index) => {
    const before = baseline[index];
    return !before || line.key !== before.key || line.description.trim() !== before.description.trim()
      || splitAmountCents(line.amount) !== splitAmountCents(before.amount) || line.category.trim() !== before.category.trim();
  });
}

export function appendSplitLine(lines: readonly SplitDraftLine[], key: string, draft: SplitChildInput): SplitDraftLine[] {
  const valid = splitLineRequest(draft);
  if (!valid || lines.some((line) => line.key === key)) {
    return [...lines];
  }
  return [...lines, newSplitLine(key, valid, Math.round(valid.amount * 100))];
}

export function replaceSplitLine(lines: readonly SplitDraftLine[], updated: SplitDraftLine, parentAmount: number): SplitDraftLine[] {
  const prior = lines.find((line) => line.key === updated.key);
  if (!prior) {
    return [...lines];
  }

  const entered = splitAmountCents(updated.amount);
  const parentCents = Math.round(parentAmount * 100);
  const amountChanged = splitAmountCents(prior.amount) !== entered;
  const balanceSibling = lines.length === 2 && amountChanged && entered !== null && entered >= 1 && entered < parentCents;
  return lines.map((line) => {
    if (line.key === updated.key) {
      return entered !== null && prior.amount !== updated.amount ? { ...updated, amount: formatSplitCents(entered) } : updated;
    }
    return balanceSibling && entered !== null ? { ...line, amount: formatSplitCents(parentCents - entered) } : line;
  });
}

export function removeSplitLine(lines: readonly SplitDraftLine[], key: string): SplitDraftLine[] {
  return lines.length > 2 ? lines.filter((line) => line.key !== key) : [...lines];
}
