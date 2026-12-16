/** A chart presentation scale only; leave source values, including missing values, intact. */
export function chartScale(values: readonly (number | undefined | null)[], options: {
  minimum?: number;
  maximum?: number;
  integer?: boolean;
} = {}) {
  const finite = values.filter((value): value is number => typeof value === 'number' && Number.isFinite(value));
  const min = Math.min(0, options.minimum ?? 0, ...finite);
  const max = Math.max(options.maximum ?? 0, ...finite);
  const rough = ((max - min) || 1) / 4;
  const magnitude = 10 ** Math.floor(Math.log10(rough));
  const step = Math.max(options.integer ? 1 : 0, ([1, 2, 2.5, 5, 10].find((factor) => factor >= rough / magnitude) ?? 10) * magnitude);
  const low = Math.floor(min / step) * step;
  const high = Math.ceil(max / step) * step || (low === 0 ? step : 0);
  const ticks = Array.from({ length: Math.round((high - low) / step) + 1 }, (_, i) =>
    Number((high - i * step).toPrecision(12)));
  return { low, high, ticks, fraction: (value: number) => (high - value) / (high - low) };
}

export function datePosition(date: string, interval: 'day' | 'month' | 'year'): number | undefined {
  const match = /^(\d{4})(?:-(\d{2})(?:-(\d{2}))?)?/.exec(date);
  if (!match) return undefined;
  const [, year, month, day] = match;
  if (interval === 'year') return Number(year);
  if (!month || Number(month) < 1 || Number(month) > 12) return undefined;
  if (interval === 'month') return Number(year) * 12 + Number(month) - 1;
  if (!day) return undefined;
  const time = Date.parse(`${year}-${month}-${day}T00:00:00Z`);
  if (!Number.isFinite(time) || new Date(time).toISOString().slice(0, 10) !== `${year}-${month}-${day}`) return undefined;
  return time / 86_400_000;
}

export function chartSlots(positions: readonly (number | undefined)[]) {
  const uniform = positions.length === 0 || positions.some((position, index) =>
    position === undefined || (index > 0 && position <= (positions[index - 1] ?? position)));
  if (uniform) return positions.map((_, index) => ({ index, connect: index > 0 }));
  return positions.map((value, index) => ({
    index: value! - positions[0]!,
    connect: index > 0 && value! - positions[index - 1]! === 1,
  }));
}

export function chartLabelIndices(count: number, maxLabels: number) {
  if (count < 1) return [];
  if (count === 1) return [0];
  const labels = Math.max(2, Math.min(count, maxLabels));
  return Array.from({ length: labels }, (_, index) => Math.round(index * (count - 1) / (labels - 1)));
}

export function safePercent(value: number) {
  return Number.isFinite(value) ? Math.max(0, Math.min(100, value)) : 0;
}
