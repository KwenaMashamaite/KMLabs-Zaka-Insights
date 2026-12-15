import { StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { HomeQuickAction, homeQuickActions } from '../navigation/homeQuickActions';

interface HomeQuickActionsProps {
  onAction: (action: HomeQuickAction) => void;
}

export function HomeQuickActions({ onAction }: HomeQuickActionsProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 360 || fontScale > 1.25;

  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={[styles.title, { color: colors.text }]}>Quick actions</Text>
      <View style={[styles.actions, stacked && styles.stacked]}>
        {homeQuickActions.map((action, index) => (
          <ActionButton
            key={action.id}
            label={action.label}
            icon={action.icon}
            trailingIcon="chevron-right"
            variant={index === 0 ? 'primary' : 'secondary'}
            onPress={() => onAction(action.id)}
            style={[styles.button, stacked && styles.stackedButton]}
          />
        ))}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.md, marginTop: spacing.xl },
  title: { ...typography.contentHeading },
  actions: { flexDirection: 'row', gap: spacing.sm },
  stacked: { flexDirection: 'column' },
  button: { flex: 1, minWidth: 0, gap: spacing.xs, paddingHorizontal: spacing.sm },
  stackedButton: { flex: 0 },
});
