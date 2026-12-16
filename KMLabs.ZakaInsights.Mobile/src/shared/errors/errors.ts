import { AppError, type ErrorKind } from './AppError.ts';

const developerText = [
  /https?:\/\/|\b(?:localhost|ngrok)\b|\b\d{1,3}(?:\.\d{1,3}){3}\b/i,
  /\braw (?:server|internal)|\b(?:exception|stack\s*trace|TypeError|SyntaxError|Npgsql|EntityFramework|SqlException|NullReference|failed to fetch|network request failed)\b/i,
  /\b(?:System|Microsoft)\.[A-Z]|\bat [\w.<>$]+ ?\(|[{}<>\r\n]/,
  /\bbearer\s+\S+|\b(?:password|secret|refresh.?token|access.?token)\s*[:=]|\beyJ[A-Za-z0-9_-]{10,}\./i,
  /(?:[A-Za-z]:\\|\/(?:app|home|tmp|usr)\/)|\b(?:econnrefused|enotfound|etimedout)\b|\b(?:HTTP|status code)\s+\d{3}\b/i,
];

export function safeServerMessage(value: unknown): string | undefined {
  if (typeof value !== 'string') return undefined;
  const message = value.trim();
  return message && message.length <= 240 && !developerText.some(pattern => pattern.test(message))
    ? message : undefined;
}

export function errorFromHttpStatus(status: number, businessMessage?: unknown, context: {
  authenticated?: boolean;
  referenceId?: unknown;
} = {}): AppError {
  const referenceId = typeof context.referenceId === 'string' && /^[a-f0-9]{32}$/.test(context.referenceId) &&
    /[1-9a-f]/.test(context.referenceId) ? context.referenceId : undefined;
  const clientError = (kind: ErrorKind, fallback?: string) =>
    new AppError(kind, { status, referenceId, safeMessage: safeServerMessage(businessMessage) ?? fallback });
  if (status === 0) return new AppError('network', { status });
  if (status === 401) return context.authenticated === false
    ? clientError('validation', 'Sign-in wasn’t accepted. Check your details and try again.')
    : new AppError('sessionExpired', { status, referenceId });
  if (status === 403) return clientError('forbidden');
  if (status === 404) return clientError('notFound');
  if (status === 409) return clientError('conflict');
  if (status === 400 || status === 422) return clientError('validation');
  if (status === 408) return new AppError('timeout', { status, referenceId });
  if (status === 429) return new AppError('rateLimited', { status, referenceId });
  if (status === 502 || status === 503 || status === 504) return new AppError('unavailable', { status, referenceId });
  if (status >= 500) return new AppError('server', { status, referenceId });
  return new AppError('unexpected', { status, referenceId });
}

const transportError = /network request failed|failed to fetch|fetch failed(?:[: ]|$)|network error|load failed|connection (?:was )?(?:lost|refused|reset)|\b(?:econnrefused|enotfound)\b/i;

export function requestFailureToAppError(reason: unknown, offline = false): AppError {
  return toAppError(reason, offline);
}

export function toAppError(reason: unknown, offline = false): AppError {
  if (reason instanceof AppError) return reason;
  if (typeof reason === 'object' && reason !== null) {
    if ('name' in reason && reason.name === 'AbortError') return new AppError('cancelled');
    if ('name' in reason && reason.name === 'TimeoutError') return new AppError('timeout');
    if ('statusCode' in reason && typeof reason.statusCode === 'number') {
      if (offline && reason.statusCode === 0) return new AppError('offline');
      return errorFromHttpStatus(reason.statusCode, 'message' in reason ? reason.message : undefined, {
        referenceId: 'traceReference' in reason ? reason.traceReference : undefined,
      });
    }
  }
  if (offline) return new AppError('offline');
  if (reason instanceof Error && transportError.test(reason.message)) return new AppError('network');
  return new AppError('unexpected');
}

/** Keep established operation wording for faults with no more useful detail. Never show exception text. */
export function errorMessageOf(reason: unknown, fallback?: string): string {
  const error = toAppError(reason);
  return error.kind === 'unexpected' && fallback ? fallback : error.message;
}
