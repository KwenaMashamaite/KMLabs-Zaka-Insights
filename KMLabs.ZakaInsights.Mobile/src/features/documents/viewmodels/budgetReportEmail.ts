import type { LibraryDocument } from '../models/LibraryDocument';

export function selectedBudgetEmailPath(document: LibraryDocument): string | undefined {
  const kind = String(document.kind).toLowerCase();
  return !document.isStored && (kind === '1' || kind === 'budget') && /^budget-[1-9]\d*-\d{4}-(0[1-9]|1[0-2])$/.test(document.id)
    ? '/api/documents/' + encodeURIComponent(document.id) + '/email' : undefined;
}

export function confirmedReportEmailQueue(status: number, body: string): boolean {
  try {
    const value = JSON.parse(body.replace(/^\uFEFF/, ''));
    return status === 202 && value?.success === true && value.data === true;
  } catch {
    return false;
  }
}
