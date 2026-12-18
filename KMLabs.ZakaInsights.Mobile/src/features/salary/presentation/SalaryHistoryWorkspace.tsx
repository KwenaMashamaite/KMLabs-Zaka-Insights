import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import type { ISalaryApiClient } from '../services/ISalaryApiClient';
import type { AnnualMetricFilter } from '../viewmodels/salaryAnnualPresentation';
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
  const [panel, setPanel] = useWorkspacePosition<HistoryPanel>('salaryHistory', 'overview');
  const [annualMetric, setAnnualMetric] = useWorkspacePosition<AnnualMetricFilter>('annualMetric', 'all');
  const workspaceTabs = <>
    <SalaryWorkspaceTabs active="history" onChange={(value) => {
      if (value === 'payslips') navigation.popTo('Payslips');
      if (value === 'benefits') navigation.popTo('Benefits');
    }} />
    <PanelTabs<HistoryPanel> label="Salary history panels" level="nested" value={panel} options={historyPanels} onChange={setPanel} />
  </>;

  if (panel === 'annual') {
    return <SalaryAnnualView client={client} filters={{ provider: filters.provider, metric: annualMetric }} workspaceTabs={workspaceTabs}
      onFiltersChange={({ provider, metric }) => {
        setAnnualMetric(metric);
        if (provider !== filters.provider) setFilters({ ...filters, provider });
      }} />;
  }

  return <SalaryHistoryView client={client} filters={filters} setFilters={setFilters}
    workspaceTabs={workspaceTabs} mode={panel === 'increase' ? 'increase' : 'history'} />;
}
