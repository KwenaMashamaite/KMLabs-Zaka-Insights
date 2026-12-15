import { Text } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { SalaryStyles } from '../salaryStyles';

interface SalaryActionSheetProps {
  deleteError?: string | null;
  deleting?: boolean;
  onCancel: () => void;
  onDelete?: () => void;
  onViewDocument?: () => void;
  paySlipMonth: string;
  provider: string;
  showDeleteConfirmation?: boolean;
  showViewDocument: boolean;
  styles: SalaryStyles;
  visible: boolean;
}

export function SalaryActionSheet({
  deleteError, deleting = false, onCancel, onDelete, onViewDocument, paySlipMonth, provider,
  showDeleteConfirmation = false, showViewDocument, styles, visible,
}: SalaryActionSheetProps) {
  return (
    <BottomSheet visible={visible} dismissible={!deleting} onClose={onCancel} eyebrow="Payslip"
      title={showDeleteConfirmation ? 'Delete payslip?' : paySlipMonth}
      subtitle={showDeleteConfirmation ? paySlipMonth + ' from ' + provider + ' will be permanently deleted.' : provider}
      footer={showDeleteConfirmation && onDelete ? (
        <ConfirmationActions busy={deleting} danger confirmLabel="Delete payslip" onCancel={onCancel} onConfirm={onDelete} />
      ) : <ActionButton label="Cancel" variant="secondary" onPress={onCancel} />}>
      {deleteError ? <Text style={styles.errorMessage}>{deleteError}</Text> : null}
      {!showDeleteConfirmation && showViewDocument && onViewDocument ? (
        <SheetAction icon="receipt" label="View document" hint="Open the stored payslip PDF" onPress={onViewDocument} />
      ) : null}
      {!showDeleteConfirmation && onDelete ? (
        <SheetAction icon="undo" label="Delete payslip" hint="Permanently remove this import" onPress={onDelete} />
      ) : null}
    </BottomSheet>
  );
}