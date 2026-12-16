import { AppError } from '../../../shared/errors/AppError';

export const SECURE_OPERATION_TIMEOUT_MS = 5_000;
export const BIOMETRIC_OPERATION_TIMEOUT_MS = 30_000;
export const SESSION_VALIDATION_TIMEOUT_MS = 10_000;
export const RESUME_REVALIDATION_INTERVAL_MS = 30_000;

export async function withAuthDeadline<T>(operation: Promise<T>, timeoutMs: number): Promise<T> {
  let timer: ReturnType<typeof setTimeout> | undefined;
  try {
    return await Promise.race([operation, new Promise<never>((_, reject) => {
      timer = setTimeout(() => reject(new AppError('timeout')), timeoutMs);
    })]);
  } finally {
    clearTimeout(timer);
  }
}

export function hasSessionExpired(expiresAt: string, now: number): boolean {
  const expiry = Date.parse(expiresAt);
  return !Number.isFinite(expiry) || expiry <= now;
}

export class LatestAuthOperation {
  private controller?: AbortController;

  public begin() {
    this.cancel();
    const controller = new AbortController();
    this.controller = controller;
    return { signal: controller.signal, isCurrent: () => this.controller === controller && !controller.signal.aborted };
  }

  public cancel() {
    this.controller?.abort();
    this.controller = undefined;
  }
}

/** Gives both cancellation and a hard deadline to network work before changing auth state. */
export async function withAuthNetworkDeadline<T>(
  operation: (signal: AbortSignal) => Promise<T>,
  timeoutMs: number,
  external?: AbortSignal,
): Promise<T> {
  const controller = new AbortController();
  const abort = () => controller.abort();
  if (external?.aborted) throw new AppError('cancelled');
  external?.addEventListener('abort', abort, { once: true });
  let timer: ReturnType<typeof setTimeout> | undefined;
  let onAbort: (() => void) | undefined;
  try {
    const deadline = new Promise<never>((_, reject) => {
      timer = setTimeout(() => {
        reject(new AppError('timeout'));
        abort();
      }, timeoutMs);
      onAbort = () => reject(new AppError('cancelled'));
      external?.addEventListener('abort', onAbort, { once: true });
    });
    return await Promise.race([operation(controller.signal), deadline]);
  } finally {
    clearTimeout(timer);
    external?.removeEventListener('abort', abort);
    if (onAbort) external?.removeEventListener('abort', onAbort);
  }
}
