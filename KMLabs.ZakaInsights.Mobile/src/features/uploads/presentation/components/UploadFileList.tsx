import { Pressable, Text, View } from 'react-native';
import { UploadFile, UploadMode } from '../../models/UploadApiTypes';
import { UploadGlyph } from './UploadGlyph';
import { UploadStyles } from '../uploadStyles';

interface UploadFileListProps {
  files: UploadFile[];
  mode: UploadMode;
  onAddMore: () => void;
  onClear: () => void;
  onRemove: (index: number) => void;
  styles: UploadStyles;
}

function formatSize(size?: number | null): string {
  if (!size || size < 1024) {
    return size ? `${size} B` : 'Size unavailable';
  }

  return size < 1024 * 1024 ? `${Math.round(size / 1024)} KB` : `${(size / (1024 * 1024)).toFixed(1)} MB`;
}

export function UploadFileList({ files, mode, onAddMore, onClear, onRemove, styles }: UploadFileListProps) {
  const type = mode === 'transactions' ? 'CSV' : 'PDF';
  return <View style={styles.fileList}><View style={styles.fileListHeader}><Text style={styles.fileListTitle}>{files.length} {files.length === 1 ? 'file' : 'files'} selected</Text><Pressable onPress={onClear}><Text style={styles.clearText}>Clear</Text></Pressable></View>{files.map((file, index) => <View key={`${file.uri}-${index}`} style={styles.fileRow}><View style={styles.fileType}><Text style={styles.fileTypeText}>{type}</Text></View><View style={styles.fileCopy}><Text numberOfLines={1} style={styles.fileName}>{file.name}</Text><Text style={styles.fileMeta}>{type} · {formatSize(file.size)}</Text></View><Pressable accessibilityLabel={`Remove ${file.name}`} onPress={() => onRemove(index)} style={styles.removeFile}><Text style={styles.removeFileText}>×</Text></Pressable></View>)}<Pressable onPress={onAddMore} style={styles.addMore}><UploadGlyph size={17} styles={styles} /><Text style={styles.addMoreText}>{mode === 'transactions' ? 'Add another CSV file' : mode === 'statements' ? 'Add more PDF statements' : 'Add more PDF payslips'}</Text></Pressable></View>;
}
