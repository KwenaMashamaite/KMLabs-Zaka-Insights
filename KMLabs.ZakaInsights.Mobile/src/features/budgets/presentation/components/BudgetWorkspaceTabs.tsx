import { Pressable, Text, View } from 'react-native';
import { BudgetWorkspaceView } from '../../models/BudgetWorkspaceView';
import { BudgetStyles } from '../budgetStyles';

interface BudgetWorkspaceTabsProps {
  active: BudgetWorkspaceView;
  onChange: (value: BudgetWorkspaceView) => void;
  styles: BudgetStyles;
}

export function BudgetWorkspaceTabs({ active, onChange, styles }: BudgetWorkspaceTabsProps) {
  return <View style={styles.detailTabs}>{(['budgets', 'breakdown'] as BudgetWorkspaceView[]).map((value) => <Pressable key={value} onPress={() => onChange(value)} style={[styles.detailTab, active === value && styles.detailTabActive]}><Text style={[styles.detailTabText, active === value && styles.detailTabTextActive]}>{value === 'budgets' ? 'Budgets' : 'Breakdown'}</Text></Pressable>)}</View>;
}
