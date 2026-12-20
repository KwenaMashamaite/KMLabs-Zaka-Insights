import type { ReactNode } from 'react';
import { Text, View } from 'react-native';
import { StateText } from '../../../../shared/feedback/StateText';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { BudgetStyles } from '../budgetStyles';

interface BudgetConfirmationSheetProps {
  busy?: boolean;
  error?: string | null;
  pendingTitle?: string;
  children?: ReactNode;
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

export function BudgetConfirmationSheet({ busy = false, confirmLabel, copy, danger = false, error, pendingTitle, children, eyebrow, onCancel, onConfirm, summary, title, styles, visible }: BudgetConfirmationSheetProps) {
  return (
    <ConfirmationSheet visible={visible} title={title} eyebrow={eyebrow}
      busy={busy} danger={danger} confirmLabel={confirmLabel ?? title} onCancel={onCancel} onConfirm={onConfirm}>
      <FeedbackNotice title="This change can’t be undone" message={copy} tone="warning" compact />
      {children}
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
      {busy ? <StateText live>{pendingTitle ?? "Saving changes…"}</StateText> : null}
      {error ? <FeedbackNotice title={error} compact /> : null}
    </ConfirmationSheet>
  );
}