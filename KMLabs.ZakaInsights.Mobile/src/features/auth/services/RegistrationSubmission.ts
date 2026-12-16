import type { RegistrationField, RegistrationFormValues } from '../models/RegistrationForm';

type RegistrationRequest = Omit<RegistrationFormValues, 'confirmPassword'>;

const registrationFields: readonly RegistrationField[] = [
  'name', 'surname', 'email', 'password', 'confirmPassword',
];

/** Returns the next field in the registration keyboard sequence. */
export function nextRegistrationField(field: RegistrationField): RegistrationField | null {
  return registrationFields[registrationFields.indexOf(field) + 1] ?? null;
}

/** Prevents overlapping account creation requests. */
export class RegistrationSubmission {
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

/** Opens email verification only after the registration request succeeds. */
export async function registerPasswordAccount(
  request: RegistrationRequest,
  signal: AbortSignal,
  register: (request: RegistrationRequest, signal: AbortSignal) => Promise<string>,
  onVerificationRequired: (params: { email: string }) => void,
): Promise<void> {
  await register(request, signal);
  if (!signal.aborted) onVerificationRequired({ email: request.email });
}

/** Provides customer-facing guidance for registration failures. */
export function registrationErrorMessage(status: number): string {
  if (status === 409) {
    return 'An account with this email already exists. Sign in or use another email.';
  }

  if (status === 0) {
    return 'Could not connect. Check your connection and try again.';
  }

  return 'Could not create your account. Check your details and try again.';
}
