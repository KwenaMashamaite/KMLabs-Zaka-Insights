import type { NavigationTabOption } from 'kmlabs.components.reactnative';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { UploadMode } from '../../models/UploadApiTypes';

interface UploadTabsProps {
  active: UploadMode;
  onChange: (mode: UploadMode) => void;
  disabled?: boolean;
  panel?: NavigationTabOption<UploadMode>['panel'];
}

export function UploadTabs({ active, onChange, disabled, panel }: UploadTabsProps) {
  return <PanelTabs label="Upload type" value={active} onChange={onChange} options={[
    { value: 'statements', label: 'Statements', disabled, panel: active === 'statements' ? panel : undefined },
    { value: 'transactions', label: 'Transactions', disabled, panel: active === 'transactions' ? panel : undefined },
    { value: 'payslips', label: 'Payslips', disabled, panel: active === 'payslips' ? panel : undefined },
    { value: 'carFinance', label: 'Car finance', disabled, panel: active === 'carFinance' ? panel : undefined },
    { value: 'benefits', label: 'Benefits', disabled, panel: active === 'benefits' ? panel : undefined },
  ]} />;
}
