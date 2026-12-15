import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';

interface SignOutConfirmationModalProps {
  visible: boolean;
  onCancel: () => void;
  onConfirm: () => void;
}

export function SignOutConfirmationModal({ onCancel, onConfirm, visible }: SignOutConfirmationModalProps) {
  return (
    <ConfirmationSheet
      confirmLabel="Sign out"
      danger
      eyebrow="ACCOUNT"
      onCancel={onCancel}
      onConfirm={onConfirm}
      subtitle="You will need to sign in again to access your account."
      title="Sign out?"
      visible={visible}
    />
  );
}
