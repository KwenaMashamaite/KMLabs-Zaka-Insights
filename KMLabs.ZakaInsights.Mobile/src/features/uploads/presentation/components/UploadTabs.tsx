import { Pressable, Text, View } from 'react-native';
import { UploadMode } from '../../models/UploadApiTypes';
import { UploadStyles } from '../uploadStyles';

interface UploadTabsProps {
  active: UploadMode;
  onChange: (mode: UploadMode) => void;
  styles: UploadStyles;
}

const tabs: Array<{ mode: UploadMode; label: string }> = [
  { mode: 'statements', label: 'Statements' },
  { mode: 'transactions', label: 'Transactions' },
  { mode: 'payslips', label: 'Payslips' },
];

export function UploadTabs({ active, onChange, styles }: UploadTabsProps) {
  return <View accessibilityLabel="Upload type" style={styles.tabs}>{tabs.map((tab) => <Pressable accessibilityRole="tab" accessibilityState={{ selected: active === tab.mode }} key={tab.mode} onPress={() => onChange(tab.mode)} style={[styles.tab, active === tab.mode && styles.tabActive]}><Text style={[styles.tabText, active === tab.mode && styles.tabTextActive]}>{tab.label}</Text></Pressable>)}</View>;
}
