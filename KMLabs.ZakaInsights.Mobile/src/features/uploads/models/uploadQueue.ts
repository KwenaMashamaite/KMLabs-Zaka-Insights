import type { UploadFile } from './UploadFile';
import type { UploadMode } from './UploadMode';

export const maxUploadFiles = 20;
const genericMime = new Set(['', 'application/octet-stream', 'binary/octet-stream', 'application/unknown']);
const csvMime = new Set(['text/csv', 'text/comma-separated-values', 'application/vnd.ms-excel', 'text/plain']);

export function queueFileType(mode: UploadMode, file: UploadFile): 'application/pdf' | 'text/csv' | null {
  const mime = file.mimeType?.split(';', 1)[0]?.toLowerCase().trim() ?? '';
  const name = file.name.trim().toLowerCase();
  if (!file.uri.trim() || file.size === 0) return null;
  if (mode === 'transactions') return name.endsWith('.csv') && (genericMime.has(mime) || csvMime.has(mime)) ? 'text/csv' : null;
  return name.endsWith('.pdf') && (genericMime.has(mime) || mime === 'application/pdf') ? 'application/pdf' : null;
}

export function addPickedUploadFiles(current: UploadFile[], picked: UploadFile[], mode: UploadMode) {
  const queue = [...current];
  const uris = new Set(current.map(({ uri }) => uri));
  let rejected = 0;
  let duplicates = 0;
  let excess = 0;
  for (const file of picked) {
    const mimeType = queueFileType(mode, file);
    if (!mimeType) {
      rejected += 1;
    } else if (uris.has(file.uri)) {
      duplicates += 1;
    } else if (queue.length >= maxUploadFiles) {
      excess += 1;
    } else {
      queue.push({ ...file, mimeType });
      uris.add(file.uri);
    }
  }
  return { queue, rejected, duplicates, excess };
}
