import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { UploadMode } from '../../models/UploadApiTypes';
import { uploadTypeDetails } from '../../models/uploadOptions';
import { maxUploadFiles } from '../../models/uploadQueue';

interface UploadDropZoneProps {
  mode: UploadMode;
  onPress: () => void;
  busy?: boolean;
  disabled?: boolean;
}

export function UploadDropZone({ mode, onPress, busy, disabled }: UploadDropZoneProps) {
  const { colors } = useAppTheme();

  const { title, fileFormat } = uploadTypeDetails[mode];
  return (
    <Panel style={styles.panel}>
      <AppArtwork name="uploads" size={92} />
      <View style={styles.copy}>
        <Text accessibilityRole="header" style={[typography.contentHeading, styles.centered, { color: colors.text }]}>{title}</Text>
        <Text style={[typography.body, styles.centered, { color: colors.muted }]}>
          Select up to {maxUploadFiles} {fileFormat} files.
        </Text>
      </View>
      <ActionButton label={busy ? 'Opening file picker…' : 'Browse files'} onPress={onPress}
        busy={busy} disabled={disabled} style={styles.button} />
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { alignItems: 'center', gap: spacing.md, padding: spacing.lg, paddingTop: spacing.xl },
  copy: { gap: spacing.xs },
  centered: { textAlign: 'center' },
  button: { alignSelf: 'stretch', marginTop: spacing.sm },
});
