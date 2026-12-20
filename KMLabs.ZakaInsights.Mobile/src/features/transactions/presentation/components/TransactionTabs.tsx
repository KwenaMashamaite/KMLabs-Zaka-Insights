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
  { value: 'managed', label: 'Category groups', panel: {
    tone: 'info',
    message: 'Create category groups with rules to organise related transactions and track their combined spending.',
  } },
  { value: 'importRules', label: 'Import rules', panel: {
    tone: 'info',
    message: 'Import rules are created when you change a transaction’s category, enable Future imports and save. On future imports, matching transactions use your chosen category instead of the bank’s.',
  } },
] as const;

export function TransactionTabs({ active, onChange }: { active: TransactionView; onChange: (value: TransactionView) => void }) {
  return <PanelTabs label="Transaction views" options={tabs} value={active} onChange={onChange} />;
}
