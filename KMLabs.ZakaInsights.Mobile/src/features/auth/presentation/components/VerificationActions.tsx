import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { spacing } from '../../../../theme/layoutTokens';

interface VerificationActionsProps {
  primaryLabel: string;
  onPrimary: () => void;
  secondaryLabel?: string;
  onSecondary?: () => void;
  disabled: boolean;
  primaryBusy?: boolean;
}

export function VerificationActions({
  primaryLabel, onPrimary, secondaryLabel, onSecondary, disabled, primaryBusy = false,
}: VerificationActionsProps) {
  return (
    <View style={styles.row}>
      <ActionButton label={primaryLabel} onPress={onPrimary} variant="text" disabled={disabled} busy={primaryBusy} style={styles.action} />
      {secondaryLabel && onSecondary ? (
        <ActionButton label={secondaryLabel} onPress={onSecondary} variant="text" disabled={disabled} style={styles.action} />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' },
  action: { paddingHorizontal: spacing.xs },
});
