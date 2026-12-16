import { ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { HomeQuickAction, homeQuickActions } from '../navigation/homeQuickActions';

interface HomeQuickActionsProps {
  onAction: (action: HomeQuickAction) => void;
}

export function HomeQuickActions({ onAction }: HomeQuickActionsProps) {
  const { colors } = useAppTheme();
  const { width } = useWindowDimensions();
  const maxActionWidth = Math.min(264, Math.max(1, width - 2 * spacing.screen));

  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>Quick actions</Text>
      <ScrollView horizontal contentContainerStyle={styles.actions} showsHorizontalScrollIndicator
        keyboardShouldPersistTaps="handled">
        {homeQuickActions.map((action, index) => (
          <ActionButton
            key={action.id}
            label={action.label}
            icon={action.icon}
            trailingIcon="chevron-right"
            variant={index === 0 ? 'primary' : 'secondary'}
            onPress={() => onAction(action.id)}
            style={[styles.button, { maxWidth: maxActionWidth }]}
          />
        ))}
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.md, marginTop: spacing.xl },
  title: { ...typography.contentHeading },
  actions: { flexDirection: 'row', gap: spacing.sm, alignItems: 'stretch', paddingBottom: spacing.sm },
  button: { flexShrink: 0, gap: spacing.xs, paddingHorizontal: spacing.md },
});
