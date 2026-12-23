import { toAppError, safeServerMessage } from '../../../shared/errors/errors.ts';
import type { UploadFile } from '../models/UploadFile';
import type { UploadFileResult } from '../models/UploadFileResult';
import type { UploadOutcome } from '../models/UploadOutcome';

export function parseUploadAcknowledgement(body: string): { success: boolean; message: string } | null {
  try {
    const value = JSON.parse(body.replace(/^\uFEFF/, '').trim());
    return value && typeof value.success === 'boolean'
      ? { success: value.success, message: typeof value.message === 'string' ? value.message : '' }
      : null;
  } catch {
    return null;
  }
}

function classifyUploadError(error: unknown): { state: 'failed' | 'uncertain'; stop: boolean; message: string } {
  const failure = toAppError(error);
  const status = failure.status;
  const message = error instanceof Error ? error.message.toLowerCase() : '';
  if (failure.kind === 'sessionExpired' || failure.kind === 'sessionRecoveredRetry' || failure.kind === 'forbidden') {
    return { state: 'failed', stop: true, message: failure.message };
  }
  if (status === 428 || (status === 400 && message.includes('document password'))) {
    return { state: 'failed', stop: true, message: 'Check your document-password setup before trying again.' };
  }
  if (status === 409 || (status === 400 && /already (imported|exists)/.test(message))) {
    return { state: 'failed', stop: false, message: 'The import conflicts with an existing record. Check your records before trying again.' };
  }
  if (typeof status === 'number' && status >= 400 && status < 500 && ![408, 425, 429, 499].includes(status)) {
    return { state: 'failed', stop: false, message: safeServerMessage(error instanceof Error ? error.message : undefined) ?? 'The server rejected this file. Check it is an original export.' };
  }
  return { state: 'uncertain', stop: true, message: [failure.message, 'The import wasn’t confirmed. Check your records before importing this file again.'].filter(Boolean).join(' ') };
}

export async function runUploadBatch(
  files: UploadFile[],
  signal: AbortSignal,
  send: (file: UploadFile, signal: AbortSignal) => Promise<UploadFileResult>,
  onProgress: (outcomes: UploadOutcome[]) => void,
): Promise<UploadOutcome[]> {
  const rows: UploadOutcome[] = files.map((file) => ({
    key: file.uri, fileName: file.name, state: 'queued', message: 'Waiting to import',
  }));
  let stopped = false;
  const publish = () => onProgress([...rows]);

  for (const [index, file] of files.entries()) {
    const row = rows[index];
    if (stopped || signal.aborted) {
      rows[index] = { ...row, state: 'not-started', message: 'No import request was sent for this file.' };
      continue;
    }
    rows[index] = { ...row, state: 'working', message: 'Waiting for the server to confirm the import.' };
    publish();
    try {
      const result = await send(file, signal);
      if (result.success === true) {
        rows[index] = { ...row, state: 'imported', message: 'The server confirmed this import.' };
      } else if (result.success === false) {
        rows[index] = { ...row, state: 'failed', message: safeServerMessage(result.message) ?? 'The server rejected this file. Check it before trying again.' };
      } else {
        rows[index] = { ...row, state: 'uncertain', message: 'The import could not be confirmed. Check your records before importing again.' };
        stopped = true;
      }
    } catch (error) {
      const outcome = classifyUploadError(error);
      rows[index] = { ...row, state: outcome.state, message: outcome.message };
      stopped = outcome.stop;
    }
    publish();
  }
  publish();
  return rows;
}

export function mergeUploadOutcomes(previous: UploadOutcome[], current: UploadOutcome[]): UploadOutcome[] {
  const combined = new Map(previous.map((row) => [row.key, row]));
  for (const row of current) combined.set(row.key, row);
  return [...combined.values()];
}

export function queueAfterUpload(files: UploadFile[], outcomes: UploadOutcome[]): UploadFile[] {
  const noRetry = new Set(outcomes.filter(({ state }) => state === 'imported' || state === 'uncertain').map(({ key }) => key));
  return files.filter((file) => !noRetry.has(file.uri));
}

/** Only files that are still queued and definitively failed or were never sent can be retried. */
export function retryableUploadFiles(files: UploadFile[], outcomes: UploadOutcome[]): UploadFile[] {
  const eligible = new Set(outcomes.filter(({ state }) => state === 'failed' || state === 'not-started').map(({ key }) => key));
  return files.filter(({ uri }) => eligible.has(uri));
}
