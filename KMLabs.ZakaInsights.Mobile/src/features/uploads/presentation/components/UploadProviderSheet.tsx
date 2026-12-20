import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { UploadProviderArtwork } from './UploadProviderArtwork';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { UploadMode, UploadProviderOption } from '../../models/UploadApiTypes';
import { uploadTypeDetails } from '../../models/uploadOptions';

interface UploadProviderSheetProps {
  visible: boolean;
  mode: UploadMode;
  selectedProviderId: string;
  providers: UploadProviderOption[];
  onClose: () => void;
  onSelect: (providerId: string) => void;
}

export function UploadProviderSheet({ visible, mode, selectedProviderId, providers, onClose, onSelect }: UploadProviderSheetProps) {
  const { colors } = useAppTheme();
  const details = uploadTypeDetails[mode];

  return (
    <BottomSheet visible={visible} title={details.chooserTitle} onClose={onClose}>
      <View style={styles.list} accessibilityRole="radiogroup" accessibilityLabel={details.providerLabel}>
        {providers.map((provider) => {
          const selected = provider.id === selectedProviderId;
          return (
            <Pressable key={provider.id} accessibilityRole="radio" accessibilityState={{ checked: selected }}
              accessibilityLabel={`${provider.name}, ${details.format}`}
              onPress={() => { onClose(); if (!selected) onSelect(provider.id); }}
              style={({ pressed }) => [styles.row, {
                backgroundColor: pressed ? colors.surfaceRaised : selected ? colors.informationSurface : colors.surface,
                borderColor: selected ? colors.feedback.info.border : colors.softBorder,
              }]}>
              <UploadProviderArtwork providerId={provider.id} />
              <View style={styles.copy}>
                <Text style={[typography.contentHeading, { color: colors.text }]}>{provider.name}</Text>
                <Text style={[typography.caption, { color: colors.muted }]}>{details.format}</Text>
              </View>
              <SelectionMark selected={selected} />
            </Pressable>
          );
        })}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.sm },
  row: { borderRadius: radius.md, borderWidth: 1, minHeight: 54, padding: spacing.md, flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
});
