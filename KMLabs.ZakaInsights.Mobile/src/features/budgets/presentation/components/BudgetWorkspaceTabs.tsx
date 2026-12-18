import Svg, { Path } from 'react-native-svg';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { BudgetWorkspaceView } from '../../models/BudgetWorkspaceView';

interface BudgetWorkspaceTabsProps {
  active: BudgetWorkspaceView;
  onChange: (value: BudgetWorkspaceView) => void;
}

function renderHealthIcon(color: string, size: number) {
  return <Svg width={size} height={size} viewBox="0 0 24 24" accessible={false}>
    <Path d="M1 12h5l3-8 4 16 3-11 3 3h4" fill="none" stroke={color} strokeWidth={2} strokeLinejoin="round" strokeLinecap="round" />
  </Svg>;
}

export function BudgetWorkspaceTabs({ active, onChange }: BudgetWorkspaceTabsProps) {
  return <PanelTabs label="Budget workspace" value={active} onChange={onChange} options={[
    { value: 'budgets', label: 'Budget items' }, { value: 'breakdown', label: 'Breakdown' },
    { value: 'health', label: 'Health', renderIcon: renderHealthIcon },
  ]} />;
}
