import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetAction } from '../../../../shared/components/SheetAction';

interface BudgetItemActionSheetProps {
  onCancel: () => void;
  onDelete: () => void;
  onEdit: () => void;
  title: string;
  visible: boolean;
}

export function BudgetItemActionSheet({ onCancel, onDelete, onEdit, title, visible }: BudgetItemActionSheetProps) {
  return (
    <BottomSheet visible={visible} onClose={onCancel} title="Budget item actions" subtitle={title}
      footer={<ActionButton label="Done" variant="secondary" onPress={onCancel} />}>
      <SheetAction icon="edit" label="Edit budget item" hint="Change amount, dates, target, category or rules" onPress={onEdit} />
      <SheetAction icon="close" label="Remove budget item" hint="Permanently remove this item" onPress={onDelete} />
    </BottomSheet>
  );
}
