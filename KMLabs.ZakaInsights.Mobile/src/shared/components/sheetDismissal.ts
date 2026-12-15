export const sheetMotion = {
  dismissDistance: 110,
  dismissVelocity: 0.9,
  exitDuration: 160,
} as const;

export interface SheetDrag {
  dx: number;
  dy: number;
  vy: number;
}

export type SheetDismissalSource = 'close' | 'back' | 'backdrop' | 'drag';
export type SheetDismissalResult = 'none' | 'hide-keyboard' | 'close';

export function shouldStartSheetDrag(dx: number, dy: number, dismissible: boolean): boolean {
  return dismissible && dy > 8 && dy > Math.abs(dx);
}

export function shouldDismissSheetDrag(drag: SheetDrag): boolean {
  return drag.dy > Math.abs(drag.dx) && (drag.dy > sheetMotion.dismissDistance || drag.vy > sheetMotion.dismissVelocity);
}

export function getSheetDismissal(
  source: SheetDismissalSource,
  dismissible: boolean,
  keyboardVisible: boolean,
  drag?: SheetDrag,
): SheetDismissalResult {
  if (!dismissible) {
    return 'none';
  }

  if (source === 'back' && keyboardVisible) {
    return 'hide-keyboard';
  }

  if (source === 'drag' && (!drag || !shouldDismissSheetDrag(drag))) {
    return 'none';
  }

  return 'close';
}