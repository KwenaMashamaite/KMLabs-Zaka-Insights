import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { BudgetWorkspaceView } from '../../models/BudgetWorkspaceView';

interface BudgetWorkspaceTabsProps {
  active: BudgetWorkspaceView;
  onChange: (value: BudgetWorkspaceView) => void;
}

export function BudgetWorkspaceTabs({ active, onChange }: BudgetWorkspaceTabsProps) {
  return <SegmentedTabs label="Budget workspace" value={active} onChange={onChange} options={[
    { value: 'budgets', label: 'Budget items' }, { value: 'breakdown', label: 'Breakdown' },
  ]} />;
}
