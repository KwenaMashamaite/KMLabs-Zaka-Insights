interface BiometricRecoveryDependencies {
  readEnrolledEmail: () => Promise<string | null>;
  restoreSession: (email: string | null) => Promise<boolean>;
  onCancelled: () => void;
  onFailure: (error: unknown) => void;
}

/** The native prompt unlocks only the saved identity. It never starts a password sign-in. */
export async function completeBiometricSignIn(dependencies: BiometricRecoveryDependencies): Promise<void> {
  try {
    const email = await dependencies.readEnrolledEmail();
    if (!await dependencies.restoreSession(email)) dependencies.onCancelled();
  } catch (reason) {
    if (reason instanceof Error && reason.name === 'BiometricAuthenticationCancelledError') dependencies.onCancelled();
    else dependencies.onFailure(reason);
  }
}
