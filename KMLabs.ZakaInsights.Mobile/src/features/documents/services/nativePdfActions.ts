import { File, Paths } from 'expo-file-system';
import { getContentUriAsync } from 'expo-file-system/legacy';
import * as Sharing from 'expo-sharing';
import { Platform } from 'react-native';

export async function openNativePdf(bytes: ArrayBuffer, action: 'preview' | 'share'): Promise<'opened' | 'unavailable' | 'failed'> {
  if (Platform.OS === 'web') return 'unavailable';
  if ((action === 'share' || Platform.OS !== 'android') && !(await Sharing.isAvailableAsync())) return 'unavailable';
  let file: File | undefined;
  let owned = false;
  try {
    file = new File(Paths.cache, 'ZakaInsights-' + Date.now() + '-' + Math.random().toString(36).slice(2) + '.pdf');
    file.create({ overwrite: false });
    owned = true;
    file.write(new Uint8Array(bytes));
    if (action === 'preview' && Platform.OS === 'android') {
      const uri = await getContentUriAsync(file.uri);
      const { startActivityAsync } = await import('expo-intent-launcher');
      await startActivityAsync('android.intent.action.VIEW', { data: uri, flags: 1, type: 'application/pdf' });
    } else {
      await Sharing.shareAsync(file.uri, { dialogTitle: 'Open or share PDF', mimeType: 'application/pdf', UTI: 'com.adobe.pdf' });
    }
    return 'opened';
  } catch {
    return 'failed';
  } finally {
    if (owned && file?.exists) {
      try { file.delete(); } catch { /* Cache cleanup is best effort. */ }
    }
  }
}
