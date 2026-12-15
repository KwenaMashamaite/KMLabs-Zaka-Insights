import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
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

  return (
    <Panel style={styles.panel}>
      <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}><ControlIcon name="upload" color={colors.text} /></View>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Choose files</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{uploadTypeDetails[mode].format} from the selected provider. Add up to {maxUploadFiles} files.</Text>
      <ActionButton label={busy ? 'Opening file picker…' : 'Browse files'} onPress={onPress} busy={busy} disabled={disabled} variant="secondary" style={styles.button} />
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { gap: spacing.sm },
  icon: { height: 38, width: 38, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
  button: { alignSelf: 'flex-start' },
});
