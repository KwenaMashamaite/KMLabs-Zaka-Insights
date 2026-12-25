import { pdfExportName } from '../viewmodels/documentPdf';
import { Directory, File, Paths } from 'expo-file-system';
import { EncodingType, getContentUriAsync, StorageAccessFramework } from 'expo-file-system/legacy';
import * as Sharing from 'expo-sharing';
import { Platform } from 'react-native';

async function withCachedPdf<T>(bytes: ArrayBuffer, name: string | undefined, action: (file: File) => Promise<T>): Promise<T> {
  const directory = new Directory(Paths.cache, 'zaka-document-' + Date.now() + '-' + Math.random().toString(36).slice(2));
  directory.create({ idempotent: false });
  try {
    const file = new File(directory, pdfExportName(name));
    file.create({ overwrite: false });
    file.write(new Uint8Array(bytes));
    return await action(file);
  } finally {
    try { if (directory.exists) directory.delete(); } catch { /* Cache cleanup is best effort. */ }
  }
}

export async function openNativePdf(bytes: ArrayBuffer, action: 'preview' | 'share', name?: string): Promise<'opened' | 'unavailable' | 'failed'> {
  if (Platform.OS === 'web') return 'unavailable';
  if ((action === 'share' || Platform.OS !== 'android') && !(await Sharing.isAvailableAsync())) return 'unavailable';
  try {
    await withCachedPdf(bytes, name, async (file) => {
      if (action === 'preview' && Platform.OS === 'android') {
        const uri = await getContentUriAsync(file.uri);
        const { startActivityAsync } = await import('expo-intent-launcher');
        await startActivityAsync('android.intent.action.VIEW', { data: uri, flags: 1, type: 'application/pdf' });
      } else {
        await Sharing.shareAsync(file.uri, { dialogTitle: 'Open or share PDF', mimeType: 'application/pdf', UTI: 'com.adobe.pdf' });
      }
    });
    return 'opened';
  } catch {
    return 'failed';
  }
}

/** Save the original bytes to a user-chosen folder, without altering PDF protection. */
export async function downloadNativePdf(bytes: ArrayBuffer, name?: string, allowShareFallback = true): Promise<'saved' | 'handed-off' | 'cancelled' | 'unavailable' | 'failed'> {
  if (Platform.OS !== 'android') {
    if (!allowShareFallback) return 'unavailable';
    const result = await openNativePdf(bytes, 'share', name);
    return result === 'opened' ? 'handed-off' : result;
  }
  let target: string | undefined;
  try {
    const folder = await StorageAccessFramework.requestDirectoryPermissionsAsync();
    if (!folder.granted) return 'cancelled';
    await withCachedPdf(bytes, name, async (file) => {
      const contents = await file.base64();
      target = await StorageAccessFramework.createFileAsync(folder.directoryUri, pdfExportName(name).slice(0, -4), 'application/pdf');
      await StorageAccessFramework.writeAsStringAsync(target, contents, { encoding: EncodingType.Base64 });
    });
    return 'saved';
  } catch {
    if (target) {
      try { await StorageAccessFramework.deleteAsync(target, { idempotent: true }); } catch { /* The provider may reject cleanup. */ }
    }
    return 'failed';
  }
}
