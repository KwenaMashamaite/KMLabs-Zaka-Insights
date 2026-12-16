import { PanelTabs } from '../../../../shared/components/PanelTabs';

interface SalaryWorkspaceTabsProps {
  active: 'history' | 'payslips';
  onChange: (value: 'history' | 'payslips') => void;
}

export function SalaryWorkspaceTabs({ active, onChange }: SalaryWorkspaceTabsProps) {
  return <PanelTabs label="Salary workspace" value={active} onChange={onChange}
    options={[{ value: 'payslips', label: 'Payslips' }, { value: 'history', label: 'Salary history' }]} />;
}
