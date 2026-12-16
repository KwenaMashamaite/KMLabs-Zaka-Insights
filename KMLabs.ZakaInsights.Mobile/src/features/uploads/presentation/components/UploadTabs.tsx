import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { UploadMode } from '../../models/UploadApiTypes';

interface UploadTabsProps {
  active: UploadMode;
  onChange: (mode: UploadMode) => void;
  disabled?: boolean;
}

export function UploadTabs({ active, onChange, disabled }: UploadTabsProps) {
  return <SegmentedTabs compact label="Upload type" value={active} onChange={onChange} options={[
    { value: 'statements', label: 'Statements', disabled },
    { value: 'transactions', label: 'Transactions', disabled },
    { value: 'payslips', label: 'Payslips', disabled },
    { value: 'benefits', label: 'Benefits', disabled },
  ]} />;
}
