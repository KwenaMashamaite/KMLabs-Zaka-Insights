import { ActionButton } from './ActionButton';
import { SheetActionFooter } from './SheetActionFooter';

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
  return (
    <SheetActionFooter>
      <ActionButton disabled={busy} label={cancelLabel} onPress={onCancel} variant="secondary" />
      <ActionButton
        busy={busy}
        disabled={confirmDisabled}
        label={confirmLabel}
        onPress={onConfirm}

        variant={danger ? 'danger' : 'primary'}
      />
    </SheetActionFooter>
  );
}
