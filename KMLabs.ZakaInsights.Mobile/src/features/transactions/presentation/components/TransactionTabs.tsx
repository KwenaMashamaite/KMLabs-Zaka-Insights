import { PanelTabs } from '../../../../shared/components/PanelTabs';

type TransactionView = 'transactions' | 'categories' | 'transfers';

const tabs: Array<{ value: TransactionView; label: string }> = [
  { value: 'transactions', label: 'Ledger' },
  { value: 'categories', label: 'Categories' },
  { value: 'transfers', label: 'Transfers' },
];

export const categoryWorkspaceTabs = [{ value: 'ledger', label: 'Ledger' }, { value: 'categories', label: 'Categories' }] as const;
export const categorySubpanels = [
  { value: 'derived', label: 'Transaction categories' },
  { value: 'managed', label: 'Category groups' },
  { value: 'importRules', label: 'Import rules' },
] as const;

export function TransactionTabs({ active, onChange }: { active: TransactionView; onChange: (value: TransactionView) => void }) {
  return <PanelTabs label="Transaction views" options={tabs} value={active} onChange={onChange} />;
}
