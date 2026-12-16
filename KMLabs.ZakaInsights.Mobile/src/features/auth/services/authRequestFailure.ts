import { AppError } from '../../../shared/errors/AppError.ts';
import { errorFromHttpStatus, safeServerMessage, toAppError } from '../../../shared/errors/errors.ts';

/** A 401 from a public sign-in form is a rejected attempt, not an expired active session. */
export function authRequestFailure(reason: unknown): AppError {
  if (reason instanceof AppError) {
    return reason.kind === 'sessionExpired' && reason.status === 401
      ? errorFromHttpStatus(401, undefined, { authenticated: false }) : reason;
  }
  if (reason instanceof Error && reason.name === 'AuthApiError' &&
    'statusCode' in reason && typeof reason.statusCode === 'number') {
    const status = reason.statusCode;
    if (status < 400) {
      return new AppError('unexpected', { safeMessage: safeServerMessage(reason.message) });
    }
    return errorFromHttpStatus(status, reason.message, { authenticated: false });
  }
  return toAppError(reason);
}

/** Do not translate a normal cancellation into a failed form submission. */
export function authRequestWasCancelled(reason: unknown, signal: AbortSignal): boolean {
  return signal.aborted || authRequestFailure(reason).kind === 'cancelled';
}
