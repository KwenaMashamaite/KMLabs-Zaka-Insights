import { StyleSheet, View, useWindowDimensions } from 'react-native';
import { spacing } from '../../theme/layoutTokens';
import { ActionButton } from './ActionButton';

interface ConfirmationActionsProps {
  confirmLabel: string;
  onCancel: () => void;
  onConfirm: () => void;
  cancelLabel?: string;
  danger?: boolean;
  busy?: boolean;
  confirmDisabled?: boolean;
}

export function ConfirmationActions({
  confirmLabel, onCancel, onConfirm, cancelLabel = 'Cancel', danger = false, busy = false, confirmDisabled = false,
}: ConfirmationActionsProps) {
  const { fontScale } = useWindowDimensions();

  return (
    <View style={[styles.actions, fontScale >= 1.6 && styles.stacked]}>
      <ActionButton disabled={busy} label={cancelLabel} onPress={onCancel} style={fontScale >= 1.6 ? undefined : styles.action} variant="secondary" />
      <ActionButton
        busy={busy}
        disabled={confirmDisabled}
        label={confirmLabel}
        onPress={onConfirm}
        style={fontScale >= 1.6 ? undefined : styles.action}
        variant={danger ? 'danger' : 'primary'}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  actions: { flexDirection: 'row', gap: spacing.sm },
  stacked: { flexDirection: 'column' },
  action: { flex: 1 },
});
