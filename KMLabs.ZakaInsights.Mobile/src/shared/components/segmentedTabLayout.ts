/**
 * Switch to full-width rows when the control is narrow or system text is large.
 * In a row, each tab still keeps its intrinsic width and wraps as a whole item.
 */
export function shouldStackSegmentedTabs(
  availableWidth: number, fontScale: number, optionCount: number, compact: boolean,
): boolean {
  return fontScale >= 1.4 || availableWidth / fontScale < optionCount * (compact ? 82 : 100);
}
