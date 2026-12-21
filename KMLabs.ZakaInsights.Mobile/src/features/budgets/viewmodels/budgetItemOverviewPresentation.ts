import type { BudgetDailySpendPoint } from '../models/BudgetDailySpendPoint';

export function itemBudgetStatus(spentAmount: number, limit: number, minimum: boolean) {
  const spent = Math.round(spentAmount * 100);
  const budget = Math.round(limit * 100);
  const net = spent - budget;
  const percent = budget > 0 ? spent / budget * 100 : undefined;
  return {
    percent,
    difference: Math.abs(net) / 100,
    state: net === 0 ? 'at' : minimum ? net < 0 ? 'short' : 'met' : net > 0 ? 'over' : 'left',
    stop: spent > budget && spent > 0 ? Math.max(0, budget / spent * 100) : 100,
  } as const;
}

const oneDay = 86_400_000;
const dayPosition = (value: string) => Date.parse(value.slice(0, 10) + 'T00:00:00Z') / oneDay;

export function budgetDailyTimeline(points: BudgetDailySpendPoint[], from?: string, to?: string) {
  const days = points.map((point) => ({ ...point, position: dayPosition(point.date) })).filter(({ position }) => Number.isFinite(position));
  if (!days.length) return undefined;
  const first = from ? dayPosition(from) : NaN;
  const last = to ? dayPosition(to) : NaN;
  const start = Math.min(Number.isFinite(first) ? first : Infinity, ...days.map(({ position }) => position));
  const end = Math.max(Number.isFinite(last) ? last : -Infinity, ...days.map(({ position }) => position));
  const slots = end - start + 1;
  const dateAt = (position: number) => new Date(position * oneDay).toISOString().slice(0, 10);
  const byDate = new Map(days.map(({ position, amount }) => [position, amount]));
  // Zero is valid for an observed budget period with no matching transaction on that day.
  // On unusually long ranges, only materialise the zeros adjacent to observed days.
  const positions = slots <= 366 ? Array.from({ length: slots }, (_, index) => start + index)
    : [...new Set([start, end, ...days.flatMap(({ position }) => [Math.max(start, position - 1), position, Math.min(end, position + 1)])])].sort((a, b) => a - b);
  return { start, slots, days, dateAt, line: positions.map((position) => ({ position, amount: byDate.get(position) ?? 0 })) };
}
