import type { RegistrationErrors, RegistrationFormValues } from '../models/RegistrationForm';

export const defaultOtpCodeLength = 6;

export function normalizeEmail(value: string): string {
  return value.trim().toLowerCase();
}

export function maskEmail(email: string): string {
  const [localPart, domain] = email.split('@');

  if (!localPart || !domain) {
    return 'your email address';
  }

  const visiblePart = localPart.slice(0, Math.min(2, localPart.length));
  return `${visiblePart}${'*'.repeat(Math.max(1, localPart.length - visiblePart.length))}@${domain}`;
}

export function isValidEmail(email: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
}

export function isValidPassword(password: string): boolean {
  return password.length >= 8 && /[A-Za-z]/.test(password) && /\d/.test(password);
}

/** Validates the existing account creation requirements in keyboard order. */
export function validateRegistration(values: RegistrationFormValues): RegistrationErrors {
  const errors: RegistrationErrors = {};

  if (!values.name.trim()) {
    errors.name = 'Enter your first name.';
  }

  if (!values.surname.trim()) {
    errors.surname = 'Enter your surname.';
  }

  if (!isValidEmail(normalizeEmail(values.email))) {
    errors.email = 'Enter a valid email address.';
  }

  if (!isValidPassword(values.password)) {
    errors.password = 'Use at least 8 characters with letters and numbers.';
  }

  if (!values.confirmPassword) {
    errors.confirmPassword = 'Repeat your password.';
  } else if (values.password !== values.confirmPassword) {
    errors.confirmPassword = 'Your passwords do not match.';
  }

  return errors;
}

/** Builds the existing registration request without sending the confirmation field. */
export function buildRegistrationRequest(values: RegistrationFormValues): Omit<RegistrationFormValues, 'confirmPassword'> {
  return {
    name: values.name.trim(),
    surname: values.surname.trim(),
    email: normalizeEmail(values.email),
    password: values.password,
  };
}

export interface PasswordResetErrors {
  code?: string;
  password?: string;
  confirmPassword?: string;
}

export function validatePasswordReset(code: string, password: string, confirmPassword: string): PasswordResetErrors {
  const errors: PasswordResetErrors = {};
  if (code.length !== defaultOtpCodeLength) {
    errors.code = 'Enter the ' + defaultOtpCodeLength + '-digit reset code.';
  }

  if (!isValidPassword(password)) {
    errors.password = 'Use at least 8 characters with letters and numbers.';
  }

  if (!confirmPassword) {
    errors.confirmPassword = 'Repeat your new password.';
  } else if (password !== confirmPassword) {
    errors.confirmPassword = 'Your passwords do not match.';
  }

  return errors;
}


/** Accepts pasted reset codes while retaining only the required digits. */
export function normalizePasswordResetCode(value: string): string {
  return value.replace(/\D/g, '').slice(0, defaultOtpCodeLength);
}
