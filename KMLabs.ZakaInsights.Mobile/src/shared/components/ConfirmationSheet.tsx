import { ReactNode } from 'react';
import { BottomSheet } from './BottomSheet';
import { ConfirmationActions } from './ConfirmationActions';

interface ConfirmationSheetProps {
  visible: boolean;
  title: string;
  eyebrow?: string;
  subtitle?: string;
  confirmLabel: string;
  onCancel: () => void;
  onConfirm: () => void;
  children?: ReactNode;
  danger?: boolean;
  busy?: boolean;
  confirmDisabled?: boolean;
  hideActionsWhenBusy?: boolean;
}

export function ConfirmationSheet({
  visible, title, eyebrow, subtitle, confirmLabel, onCancel, onConfirm, children,
  danger = false, busy = false, confirmDisabled = false, hideActionsWhenBusy = false,
}: ConfirmationSheetProps) {
  return (
    <BottomSheet
      dismissible={!busy}
      eyebrow={eyebrow}
      footer={hideActionsWhenBusy && busy ? undefined : (
        <ConfirmationActions
          busy={busy}
          confirmDisabled={confirmDisabled}
          confirmLabel={confirmLabel}
          danger={danger}
          onCancel={onCancel}
          onConfirm={onConfirm}
        />
      )}
      onClose={onCancel}
      purposeTone={danger ? 'warning' : 'info'}
      subtitle={subtitle}
      title={title}
      visible={visible}
    >
      {children}
    </BottomSheet>
  );
}
