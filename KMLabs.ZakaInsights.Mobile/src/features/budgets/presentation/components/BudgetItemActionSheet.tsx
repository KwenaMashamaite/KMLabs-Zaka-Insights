import { Modal, Pressable, Text, View } from 'react-native';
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
  return <Modal animationType="fade" onRequestClose={onCancel} transparent visible={visible}><View style={styles.actionBackdrop}><View style={styles.actionPanel}><Text style={styles.actionPanelEyebrow}>BUDGET ITEM</Text><Text style={styles.actionPanelTitle}>{showDeleteConfirmation ? `Remove ${title}?` : title}</Text><Text style={styles.actionPanelCopy}>{showDeleteConfirmation ? 'This budget item will be removed permanently. This cannot be undone.' : 'Manage this budget item.'}</Text>{deleteError ? <Text style={styles.errorMessage}>{deleteError}</Text> : null}{!showDeleteConfirmation ? <Pressable onPress={onEdit} style={styles.actionItem}><View style={styles.actionItemIcon}><Text style={styles.actionItemIconText}>✎</Text></View><View style={styles.actionItemCopy}><Text style={styles.actionItemTitle}>Edit budget item</Text><Text style={styles.actionItemDescription}>Change amount, dates, target, category or rules</Text></View><Text style={styles.actionItemArrow}>›</Text></Pressable> : null}{!showDeleteConfirmation ? <Pressable onPress={onDelete} style={styles.actionItem}><View style={styles.actionItemIcon}><Text style={styles.actionItemIconText}>×</Text></View><View style={styles.actionItemCopy}><Text style={styles.actionItemTitle}>Remove budget item</Text><Text style={styles.actionItemDescription}>Permanently remove this item</Text></View><Text style={styles.actionItemArrow}>›</Text></Pressable> : null}<View style={styles.actionPanelButtons}><Pressable disabled={deleting} onPress={onCancel} style={styles.actionButton}><Text style={styles.actionButtonText}>{showDeleteConfirmation ? 'Cancel' : 'Close'}</Text></Pressable>{showDeleteConfirmation ? <Pressable disabled={deleting} onPress={onDelete} style={[styles.actionButton, styles.actionButtonDanger]}><Text style={styles.actionButtonDangerText}>{deleting ? 'Removing…' : 'Remove budget item'}</Text></Pressable> : null}</View></View></View></Modal>;
}
