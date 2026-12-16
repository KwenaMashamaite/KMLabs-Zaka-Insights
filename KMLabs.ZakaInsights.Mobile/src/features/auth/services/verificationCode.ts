import type { AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';

export interface SignInVerificationChallenge {
  otpChallengeId: string;
  otpCodeLength: number;
  otpExpiresAt: string | null;
  maskedEmail: string;
}

/** Applies a successful resend while retaining challenge details omitted by the server. */
export function updateSignInVerificationChallenge(
  current: SignInVerificationChallenge,
  response: AuthSignInResponse,
): SignInVerificationChallenge {
  return {
    otpChallengeId: response.otpChallengeId ?? current.otpChallengeId,
    otpCodeLength: response.otpCodeLength || current.otpCodeLength,
    otpExpiresAt: response.otpExpiresAt ?? null,
    maskedEmail: response.maskedEmail || current.maskedEmail,
  };
}
export type VerificationOperation = 'verify-email' | 'verify-sign-in' | 'resend-sign-in';

export interface VerificationFeedback {
  title: string;
  message: string;
  restartRequired?: boolean;
  codeInvalid?: boolean;
}

export class VerificationSessionError extends Error {
  public constructor() {
    super('The verified session could not be saved.');
    this.name = 'VerificationSessionError';
  }
}

/** Accepts pasted or autofilled codes while keeping only the required digits. */
export function normalizeVerificationCode(value: string, length: number): string {
  return value.replace(/\D/g, '').slice(0, length);
}

/** Returns the server-provided expiry when it is a valid timestamp. */
export function verificationExpiryTime(expiresAt: string | null): number | null {
  if (!expiresAt) {
    return null;
  }

  const timestamp = Date.parse(expiresAt);
  return Number.isFinite(timestamp) ? timestamp : null;
}

/** Checks the expiry boundary using the current device time. */
export function verificationHasExpired(expiry: number | null, now: number): boolean {
  return expiry !== null && now >= expiry;
}

/** Prevents verification and resend requests from overlapping. */
export class VerificationRequestGate {
  private active = false;

  public async run(action: () => Promise<void>): Promise<void> {
    if (this.active) {
      return;
    }

    this.active = true;
    try {
      await action();
    } finally {
      this.active = false;
    }
  }
}

/** Keeps an accepted code in memory if establishing the local session needs a retry. */
export class VerificationSession {
  private token: AuthTokenResponse | null = null;

  public async complete(
    verify: () => Promise<AuthTokenResponse>,
    onVerified: () => void,
    authenticate: (token: AuthTokenResponse) => Promise<void>,
    signal?: AbortSignal,
  ): Promise<void> {
    if (signal?.aborted) return;
    if (!this.token) {
      const verified = await verify();
      if (signal?.aborted) return;
      this.token = verified;
      onVerified();
    }

    if (signal?.aborted) return;
    try {
      await authenticate(this.token);
    } catch {
      throw new VerificationSessionError();
    }
  }
}

/** Maps API status to customer guidance without exposing server messages. */
export function verificationFailure(
  operation: VerificationOperation,
  status: number | undefined,
  sessionFailed = false,
): VerificationFeedback {
  if (sessionFailed) {
    return { title: 'Couldn’t finish signing in', message: 'Your code was accepted. Try again to finish signing in.' };
  }

  if (status === 0) {
    return { title: 'Connection unavailable', message: 'Check your connection and try again.' };
  }

  if (status === 429) {
    return { title: 'Too many attempts', message: 'Wait a moment before trying again.' };
  }

  if (status === 400 && operation === 'resend-sign-in') {
    return {
      title: 'Sign-in challenge unavailable',
      message: 'Sign in again to request a new code.',
      restartRequired: true,
    };
  }

  if (status === 400) {
    return {
      title: 'Code invalid or expired',
      codeInvalid: true,
      message: operation === 'verify-email'
        ? 'Check the latest code or check your email address.'
        : 'Check the latest code or request a new one.',
    };
  }

  return { title: 'Couldn’t complete verification', message: 'Please try again.' };
}
