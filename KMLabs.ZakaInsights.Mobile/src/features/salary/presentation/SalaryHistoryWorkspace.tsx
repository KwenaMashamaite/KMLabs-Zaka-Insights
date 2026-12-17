import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import type { ISalaryApiClient } from '../services/ISalaryApiClient';
import type { SalaryHistoryFilters } from '../viewmodels/salaryHistorySeries';
import { SalaryAnnualView } from './SalaryAnnualView';
import { SalaryHistoryView } from './SalaryHistoryView';
import type { SalaryStackParamList } from './SalaryNavigation';
import { SalaryWorkspaceTabs } from './components/SalaryWorkspaceTabs';

type HistoryPanel = 'overview' | 'increase' | 'annual';
const historyPanels = [
  { value: 'overview', label: 'Overview' },
  { value: 'increase', label: 'Salary increase' },
  { value: 'annual', label: 'Annual salary' },
] as const;

interface SalaryHistoryWorkspaceProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'History'>;
  filters: SalaryHistoryFilters;
  setFilters: (filters: SalaryHistoryFilters) => void;
}

export function SalaryHistoryWorkspace({ client, navigation, filters, setFilters }: SalaryHistoryWorkspaceProps) {
  const [panel, setPanel] = useState<HistoryPanel>('overview');
  const workspaceTabs = <>
    <SalaryWorkspaceTabs active="history" onChange={(value) => {
      if (value === 'payslips') navigation.popTo('Payslips');
      if (value === 'benefits') navigation.popTo('Benefits');
    }} />
    <PanelTabs<HistoryPanel> label="Salary history panels" level="nested" value={panel} options={historyPanels} onChange={setPanel} />
  </>;

  if (panel === 'annual') {
    return <SalaryAnnualView client={client} provider={filters.provider} onBack={navigation.goBack} workspaceTabs={workspaceTabs}
      onProviderChange={(provider) => setFilters({ ...filters, provider })} />;
  }

  return <SalaryHistoryView client={client} filters={filters} setFilters={setFilters} onBack={navigation.goBack}
    workspaceTabs={workspaceTabs} mode={panel === 'increase' ? 'increase' : 'history'} />;
}
