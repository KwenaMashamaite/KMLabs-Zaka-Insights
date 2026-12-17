import { ActionButton } from './ActionButton';
import { SheetActionFooter } from './SheetActionFooter';

interface ConfirmationActionProps {
  confirmLabel: string;
  onConfirm: () => void;
  danger?: boolean;
  busy?: boolean;
  confirmDisabled?: boolean;
}

interface ConfirmationActionsProps extends ConfirmationActionProps {
  onCancel: () => void;
  cancelLabel?: string;
}

function confirmationButton({ confirmLabel, onConfirm, danger = false, busy = false, confirmDisabled = false }: ConfirmationActionProps) {
  return <ActionButton busy={busy} disabled={confirmDisabled} label={confirmLabel} onPress={onConfirm}
    variant={danger ? 'danger' : 'primary'} />;
}

/** A bottom sheet already supplies a close control. */
export function SheetConfirmationAction(props: ConfirmationActionProps) {
  return <SheetActionFooter>{confirmationButton(props)}</SheetActionFooter>;
}

export function ConfirmationActions({ onCancel, cancelLabel = 'Cancel', ...confirm }: ConfirmationActionsProps) {
  return (
    <SheetActionFooter>
      <ActionButton disabled={confirm.busy} label={cancelLabel} onPress={onCancel} variant="secondary" />
      {confirmationButton(confirm)}
    </SheetActionFooter>
  );
}
