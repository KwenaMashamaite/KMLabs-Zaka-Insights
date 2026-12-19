import { LabeledFieldFrame } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { UploadProviderArtwork } from './UploadProviderArtwork';

export function UploadProviderField({ label, providerId, value, disabled, expanded, onPress }: {
  label: string; providerId?: string; value: string; disabled: boolean; expanded: boolean; onPress: () => void;
}) {
  const [focused, setFocused] = useState(false);
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label + ', ' + value}
      accessibilityState={{ disabled, expanded }} disabled={disabled}
      onFocus={() => setFocused(true)} onBlur={() => setFocused(false)}
      onPress={() => { recordInteraction(); onPress(); }}>
      <LabeledFieldFrame label={label} focused={focused} disabled={disabled}>
        <View style={styles.row}>
          {providerId ? <UploadProviderArtwork providerId={providerId} /> : null}
          <Text style={[typography.input, styles.value, { color: colors.text }]}>{value}</Text>
          <ControlIcon name="chevron-down" color={colors.muted} />
        </View>
      </LabeledFieldFrame>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { flex: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.xs },
  value: { flex: 1, minWidth: 0 },
});
