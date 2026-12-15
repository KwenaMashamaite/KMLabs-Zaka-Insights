import { Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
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
  return (
    <ConfirmationSheet visible={visible} title={title} eyebrow={eyebrow} subtitle={copy}
      busy={busy} danger={danger} confirmLabel={confirmLabel ?? title} onCancel={onCancel} onConfirm={onConfirm}>
      {summary ? (
        <View style={styles.periodSummary}>
          {summary.map((item) => (
            <View key={item.label} style={{ flexGrow: 1, flexShrink: 1, minWidth: 100, gap: 3 }}>
              <Text style={styles.periodSummaryLabel}>{item.label}</Text>
              <Text style={styles.periodSummaryValue}>{item.value}</Text>
            </View>
          ))}
        </View>
      ) : null}
    </ConfirmationSheet>
  );
}