import { StyleSheet, Text, View } from 'react-native';
import { TextLink } from '../../../../shared/components/TextLink';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';

export function AuthLinkPrompt({ prompt, label, disabled, onPress }: {
  prompt: string;
  label: string;
  disabled?: boolean;
  onPress: () => void;
}) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.row}>
      <Text style={[styles.prompt, { color: colors.muted }]}>{prompt}</Text>
      <TextLink label={label} disabled={disabled} onPress={onPress} />
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'center',
    columnGap: spacing.sm, marginTop: spacing.lg },
  prompt: { ...typography.body, flexShrink: 1, textAlign: 'center' },
});
