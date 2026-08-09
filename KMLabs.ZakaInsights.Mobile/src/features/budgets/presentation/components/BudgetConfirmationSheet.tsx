import { Modal, Pressable, Text, View } from 'react-native';
import { BudgetStyles } from '../budgetStyles';

interface BudgetConfirmationSheetProps {
  busy?: boolean;
  confirmLabel?: string;
  copy: string;
  eyebrow: string;
  onCancel: () => void;
  onConfirm: () => void;
  summary?: Array<{ label: string; value: string }>;
  title: string;
  styles: BudgetStyles;
  visible: boolean;
  danger?: boolean;
}

export function BudgetConfirmationSheet({ busy = false, confirmLabel, copy, danger = false, eyebrow, onCancel, onConfirm, summary, title, styles, visible }: BudgetConfirmationSheetProps) {
  return <Modal animationType="fade" onRequestClose={onCancel} transparent visible={visible}><View style={styles.actionBackdrop}><View style={styles.actionPanel}><Text style={styles.actionPanelEyebrow}>{eyebrow}</Text><Text style={styles.actionPanelTitle}>{title}</Text><Text style={styles.actionPanelCopy}>{copy}</Text>{summary ? <View style={styles.periodSummary}>{summary.map((item) => <View key={item.label} style={{ flex: 1, gap: 3 }}><Text style={styles.periodSummaryLabel}>{item.label}</Text><Text style={styles.periodSummaryValue}>{item.value}</Text></View>)}</View> : null}<View style={styles.actionPanelButtons}><Pressable disabled={busy} onPress={onCancel} style={styles.actionButton}><Text style={styles.actionButtonText}>Cancel</Text></Pressable><Pressable disabled={busy} onPress={onConfirm} style={[styles.actionButton, danger ? styles.actionButtonDanger : { backgroundColor: '#d8ff00', borderColor: '#d8ff00' }]}><Text style={danger ? styles.actionButtonDangerText : { color: '#101010', fontSize: 12, fontWeight: '900' }}>{busy ? 'Working…' : confirmLabel ?? title}</Text></Pressable></View></View></View></Modal>;
}
