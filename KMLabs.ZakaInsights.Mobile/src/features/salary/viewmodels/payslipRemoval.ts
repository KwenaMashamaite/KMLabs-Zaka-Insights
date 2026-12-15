import type { PayslipIdentity } from '../models/PayslipIdentity';

export function payslipRemovalKey({ id, provider, salaryMonth }: PayslipIdentity): string {
  return JSON.stringify([id, provider, salaryMonth.slice(0, 7)]);
}

/** Allow only one confirmed delete in flight, and none after the server acknowledges it. */
export function createPayslipRemoval() {
  let inFlight = false;
  let done = false;
  return async (selected: PayslipIdentity, loaded: PayslipIdentity | null | undefined,
    remove: (id: number, signal: AbortSignal) => Promise<unknown>): Promise<boolean> => {
    if (inFlight || done || !loaded || !Number.isSafeInteger(selected.id) || selected.id <= 0
      || payslipRemovalKey(selected) !== payslipRemovalKey(loaded)) return false;
    inFlight = true;
    try {
      await remove(selected.id, new AbortController().signal);
      done = true;
      return true;
    } finally {
      inFlight = false;
    }
  };
}
