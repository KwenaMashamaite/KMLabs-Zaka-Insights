import { Pressable, Text, View } from 'react-native';
import { SalaryStyles } from '../salaryStyles';

interface SalaryWorkspaceTabsProps {
  active: 'history' | 'payslips';
  onChange: (value: 'history' | 'payslips') => void;
  styles: SalaryStyles;
}

export function SalaryWorkspaceTabs({ active, onChange, styles }: SalaryWorkspaceTabsProps) {
  return (
    <View accessibilityLabel="Salary workspace" style={styles.workspaceTabs}>
      <Pressable onPress={() => onChange('payslips')} style={[styles.workspaceTab, active === 'payslips' && styles.workspaceTabActive]}>
        <Text style={[styles.workspaceTabText, active === 'payslips' && styles.workspaceTabTextActive]}>Payslips</Text>
      </Pressable>
      <Pressable onPress={() => onChange('history')} style={[styles.workspaceTab, active === 'history' && styles.workspaceTabActive]}>
        <Text style={[styles.workspaceTabText, active === 'history' && styles.workspaceTabTextActive]}>Salary history</Text>
      </Pressable>
    </View>
  );
}
