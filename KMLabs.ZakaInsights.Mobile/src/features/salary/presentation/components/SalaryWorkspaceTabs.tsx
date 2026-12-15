import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';

interface SalaryWorkspaceTabsProps {
  active: 'history' | 'payslips';
  onChange: (value: 'history' | 'payslips') => void;
}

export function SalaryWorkspaceTabs({ active, onChange }: SalaryWorkspaceTabsProps) {
  return <SegmentedTabs label="Salary workspace" value={active} onChange={onChange}
    options={[{ value: 'payslips', label: 'Payslips' }, { value: 'history', label: 'Salary history' }]} />;
}
