import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';

interface SalaryActionSheetProps {
  deleteError?: string | null;
  deleting?: boolean;
  hasRetainedPdf?: boolean;
  onCancel: () => void;
  onDelete: () => void;
  onViewDocument?: () => void;
  paySlipMonth: string;
  provider: string;
  showDeleteConfirmation?: boolean;
  visible: boolean;
}

export function SalaryActionSheet({ deleteError, deleting, hasRetainedPdf, onCancel, onDelete, onViewDocument,
  paySlipMonth, provider, showDeleteConfirmation, visible }: SalaryActionSheetProps) {
  const subtitle = `${provider} · ${paySlipMonth}`;

  if (showDeleteConfirmation) return (
    <ConfirmationSheet visible={visible} eyebrow="Payslip" title="Delete payslip?" subtitle={subtitle}
      danger busy={deleting} confirmLabel="Delete payslip" onCancel={onCancel} onConfirm={onDelete}>
      <FeedbackNotice title="This can’t be undone" message={hasRetainedPdf
        ? "The imported payslip and its retained PDF will be removed." : "The imported payslip will be removed."} tone="warning" compact />
      {deleteError ? <FeedbackNotice title={deleteError} compact /> : null}
    </ConfirmationSheet>
  );

  return (
    <BottomSheet visible={visible} title="Payslip actions" subtitle={subtitle} onClose={onCancel}
      footer={<ActionButton label="Close" variant="secondary" onPress={onCancel} />}>
      {onViewDocument ? <SheetAction icon="receipt" label="View payslip PDF" hint="Open the retained payslip document" onPress={onViewDocument} /> : null}
      <SheetAction icon="close" label="Delete payslip" hint="Permanently remove this import" onPress={onDelete} />
    </BottomSheet>
  );
}
