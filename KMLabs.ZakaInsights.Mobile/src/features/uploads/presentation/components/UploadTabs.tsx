import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { spacing } from '../../../../theme/layoutTokens';
import { UploadMode } from '../../models/UploadApiTypes';

interface UploadTabsProps {
  active: UploadMode;
  onChange: (mode: UploadMode) => void;
}

const tabs: Array<{ value: UploadMode; label: string }> = [
  { value: 'statements', label: 'Statements' },
  { value: 'transactions', label: 'Transactions' },
  { value: 'payslips', label: 'Payslips' },
];

export function UploadTabs({ active, onChange }: UploadTabsProps) {
  return (
    <SegmentedTabs
      label="Upload type"
      options={tabs}
      value={active}
      onChange={onChange}
      style={{ marginHorizontal: spacing.screen, marginBottom: spacing.md }}
    />
  );
}
