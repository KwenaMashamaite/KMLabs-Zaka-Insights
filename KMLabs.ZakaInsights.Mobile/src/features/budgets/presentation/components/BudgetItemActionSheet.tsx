import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';

interface BudgetItemActionSheetProps {
  onCancel: () => void;
  onDelete: () => void;
  onEdit: () => void;
  title: string;
  visible: boolean;
}

export function BudgetItemActionSheet({ onCancel, onDelete, onEdit, title, visible }: BudgetItemActionSheetProps) {
  return (
    <BottomSheet visible={visible} onClose={onCancel} title="Budget item actions" subtitle={title}>
      <View style={styles.stack}>
        <BudgetItemAction label="Edit budget item" hint="Change the amount, dates, target, category or rules." onPress={onEdit} />
        <BudgetItemAction label="Remove budget item" hint="Permanently remove this item from the budget." destructive onPress={onDelete} />
      </View>
    </BottomSheet>
  );
}

function BudgetItemAction({ label, hint, destructive = false, onPress }: {
  label: string;
  hint: string;
  destructive?: boolean;
  onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const accent = destructive ? colors.error : colors.informationText;
  return <Pressable accessibilityRole="button" accessibilityLabel={label} accessibilityHint={hint}
    onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => [
      styles.action, { backgroundColor: pressed ? colors.surfaceRaised : colors.surface, borderColor: colors.border },
    ]}>
    <View style={[styles.artwork, { backgroundColor: destructive ? colors.errorSurface : colors.informationSurface }]}>
      <ControlIcon name={destructive ? 'trash' : 'edit'} color={accent} size={22} />
    </View>
    <View style={styles.copy}>
      <Text style={[typography.segment, { color: destructive ? colors.error : colors.text }]}>{label}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{hint}</Text>
    </View>
    <ControlIcon name="chevron-right" color={colors.muted} size={17} />
  </Pressable>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  action: { flexDirection: 'row', alignItems: 'center', minHeight: 62, borderWidth: StyleSheet.hairlineWidth,
    borderRadius: radius.lg, padding: spacing.md, gap: spacing.md },
  artwork: { width: 36, height: 36, flexShrink: 0, alignItems: 'center', justifyContent: 'center', borderRadius: radius.md },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
});
