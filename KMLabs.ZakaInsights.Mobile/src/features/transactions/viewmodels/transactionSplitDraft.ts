import type { SaveSplitChildRequest, SaveSplitRequest, SplitChildInput } from '../models/TransactionApiTypes';

export interface SplitDraftLine extends SplitChildInput {
  key: string;
  transactionId?: number;
}

export function splitAmountCents(value: string): number | null {
  const normalized = value.trim().replace(',', '.');
  if (!/^(?:[0-9]+(?:\.[0-9]{0,2})?|\.[0-9]{1,2})$/.test(normalized)) {
    return null;
  }
  const [whole, fraction = ''] = normalized.split('.');
  const cents = Number(whole || '0') * 100 + Number(fraction.padEnd(2, '0'));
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

export function newSplitLine(key: string): SplitDraftLine {
  return { key, description: '', category: '', amount: '' };
}

export function replaceSplitLine(lines: readonly SplitDraftLine[], updated: SplitDraftLine, parentAmount: number): SplitDraftLine[] {
  const prior = lines.find((line) => line.key === updated.key);
  if (!prior) {
    return [...lines];
  }

  const next = lines.map((line) => line.key === updated.key ? updated : line);
  const entered = splitAmountCents(updated.amount);
  const parentCents = Math.round(parentAmount * 100);
  // Keep the existing two-line remainder rule, but apply it when leaving the line editor.
  if (lines.length === 2 && prior.amount !== updated.amount && entered !== null && entered >= 1 && entered < parentCents) {
    return next.map((line) => ({
      ...line, amount: ((line.key === updated.key ? entered : parentCents - entered) / 100).toFixed(2),
    }));
  }
  return next;
}

export function removeSplitLine(lines: readonly SplitDraftLine[], key: string): SplitDraftLine[] {
  return lines.length > 2 ? lines.filter((line) => line.key !== key) : [...lines];
}
