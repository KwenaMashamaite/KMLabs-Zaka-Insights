import { Pressable, Text, View } from 'react-native';
import { UploadMode } from '../../models/UploadApiTypes';
import { UploadGlyph } from './UploadGlyph';
import { UploadStyles } from '../uploadStyles';

interface UploadDropZoneProps {
  mode: UploadMode;
  onPress: () => void;
  compact?: boolean;
  styles: UploadStyles;
}

function titleFor(mode: UploadMode): string {
  return mode === 'statements' ? 'Choose statements' : mode === 'transactions' ? 'Choose transactions CSV' : 'Choose payslips';
}

function helpFor(mode: UploadMode): string {
  return mode === 'transactions' ? 'CSV transaction files · Up to 20 files' : 'PDF ' + (mode === 'statements' ? 'statements' : 'payslips') + ' · Up to 20 files';
}

export function UploadDropZone({ mode, onPress, compact = false, styles }: UploadDropZoneProps) {
  if (compact) {
    return <Pressable accessibilityRole="button" onPress={onPress} style={styles.compactDropZone}><View style={styles.uploadAvatar}><UploadGlyph size={19} styles={styles} /></View><View style={styles.compactDropCopy}><Text style={styles.compactDropTitle}>{titleFor(mode)}</Text><Text style={styles.dropHelp}>{helpFor(mode)}</Text></View></Pressable>;
  }

  return <Pressable accessibilityRole="button" onPress={onPress} style={styles.dropZone}><View style={styles.uploadAvatar}><UploadGlyph styles={styles} /></View><Text style={styles.dropTitle}>{titleFor(mode)}</Text><Text style={styles.dropHelp}>{helpFor(mode)}</Text><View style={styles.browseButton}><Text style={styles.browseButtonText}>Browse files</Text></View></Pressable>;
}
