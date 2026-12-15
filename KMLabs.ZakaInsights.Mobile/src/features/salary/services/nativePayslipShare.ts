import { File, Paths } from 'expo-file-system';
import * as Sharing from 'expo-sharing';
import { Platform } from 'react-native';
import { sharePayslipPdf } from './payslipPdf';

export function shareNativePayslipPdf(bytes: ArrayBuffer) {
  let file: File | undefined;
  let owned = false;
  return sharePayslipPdf(bytes, {
    isAvailable: async () => Platform.OS !== 'web' && await Sharing.isAvailableAsync(),
    write: async (data) => {
      file = new File(Paths.cache, `Payslip-${Date.now()}-${Math.random().toString(36).slice(2)}.pdf`);
      file.create({ overwrite: false });
      owned = true;
      file.write(data);
    },
    launch: async () => {
      if (!file) throw new Error('No file prepared.');
      await Sharing.shareAsync(file.uri, { dialogTitle: 'Share original payslip PDF', mimeType: 'application/pdf', UTI: 'com.adobe.pdf' });
    },
    remove: async () => {
      if (owned && file?.exists) file.delete();
    },
  });
}
