export type PasswordRecoveryOperation = 'request-code' | 'reset-password' | 'open-email';

export interface PasswordRecoveryFeedback {
  title: string;
  message: string;
  codeInvalid?: boolean;
}

/** Serializes recovery requests so a second tap cannot cancel or duplicate a submission. */
export class PasswordRecoveryRequestGate {
  private active = false;

  public async run(request: () => Promise<void>): Promise<void> {
    if (this.active) {
      return;
    }

    this.active = true;
    try {
      await request();
    } finally {
      this.active = false;
    }
  }
}

/** Provides recovery guidance without displaying server messages or account details. */
export function passwordRecoveryFailure(
  operation: PasswordRecoveryOperation,
  status?: number,
): PasswordRecoveryFeedback {
  if (operation === 'open-email') {
    return { title: 'Couldn’t open email', message: 'Open your email app and look for the reset code.' };
  }

  if (status === 0) {
    return { title: 'Connection unavailable', message: 'Check your connection and try again.' };
  }

  if (status === 429) {
    return { title: 'Too many attempts', message: 'Wait a moment before trying again.' };
  }

  if (status === 400 && operation === 'reset-password') {
    return {
      title: 'Code invalid or expired',
      message: 'Check the latest code or request a new one.',
      codeInvalid: true,
    };
  }

  if (status === 400 && operation === 'request-code') {
    return {
      title: 'Couldn’t request a code',
      message: 'Check your email address and try again. If you use Google, sign in with Google.',
    };
  }

  return operation === 'reset-password'
    ? { title: 'Couldn’t update password', message: 'Please try again. Your entries have been kept.' }
    : { title: 'Couldn’t request a code', message: 'Please try again.' };
}

/** Continues to code entry only after the reset-code request succeeds. */
export async function requestPasswordResetCode(
  email: string,
  signal: AbortSignal,
  request: (body: { email: string }, signal: AbortSignal) => Promise<string>,
  onSent: (params: { email: string }) => void,
): Promise<void> {
  await request({ email }, signal);
  if (!signal.aborted) onSent({ email });
}

/** Clears the form only after the server confirms the password reset. */
export async function resetPasswordAccount(
  body: { email: string; code: string; password: string },
  signal: AbortSignal,
  reset: (body: { email: string; code: string; password: string }, signal: AbortSignal) => Promise<string>,
  onSuccess: () => void,
): Promise<void> {
  await reset(body, signal);
  if (!signal.aborted) onSuccess();
}
