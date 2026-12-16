import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { SignOutPhase } from '../../viewmodels/SignOutConfirmationController';

interface SignOutConfirmationSheetProps {
  phase: SignOutPhase;
  onCancel: () => void;
  onConfirm: () => void;
}

export function SignOutConfirmationSheet({ phase, onCancel, onConfirm }: SignOutConfirmationSheetProps) {
  const busy = phase === 'busy';
  const failed = phase === 'error';
  const title = busy ? 'Signing out...' : failed ? 'Could not sign out' : 'Sign out?';
  const subtitle = busy ? 'Please wait a moment.' : failed ? 'You are still signed in.' : 'You can sign back in at any time.';
  const noticeTitle = busy ? 'Ending your session' : failed ? 'Sign-out could not finish' : 'Your account stays intact';
  const noticeCopy = busy ? 'This usually takes a moment.' : failed
    ? 'Try again to complete signing out.'
    : 'Signing out ends this session. It does not delete statements, transactions, or plans.';

  return (
    <ConfirmationSheet
      busy={busy}
      confirmLabel={failed ? 'Try again' : 'Sign out'}
      danger={!failed}
      hideActionsWhenBusy
      onCancel={onCancel}
      onConfirm={onConfirm}
      subtitle={subtitle}
      title={title}
      visible={phase !== 'closed'}
    >
      <FeedbackNotice busy={busy} compact title={noticeTitle} message={noticeCopy} tone={failed ? 'error' : 'info'} />
    </ConfirmationSheet>
  );
}
