import { typography } from '../../theme/layoutTokens';
import { StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';

interface FeaturePlaceholderViewProps {
  feature: string;
  description: string;
}

export function FeaturePlaceholderView({ feature, description }: FeaturePlaceholderViewProps) {
  const { colors } = useAppTheme();

  return (
    <View style={[styles.container, { backgroundColor: colors.background }]}>
      <Text style={[styles.eyebrow, { color: colors.muted }]}>ZakaInsights</Text>
      <Text style={[styles.title, { color: colors.text }]}>{feature}</Text>
      <Text style={[styles.description, { color: colors.muted }]}>{description}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, justifyContent: 'center', padding: 28 },
  eyebrow: { ...typography.compactLabel, letterSpacing: 1, textTransform: 'uppercase' },
  title: { ...typography.contentHeading, marginTop: 12 },
  description: { ...typography.body, marginTop: 12, maxWidth: 340 },
});
