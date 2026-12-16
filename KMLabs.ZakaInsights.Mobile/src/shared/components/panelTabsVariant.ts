export function panelTabsVariant(
  level: 'primary' | 'nested',
  width: number,
  fontScale: number,
  options: readonly { label: string }[],
): 'fixed' | 'scrollable' | 'compact' {
  if (level === 'nested') return 'compact';
  // The fixed control gives each label the same width. Measure the container and reserve
  // enough space for the longest label at the current font scale before choosing it.
  const widestLabel = Math.max(0, ...options.map(({ label }) => Array.from(label).length));
  const slotWidth = Math.max(72, widestLabel * 12 * fontScale + 16);
  return width >= slotWidth * options.length ? 'fixed' : 'scrollable';
}
