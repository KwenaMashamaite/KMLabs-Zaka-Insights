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
