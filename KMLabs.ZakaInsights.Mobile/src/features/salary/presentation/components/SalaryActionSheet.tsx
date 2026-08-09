import { Modal, Pressable, Text, View } from 'react-native';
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
  deleteError,
  deleting = false,
  onCancel,
  onDelete,
  onViewDocument,
  paySlipMonth,
  provider,
  showDeleteConfirmation = false,
  showViewDocument,
  styles,
  visible,
}: SalaryActionSheetProps) {
  return (
    <Modal animationType="fade" onRequestClose={onCancel} transparent visible={visible}>
      <View style={styles.actionBackdrop}>
        <View style={styles.actionPanel}>
          <Text style={styles.actionPanelEyebrow}>PAYSLIP</Text>
          <Text style={styles.actionPanelTitle}>{showDeleteConfirmation ? 'Delete payslip?' : paySlipMonth}</Text>
          <Text style={styles.actionPanelCopy}>
            {showDeleteConfirmation ? `${paySlipMonth} from ${provider} will be permanently deleted.` : provider}
          </Text>
          {deleteError ? <Text style={styles.errorMessage}>{deleteError}</Text> : null}
          {!showDeleteConfirmation && showViewDocument ? (
            <Pressable onPress={onViewDocument} style={styles.actionItem}>
              <View style={styles.actionItemIcon}><Text style={styles.actionItemIconText}>▣</Text></View>
              <View style={styles.actionItemCopy}><Text style={styles.actionItemTitle}>View document</Text><Text style={styles.actionItemDescription}>Open the stored payslip PDF</Text></View>
              <Text style={styles.actionItemArrow}>›</Text>
            </Pressable>
          ) : null}
          {!showDeleteConfirmation ? (
            <Pressable onPress={onDelete} style={styles.actionItem}>
              <View style={styles.actionItemIcon}><Text style={styles.actionItemIconText}>×</Text></View>
              <View style={styles.actionItemCopy}><Text style={styles.actionItemTitle}>Delete payslip</Text><Text style={styles.actionItemDescription}>Permanently remove this import</Text></View>
              <Text style={styles.actionItemArrow}>›</Text>
            </Pressable>
          ) : null}
          <View style={styles.actionPanelButtons}>
            <Pressable disabled={deleting} onPress={onCancel} style={styles.actionButton}><Text style={styles.actionButtonText}>Cancel</Text></Pressable>
            {showDeleteConfirmation ? <Pressable disabled={deleting} onPress={onDelete} style={[styles.actionButton, styles.actionButtonDanger]}><Text style={styles.actionButtonDangerText}>{deleting ? 'Deleting…' : 'Delete payslip'}</Text></Pressable> : null}
          </View>
        </View>
      </View>
    </Modal>
  );
}
