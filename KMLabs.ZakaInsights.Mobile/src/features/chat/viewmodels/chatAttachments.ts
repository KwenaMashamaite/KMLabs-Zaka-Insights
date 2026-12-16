import type { ChatAttachment } from '../models/ChatAttachment';

export const maximumChatImages = 3;
export const maximumChatImageBytes = 4 * 1024 * 1024;

const types = [
  ['image/png', [137, 80, 78, 71, 13, 10, 26, 10]],
  ['image/jpeg', [255, 216, 255]],
  ['image/gif', [71, 73, 70, 56, 55, 97]],
  ['image/gif', [71, 73, 70, 56, 57, 97]],
  ['image/webp', [82, 73, 70, 70]],
] as const;

export function chatAttachmentType(bytes: Uint8Array, declared?: string | null): ChatAttachment['mediaType'] | undefined {
  if (bytes.length < 1 || bytes.length > maximumChatImageBytes) return undefined;
  const kind = types.find(([media, signature]) => signature.every((byte, index) => bytes[index] === byte)
    && (media !== 'image/webp' || [87, 69, 66, 80].every((byte, index) => bytes[index + 8] === byte)))?.[0];
  const expected = declared?.trim().toLowerCase();
  return kind && (!expected || expected === 'application/octet-stream' || expected === kind) ? kind : undefined;
}

export function clipboardChatAttachment(dataUrl: string): ChatAttachment | undefined {
  const prefix = /^data:(image\/(?:png|jpeg|webp|gif));base64,/i.exec(dataUrl);
  if (!prefix) return;
  const data = dataUrl.slice(prefix[0].length);
  if (!data || data.length % 4 || data.length > Math.ceil(maximumChatImageBytes / 3) * 4
    || !/^[A-Za-z0-9+/]+={0,2}$/.test(data)) return;
  const bytes = data.length / 4 * 3 - (data.endsWith('==') ? 2 : data.endsWith('=') ? 1 : 0);
  if (bytes < 1 || bytes > maximumChatImageBytes) return;
  try {
    const header = Uint8Array.from(atob(data.slice(0, 16)), (byte) => byte.charCodeAt(0));
    const mediaType = chatAttachmentType(header, prefix[1]);
    if (!mediaType) return;
    const extension = mediaType === 'image/jpeg' ? 'jpg' : mediaType.split('/')[1];
    return { fileName: 'Pasted image.' + extension, mediaType, data };
  } catch {
    return undefined;
  }
}
