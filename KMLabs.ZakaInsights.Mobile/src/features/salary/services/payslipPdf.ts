const passwordRequiredMessage = 'Set a document password before opening stored documents.';

export function isDocumentPasswordRequired(status: number, contentType: string, body: ArrayBuffer): boolean {
  if (status !== 400 || !contentType.toLowerCase().includes('application/json') || body.byteLength > 4096) return false;

  try {
    const json = String.fromCharCode(...new Uint8Array(body));
    return JSON.parse(json).message === passwordRequiredMessage;
  } catch {
    return false;
  }
}

export function isPayslipPdf(bytes: ArrayBuffer): boolean {
  const header = new Uint8Array(bytes, 0, Math.min(bytes.byteLength, 8));
  return /^%PDF-\d\.\d/.test(String.fromCharCode(...header));
}

export interface TemporaryPayslipShare {
  isAvailable: () => Promise<boolean>;
  write: (data: Uint8Array) => Promise<void>;
  launch: () => Promise<void>;
  remove: () => Promise<void>;
}

export async function sharePayslipPdf(bytes: ArrayBuffer, share: TemporaryPayslipShare): Promise<'finished' | 'unsupported' | 'failed'> {
  if (!isPayslipPdf(bytes)) return 'failed';

  let created = false;
  try {
    if (!await share.isAvailable()) return 'unsupported';
    created = true;
    await share.write(new Uint8Array(bytes));
    await share.launch();
    // The native promise also resolves when the chooser is cancelled.
    return 'finished';
  } catch {
    return 'failed';
  } finally {
    if (created) {
      try {
        await share.remove();
      } catch {
        // Do not mask the share result. The app-private file is still the encrypted PDF.
      }
    }
  }
}
