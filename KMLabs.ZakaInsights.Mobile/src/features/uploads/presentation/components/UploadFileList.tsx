import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { UploadFile, UploadMode } from '../../models/UploadApiTypes';
import { uploadTypeDetails } from '../../models/uploadOptions';
import { maxUploadFiles } from '../../models/uploadQueue';

interface UploadFileListProps {
  files: UploadFile[];
  mode: UploadMode;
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

export function UploadFileList({ files, mode, onClear, onRemove, busy, disabled }: UploadFileListProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const format = uploadTypeDetails[mode].fileFormat;
  const badge = colors.feedback[format === 'CSV' ? 'success' : 'error'];
  const limit = files.length >= maxUploadFiles;

  return (
    <View style={styles.list}>
      {limit ? <FeedbackNotice title="20-file limit reached" message="Remove a file before adding another." tone="warning" compact /> : null}
      <View style={styles.heading}>
        <View style={styles.title}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Selected files</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{files.length} of {maxUploadFiles}</Text>
        </View>
        <ActionButton label="Clear all" variant="text" onPress={onClear} disabled={disabled || busy} />
      </View>
      {files.map((file) => (
        <Panel key={file.uri} style={styles.row}>
          <View style={styles.fileIcon} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            <AppArtwork name="documents" size={31} />
            <Text style={[typography.compactLabel, styles.badge, { color: badge.foreground, backgroundColor: badge.surface }]}>{format}</Text>
          </View>
          <View style={styles.copy}>
            <Text style={[typography.bodyLarge, { color: colors.text }]}>{file.name}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{formatSize(file.size)}</Text>
          </View>
          <Pressable accessibilityLabel={`Remove ${file.name}`} accessibilityRole="button" disabled={disabled || busy}
            accessibilityState={{ disabled: disabled || busy }}
            style={({ pressed }) => [styles.remove, { borderColor: colors.softBorder, backgroundColor: colors.surfaceRaised,
              opacity: disabled || busy ? 0.48 : pressed ? 0.78 : 1 }]}
            onPress={() => { recordInteraction(); onRemove(file); }}>
            <ControlIcon name="close" size={17} color={colors.text} />
          </Pressable>
        </Panel>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.sm },
  heading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  title: { flexGrow: 1, flexShrink: 1, flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, padding: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  fileIcon: { alignItems: 'center', flexShrink: 0 },
  badge: { marginTop: -6, borderRadius: radius.sm, paddingHorizontal: spacing.xs },
  remove: { width: 44, height: 44, borderRadius: 22, borderWidth: StyleSheet.hairlineWidth,
    flexShrink: 0, alignItems: 'center', justifyContent: 'center' },
});
