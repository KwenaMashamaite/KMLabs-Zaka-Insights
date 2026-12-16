const tickNumber = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 3 });

/** Scale ticks can abbreviate large values; detail labels use the original formatter. */
export function formatChartTick(value: number, format: (value: number) => string) {
  const magnitude = Math.abs(value);
  if (magnitude < 10_000) return format(value);
  const unit = magnitude >= 1e9 ? ['bn', 1e9] as const : magnitude >= 1e6 ? ['m', 1e6] as const : ['k', 1e3] as const;
  return tickNumber.format(value / unit[1]) + unit[0];
}
