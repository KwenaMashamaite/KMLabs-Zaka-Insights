import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { BudgetDetailView } from '../../models/BudgetDetailView';

interface BudgetDetailTabsProps {
  active: BudgetDetailView;
  onChange: (value: BudgetDetailView) => void;
}

export function BudgetDetailTabs({ active, onChange }: BudgetDetailTabsProps) {
  return <PanelTabs label="Budget item view" level="nested" value={active} onChange={onChange} options={[
    { value: 'transactions', label: 'Transactions' },
    { value: 'daily', label: 'Daily spend' },
    { value: 'breakdown', label: 'Breakdown' },
  ]} />;
}
