import { Text, View } from 'react-native';
import { UploadMode } from '../../models/UploadApiTypes';
import { UploadStyles } from '../uploadStyles';

export function UploadProgress({ mode, styles }: { mode: UploadMode; styles: UploadStyles }) {
  const title = mode === 'statements' ? 'Uploading statements' : mode === 'transactions' ? 'Uploading transactions' : 'Uploading payslip';
  return <View style={styles.progressCard}><View style={styles.progressHeader}><Text style={styles.progressTitle}>{title}</Text><Text style={styles.progressCopy}>Processing securely…</Text></View><View style={styles.progressTrack}><View style={styles.progressFill} /></View></View>;
}
