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
}

export function ConfirmationSheet({
  visible, title, eyebrow, subtitle, confirmLabel, onCancel, onConfirm, children,
  danger = false, busy = false, confirmDisabled = false,
}: ConfirmationSheetProps) {
  return (
    <BottomSheet
      dismissible={!busy}
      eyebrow={eyebrow}
      footer={
        <ConfirmationActions
          busy={busy}
          confirmDisabled={confirmDisabled}
          confirmLabel={confirmLabel}
          danger={danger}
          onCancel={onCancel}
          onConfirm={onConfirm}
        />
      }
      onClose={onCancel}
      subtitle={subtitle}
      title={title}
      visible={visible}
    >
      {children}
    </BottomSheet>
  );
}
