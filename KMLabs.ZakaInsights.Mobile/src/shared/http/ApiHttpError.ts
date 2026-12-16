import { errorFromHttpStatus } from '../errors/errors.ts';

export class ApiHttpError extends Error {
  public readonly statusCode: number;

  public readonly traceReference?: string;

  public constructor(message: string, statusCode: number, traceReference?: string | null) {
    super(errorFromHttpStatus(statusCode, message).message);
    this.name = 'ApiHttpError';
    this.statusCode = statusCode;
    this.traceReference = validChatTraceReference(traceReference);
  }
}

export function validChatTraceReference(value: unknown): string | undefined {
  return typeof value === 'string' && /^[a-f0-9]{32}$/.test(value) && /[1-9a-f]/.test(value) ? value : undefined;
}

export { AppError } from '../errors/AppError.ts';
export { errorFromHttpStatus, safeServerMessage, toAppError } from '../errors/errors.ts';
