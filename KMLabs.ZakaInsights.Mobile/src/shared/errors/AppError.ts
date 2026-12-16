export type ErrorKind =
  | 'offline' | 'network' | 'timeout' | 'sessionExpired' | 'sessionRecoveredRetry'
  | 'forbidden' | 'validation' | 'notFound' | 'conflict' | 'rateLimited' | 'server'
  | 'unavailable' | 'unexpected' | 'cancelled';

const wording: Record<ErrorKind, readonly [title: string, message: string]> = {
  offline: ['You’re offline', 'Reconnect to the internet and try again.'],
  network: ['Can’t reach ZakaInsights', 'The device is connected, but ZakaInsights couldn’t be reached. Try again shortly.'],
  timeout: ['That took too long', 'The request timed out. Try again shortly.'],
  sessionExpired: ['Your session ended', 'Sign in again to continue.'],
  sessionRecoveredRetry: ['Your session was refreshed', 'Check whether your change went through before trying again.'],
  forbidden: ['You don’t have access', 'This action isn’t available for your account.'],
  validation: ['Check the details', 'Check the details and try again.'],
  notFound: ['Not found', 'This item may have moved or been removed.'],
  conflict: ['The information changed', 'Check the latest details and try again.'],
  rateLimited: ['Too many requests', 'Wait a moment, then try again.'],
  server: ['ZakaInsights couldn’t complete that', 'Something went wrong on our side. Try again shortly.'],
  unavailable: ['Temporarily unavailable', 'ZakaInsights is temporarily unavailable. Try again shortly.'],
  unexpected: ['Something went wrong', 'Try again.'],
  cancelled: ['', ''],
};

export interface AppErrorOptions {
  /** HTTP status, if a response was received. */
  status?: number;
  /** An already sanitised, actionable business-rule message. */
  safeMessage?: string;
  /** Non-sensitive support reference. */
  referenceId?: string;
}

export class AppError extends Error {
  public readonly kind: ErrorKind;
  private readonly options: AppErrorOptions;

  constructor(kind: ErrorKind, options: AppErrorOptions = {}) {
    super(options.safeMessage || wording[kind][1]);
    this.name = 'AppError';
    this.kind = kind;
    this.options = options;
  }

  get title() { return wording[this.kind][0]; }
  get status() { return this.options.status; }
  get statusCode() { return this.options.status; }
  get referenceId() { return this.options.referenceId; }

  get isConnectivity() {
    return this.kind === 'offline' || this.kind === 'network' || this.kind === 'timeout';
  }

  get isRetryable() {
    return this.isConnectivity || this.kind === 'rateLimited' || this.kind === 'server' ||
      this.kind === 'unavailable' || this.kind === 'unexpected';
  }
}
