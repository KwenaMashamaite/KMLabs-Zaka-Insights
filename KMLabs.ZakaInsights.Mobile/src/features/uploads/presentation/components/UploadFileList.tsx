import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { UploadFile, UploadMode } from '../../models/UploadApiTypes';
import { maxUploadFiles } from '../../models/uploadQueue';

interface UploadFileListProps {
  files: UploadFile[];
  mode: UploadMode;
  onAddMore: () => void;
  onClear: () => void;
  onRemove: (file: UploadFile) => void;
  busy?: boolean;
  disabled?: boolean;
}

function formatSize(size?: number | null): string {
  if (size == null || !Number.isFinite(size)) return 'Size unavailable';
  if (size < 1024) return `${size} B`;
  return size < 1024 * 1024 ? `${Math.round(size / 1024)} KB` : `${(size / (1024 * 1024)).toFixed(1)} MB`;
}

export function UploadFileList({ files, mode, onAddMore, onClear, onRemove, busy, disabled }: UploadFileListProps) {
  const { colors } = useAppTheme();
  const format = mode === 'transactions' ? 'CSV' : 'PDF';
  const limit = files.length >= maxUploadFiles;

  return (
    <View style={styles.list}>
      {limit ? <FeedbackNotice title="20-file limit reached" message="Remove a file before adding another." tone="warning" compact /> : null}
      <View style={styles.heading}>
        <Text accessibilityRole="header" style={[typography.contentHeading, styles.copy, { color: colors.text }]}>Selected files · {files.length}</Text>
        <ActionButton label="Clear all" variant="text" onPress={onClear} disabled={disabled || busy} />
      </View>
      {files.map((file) => (
        <Panel key={file.uri} style={styles.row}>
          <ControlIcon name="receipt" color={colors.muted} />
          <View style={styles.copy}>
            <Text style={[typography.bodyLarge, { color: colors.text }]}>{file.name}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{format} · {formatSize(file.size)}</Text>
          </View>
          <ActionButton label="Remove" accessibilityLabel={`Remove ${file.name}`} onPress={() => onRemove(file)}
            variant="text" disabled={disabled || busy} />
        </Panel>
      ))}
      <ActionButton label={busy ? 'Opening file picker…' : 'Add more files'} icon="upload" onPress={onAddMore}
        variant="secondary" busy={busy} disabled={disabled || limit} />
    </View>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.sm },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  copy: { flexGrow: 1, flexShrink: 1, flexBasis: 96 },
});
