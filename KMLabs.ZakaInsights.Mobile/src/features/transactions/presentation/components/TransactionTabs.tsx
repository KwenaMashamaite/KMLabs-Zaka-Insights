import { Pressable, Text, View } from 'react-native';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { TransactionStyles } from '../transactionStyles';

interface TransactionTabsProps {
  styles: TransactionStyles;
  sharedControls?: boolean;
  active: 'transactions' | 'categories' | 'overrides' | 'transfers';
  onChange: (value: 'transactions' | 'categories' | 'overrides' | 'transfers') => void;
}

export function TransactionTabs({ styles, active, onChange, sharedControls = false }: TransactionTabsProps) {
  const tabs = [
    { key: 'transactions' as const, label: 'Transactions' },
    { key: 'categories' as const, label: 'Categories' },
    { key: 'overrides' as const, label: 'Overrides' },
    { key: 'transfers' as const, label: 'Transfers' },
  ];

  if (sharedControls) {
    return <SegmentedTabs compact label="Transaction views" options={tabs.map((tab) => ({ value: tab.key, label: tab.label }))} value={active} onChange={onChange} />;
  }

  return <View style={styles.tabRow}>{tabs.map((tab) => <Pressable key={tab.key} onPress={() => onChange(tab.key)} style={[styles.tab, active === tab.key && styles.tabActive]}><Text style={[styles.tabText, active === tab.key && styles.tabTextActive]}>{tab.label}</Text></Pressable>)}</View>;
}
