import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';

type PasswordStatusSource = Pick<IUploadsApiClient, 'getDocumentPasswordStatus'>;

/** Fail closed rather than treating an unverified password response as configured. */
export async function verifyDocumentAccess(client: PasswordStatusSource, signal: AbortSignal) {
  const status = await client.getDocumentPasswordStatus(signal);
  if (signal.aborted) {
    const error = new Error('Cancelled');
    error.name = 'AbortError';
    throw error;
  }
  if (typeof status?.isSet !== 'boolean') throw new Error('Document security could not be verified.');
  return status;
}

export async function readProtectedDocument<T>(client: PasswordStatusSource, signal: AbortSignal, read: () => Promise<T>) {
  const status = await verifyDocumentAccess(client, signal);
  return status.isSet ? { kind: 'ready' as const, data: await read() } : { kind: 'password' as const };
}
