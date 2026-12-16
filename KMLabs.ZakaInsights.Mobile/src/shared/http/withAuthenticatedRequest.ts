import { AppError } from '../errors/AppError';
import { sessionEvents } from './sessionEvents';

function abortError(): Error {
  const error = new Error('The request was cancelled.');
  error.name = 'AbortError';
  return error;
}

/** An individual caller can leave a shared renewal without cancelling it for other callers. */
export function waitForRequest<T>(operation: Promise<T>, signal: AbortSignal): Promise<T> {
  return new Promise<T>((resolve, reject) => {
    const abort = () => reject(abortError());
    if (signal.aborted) abort();
    else signal.addEventListener('abort', abort, { once: true });
    operation.then(resolve, reject).finally(() => signal.removeEventListener('abort', abort));
  });
}

/** Re-acquire after a 401, but automatically replay only a side-effect-free GET. */
export async function withAuthenticatedRequest<T extends { status: number }>(
  origin: string | undefined,
  signal: AbortSignal,
  replaySafe: boolean,
  send: (token?: string) => Promise<T>,
  discard?: (response: T) => void,
  resolveToken = sessionEvents.getAccessToken,
): Promise<T> {
  if (signal.aborted) throw abortError();
  if (!origin) return send();
  const token = await waitForRequest(resolveToken(origin), signal);
  if (signal.aborted) throw abortError();
  const response = await send(token);
  if (response.status !== 401) return response;
  discard?.(response);

  if (signal.aborted) throw abortError();
  const replacement = await waitForRequest(resolveToken(origin, token), signal);
  if (signal.aborted) throw abortError();
  if (!replaySafe) throw new AppError('sessionRecoveredRetry');
  const retry = await send(replacement);
  if (retry.status === 401) {
    discard?.(retry);
    // An endpoint refusing a freshly rotated bearer is not proof that the
    // separate refresh session has ended. Keep it and offer application retry.
    throw new AppError('unexpected', {
      status: 401,
      safeMessage: 'ZakaInsights couldn’t verify this request after refreshing your session. Try again.',
    });
  }
  return retry;
}
