export async function runAuthCleanup(operations: readonly (() => Promise<void>)[]): Promise<void> {
  const results = await Promise.allSettled(operations.map((operation) => Promise.resolve().then(operation)));
  const failure = results.find((result) => result.status === 'rejected');

  if (failure?.status === 'rejected') {
    throw failure.reason;
  }
}

export async function completeSignOut(clearSession: () => Promise<void>, clearBiometrics: () => Promise<void>, onSignedOut: () => void): Promise<void> {
  await runAuthCleanup([clearSession, clearBiometrics]);
  onSignedOut();
}
export async function finishDeletedAccount(clearSession: () => Promise<void>, clearBiometrics: () => Promise<void>): Promise<boolean> {
  try {
    await runAuthCleanup([clearSession, clearBiometrics]);
    return true;
  } catch {
    return false;
  }
}
