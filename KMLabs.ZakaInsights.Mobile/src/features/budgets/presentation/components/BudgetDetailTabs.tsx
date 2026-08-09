import { Pressable, Text, View } from 'react-native';
import { BudgetDetailView } from '../../models/BudgetDetailView';
import { BudgetStyles } from '../budgetStyles';

interface BudgetDetailTabsProps {
  active: BudgetDetailView;
  onChange: (value: BudgetDetailView) => void;
  styles: BudgetStyles;
}

export function BudgetDetailTabs({ active, onChange, styles }: BudgetDetailTabsProps) {
  return <View style={styles.detailTabs}>{(['transactions', 'daily', 'breakdown'] as BudgetDetailView[]).map((value) => <Pressable key={value} onPress={() => onChange(value)} style={[styles.detailTab, active === value && styles.detailTabActive]}><Text style={[styles.detailTabText, active === value && styles.detailTabTextActive]}>{value === 'transactions' ? 'Transactions' : value === 'daily' ? 'Daily spend' : 'Breakdown'}</Text></Pressable>)}</View>;
}
