import { Text } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { BudgetStyles } from '../budgetStyles';

interface BudgetItemActionSheetProps {
  deleting?: boolean;
  deleteError?: string | null;
  onCancel: () => void;
  onDelete?: () => void;
  onEdit?: () => void;
  showDeleteConfirmation?: boolean;
  styles: BudgetStyles;
  title: string;
  visible: boolean;
}

export function BudgetItemActionSheet({ deleting = false, deleteError, onCancel, onDelete, onEdit, showDeleteConfirmation = false, styles, title, visible }: BudgetItemActionSheetProps) {
  return (
    <BottomSheet visible={visible} dismissible={!deleting} onClose={onCancel} eyebrow="Budget item"
      title={showDeleteConfirmation ? 'Remove ' + title + '?' : title}
      subtitle={showDeleteConfirmation ? 'This budget item will be removed permanently. This cannot be undone.' : 'Manage this budget item.'}
      footer={showDeleteConfirmation && onDelete ? (
        <ConfirmationActions busy={deleting} danger confirmLabel="Remove budget item" onCancel={onCancel} onConfirm={onDelete} />
      ) : <ActionButton label="Close" variant="secondary" onPress={onCancel} />}>
      {deleteError ? <Text style={styles.errorMessage}>{deleteError}</Text> : null}
      {!showDeleteConfirmation && onEdit ? <SheetAction icon="edit" label="Edit budget item" hint="Change amount, dates, target, category or rules" onPress={onEdit} /> : null}
      {!showDeleteConfirmation && onDelete ? <SheetAction icon="undo" label="Remove budget item" hint="Permanently remove this item" onPress={onDelete} /> : null}
    </BottomSheet>
  );
}