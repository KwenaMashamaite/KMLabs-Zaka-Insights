import { PanelTabs } from '../../../../shared/components/PanelTabs';

type SalaryPanel = 'payslips' | 'history' | 'benefits';

interface SalaryWorkspaceTabsProps {
  active: SalaryPanel;
  onChange: (value: SalaryPanel) => void;
}

export function SalaryWorkspaceTabs({ active, onChange }: SalaryWorkspaceTabsProps) {
  return <PanelTabs label="Salary workspace" value={active} onChange={onChange}
    options={[{ value: 'payslips', label: 'Payslips' }, { value: 'history', label: 'Salary history' }, { value: 'benefits', label: 'Benefits' }]} />;
}
