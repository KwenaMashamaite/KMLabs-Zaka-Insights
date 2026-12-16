import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';

type TransactionView = 'transactions' | 'categories' | 'overrides' | 'transfers';

const tabs: Array<{ value: TransactionView; label: string }> = [
  { value: 'transactions', label: 'Transactions' },
  { value: 'categories', label: 'Categories' },
  { value: 'overrides', label: 'Overrides' },
  { value: 'transfers', label: 'Transfers' },
];

export function TransactionTabs({ active, onChange }: { active: TransactionView; onChange: (value: TransactionView) => void }) {
  return <SegmentedTabs compact label="Transaction views" options={tabs} value={active} onChange={onChange} />;
}
