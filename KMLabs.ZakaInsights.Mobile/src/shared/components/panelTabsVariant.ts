export function panelTabsVariant(
  level: 'primary' | 'nested',
  width: number,
  fontScale: number,
  options: readonly { label: string; icon?: string }[],
): 'fixed' | 'scrollable' | 'compact' {
  if (level === 'nested') return 'compact';
  // The fixed control gives each label the same width. Measure the container and reserve
  // enough space for the longest label at the current font scale before choosing it.
  const widestOption = Math.max(0, ...options.map(({ label, icon }) => Array.from(label).length * 12 * fontScale + (icon ? 28 : 0)));
  const slotWidth = Math.max(72, widestOption + 16);
  return width >= slotWidth * options.length ? 'fixed' : 'scrollable';
}
