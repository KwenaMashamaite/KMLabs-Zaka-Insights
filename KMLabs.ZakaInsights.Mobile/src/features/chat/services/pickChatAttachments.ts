import * as DocumentPicker from 'expo-document-picker';
import { File, Paths } from 'expo-file-system';
import type { ChatAttachment } from '../models/ChatAttachment';
import { chatAttachmentType, maximumChatImageBytes } from '../viewmodels/chatAttachments';

export async function pickChatAttachments(remaining: number) {
  const selection = await DocumentPicker.getDocumentAsync({ type: ['image/png', 'image/jpeg', 'image/webp', 'image/gif'],
    multiple: remaining > 1, copyToCacheDirectory: true });
  if (selection.canceled) return { images: [], rejected: 0 };
  const images: ChatAttachment[] = [];
  let rejected = 0;
  for (const asset of selection.assets) {
    const file = new File(asset.uri);
    try {
      if (images.length >= remaining) { rejected++; continue; }
      const size = asset.size ?? file.size;
      if (!size || size > maximumChatImageBytes) { rejected++; continue; }
      const payload = await file.bytes();
      const mediaType = chatAttachmentType(payload, asset.mimeType);
      if (!mediaType) { rejected++; continue; }
      const data = await file.base64();
      images.push({ fileName: asset.name.trim().slice(0, 255) || 'Image', mediaType, data });
    } catch {
      rejected++;
    } finally {
      if (asset.uri.startsWith(Paths.cache.uri.replace(/\/$/, '') + '/')) {
        try { file.delete(); } catch { /* The picker cache may already have been cleared. */ }
      }
    }
  }
  return { images, rejected };
}
