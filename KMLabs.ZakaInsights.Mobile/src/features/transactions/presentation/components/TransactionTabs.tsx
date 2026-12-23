import { useNavigation } from '@react-navigation/native';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { createContext, useContext, useRef, type ReactNode } from 'react';
import type { NavigationTabOption } from 'kmlabs.components.reactnative';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import type { TransactionFilterState } from '../../models/TransactionFilterState';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';

type TransactionView = 'transactions' | 'categories' | 'transfers' | 'names';

const tabs: NavigationTabOption<TransactionView>[] = [
  { value: 'transactions', label: 'Ledger' },
  { value: 'categories', label: 'Categories' },
  { value: 'transfers', label: 'Transfers' },
  { value: 'names', label: 'Names', panel: {
    tone: 'info',
    message: 'When you rename a transaction, the name you choose appears here above the original description from your bank statement.',
  } },
];

const CategoryScrollContext = createContext<{ current: number } | undefined>(undefined);
const LedgerFilterContext = createContext<{ current: TransactionFilterState | undefined } | null>(null);

export function TransactionTabsProvider({ children }: { children: ReactNode }) {
  const ledgerFilter = useRef<TransactionFilterState | undefined>(undefined);
  const categoryScroll = useRef(0);
  return <LedgerFilterContext.Provider value={ledgerFilter}>
    <CategoryScrollContext.Provider value={categoryScroll}>{children}</CategoryScrollContext.Provider>
  </LedgerFilterContext.Provider>;
}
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

type CategoryView = (typeof categorySubpanels)[number]['value'];

export function CategoryViewTabs({ value, onChange }: { value: CategoryView; onChange: (value: CategoryView) => void }) {
  const position = useContext(CategoryScrollContext);
  return <PanelTabs level="nested" label="Category views" options={categorySubpanels} value={value} onChange={onChange}
    scrollPosition={position} />;
}

export function TransactionTabs({ active, ledgerFilter }: { active: TransactionView; ledgerFilter?: TransactionFilterState }) {
  const navigation = useNavigation<NativeStackNavigationProp<TransactionStackParamList>>();
  const lastLedgerFilter = useContext(LedgerFilterContext);

  function change(value: TransactionView) {
    if (value === active) return;
    if (active === 'transactions' && lastLedgerFilter) lastLedgerFilter.current = ledgerFilter;
    switch (value) {
      case 'transactions':
        navigation.replace('Ledger', lastLedgerFilter?.current ? { filter: lastLedgerFilter.current } : undefined);
        break;
      case 'categories':
        navigation.replace('DerivedCategories');
        break;
      case 'transfers':
        navigation.replace('TransferRules');
        break;
      case 'names':
        navigation.replace('TransactionNames');
        break;
    }
  }

  return <PanelTabs label="Transaction views" options={tabs} value={active} onChange={change} />;
}
