import { Modal, Pressable, ScrollView, Text, View } from 'react-native';
import { Budget } from '../../models/Budget';
import { formatMonth } from '../../viewmodels/budgetFormatting';
import { getBudgetKey } from '../../viewmodels/useBudgetsOverviewViewModel';
import { BudgetStyles } from '../budgetStyles';

interface BudgetPeriodSheetProps {
  budgets: Budget[];
  onAdd?: () => void;
  onClose: () => void;
  onSelect: (value: string) => void;
  selected: string;
  styles: BudgetStyles;
  visible: boolean;
}

export function BudgetPeriodSheet({ budgets, onAdd, onClose, onSelect, selected, styles, visible }: BudgetPeriodSheetProps) {
  return <Modal animationType="slide" onRequestClose={onClose} transparent visible={visible}><View style={styles.sheetBackdrop}><View style={styles.sheet}><View style={styles.sheetHandle} /><Text style={styles.sheetEyebrow}>BUDGET PERIOD</Text><Text style={styles.sheetTitle}>Choose budget month</Text><ScrollView style={styles.sheetScroll}>{budgets.map((budget) => { const key = getBudgetKey(budget); return <Pressable key={key} onPress={() => { onSelect(key); onClose(); }} style={[styles.option, selected === key && styles.optionActive]}><View style={{ flex: 1, gap: 3 }}><Text style={styles.optionText}>{formatMonth(budget.month)}</Text><Text style={styles.optionMeta}>{budget.isFinalized ? 'Finalized budget' : `${budget.budgetItemCount} budget items`}</Text></View>{selected === key ? <Text style={styles.optionCheck}>✓</Text> : null}</Pressable>; })}</ScrollView><View style={styles.sheetActions}><Pressable onPress={onClose} style={[styles.actionButton, styles.formButtonSecondary]}><Text style={styles.actionButtonText}>Cancel</Text></Pressable>{onAdd ? <Pressable onPress={onAdd} style={[styles.actionButton, styles.formButtonPrimary]}><Text style={styles.formButtonText}>Add budget period</Text></Pressable> : null}</View></View></View></Modal>;
}
