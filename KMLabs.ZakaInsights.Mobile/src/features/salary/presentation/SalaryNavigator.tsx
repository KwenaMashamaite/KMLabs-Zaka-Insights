import { PetrolStatementPdfView } from '../../benefits/presentation/PetrolStatementPdfView';
import { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { pageTransitionOptions } from '../../../shared/motion/pageTransitionOptions';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useCallback, useMemo, useState } from 'react';
import { AuthSession } from '../../auth/models/AuthSession';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import type { PayslipIdentity } from '../models/PayslipIdentity';
import { payslipRemovalKey } from '../viewmodels/payslipRemoval';
import { initialSalaryHistoryFilters } from '../viewmodels/salaryHistorySeries';
import { PetrolStatementView } from '../../benefits/presentation/PetrolStatementView';
import { BenefitsView } from '../../benefits/presentation/BenefitsView';
import { BenefitsApiClient } from '../../benefits/services/BenefitsApiClient';
import { allBenefitProviders } from '../../benefits/viewmodels/petrolCardStatements';
import { UploadsApiClient } from '../../uploads/services/UploadsApiClient';
import { SalaryApiClient } from '../services/SalaryApiClient';
import { SalaryAnnualView } from './SalaryAnnualView';
import { SalaryDocumentView } from './SalaryDocumentView';
import { SalaryHistoryView } from './SalaryHistoryView';
import { SalaryPayslipDetailsView } from './SalaryPayslipDetailsView';
import { SalaryPayslipsView } from './SalaryPayslipsView';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryWorkspaceTabs } from './components/SalaryWorkspaceTabs';

const Stack = createNativeStackNavigator<SalaryStackParamList>();

interface SalaryNavigatorProps {
  session: AuthSession;
}

export function SalaryNavigator({ session }: SalaryNavigatorProps) {
  const [historyFilters, setHistoryFilters] = useState(initialSalaryHistoryFilters);
  const [benefitProvider, setBenefitProvider] = useState(allBenefitProviders);
  const [benefitSearch, setBenefitSearch] = useState('');
  const [removedPayslips, setRemovedPayslips] = useState<ReadonlySet<string>>(() => new Set());
  const [lastRemovedPayslip, setLastRemovedPayslip] = useState<PayslipIdentity>();
  const confirmRemoval = useCallback((identity: PayslipIdentity) => {
    setRemovedPayslips((current) => new Set([...current, payslipRemovalKey(identity)]));
    setLastRemovedPayslip(identity);
  }, []);
  const reducedMotion = useReducedMotion();
  const { client, passwordClient, benefitsClient, pdfClient } = useMemo(() => {
    const httpClient = createAuthenticatedApiHttpClient(session.accessToken);
    return { client: new SalaryApiClient(httpClient), passwordClient: new UploadsApiClient(httpClient), benefitsClient: new BenefitsApiClient(httpClient), pdfClient: new DocumentPdfClient(httpClient) };
  }, [session.accessToken]);

  return (
    <Stack.Navigator initialRouteName="Payslips" screenOptions={pageTransitionOptions(reducedMotion)}>
      <Stack.Screen name="Payslips">{({ navigation }) => <SalaryPayslipsView client={client} navigation={navigation}
        removedPayslips={removedPayslips} lastRemovedPayslip={lastRemovedPayslip} onDismissRemoval={() => setLastRemovedPayslip(undefined)} />}</Stack.Screen>
      <Stack.Screen name="Benefits">{({ navigation }) => <BenefitsView client={benefitsClient} provider={benefitProvider}
        search={benefitSearch} onProviderChange={setBenefitProvider} onSearchChange={setBenefitSearch} onBack={navigation.goBack}
        workspaceTabs={<SalaryWorkspaceTabs active="benefits" onChange={(value) => {
          if (value === 'payslips') navigation.popTo('Payslips');
          if (value === 'history') navigation.popTo('History');
        }} />}
        onOpen={(identity) => navigation.navigate('PetrolStatement', identity)} />}</Stack.Screen>
      <Stack.Screen name="PetrolStatement">{({ navigation, route }) => <PetrolStatementView client={benefitsClient}
        identity={route.params} onBack={navigation.goBack} onPdf={(identity) => navigation.navigate('PetrolStatementPdf', identity)} />}</Stack.Screen>
      <Stack.Screen name="PetrolStatementPdf">{({ navigation, route }) => <PetrolStatementPdfView client={benefitsClient} pdf={pdfClient}
        passwordClient={passwordClient} identity={route.params} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="History">{({ navigation }) => <SalaryHistoryView client={client} navigation={navigation} filters={historyFilters} setFilters={setHistoryFilters} />}</Stack.Screen>
      <Stack.Screen name="Increase">{({ navigation }) => <SalaryHistoryView client={client} navigation={navigation}
        filters={historyFilters} setFilters={setHistoryFilters} mode="increase" />}</Stack.Screen>
      <Stack.Screen name="Annual">{({ navigation }) => <SalaryAnnualView client={client} provider={historyFilters.provider}
        onProviderChange={(provider) => setHistoryFilters((previous) => ({ ...previous, provider }))} onBack={navigation.goBack} />}</Stack.Screen>
      <Stack.Screen name="PayslipDetails">{({ navigation, route }) => <SalaryPayslipDetailsView client={client} navigation={navigation}
        paySlip={route.params.paySlip} onDeleted={confirmRemoval} />}</Stack.Screen>
      <Stack.Screen name="PayslipDocument">{({ navigation, route }) => <SalaryDocumentView client={client} navigation={navigation} paySlip={route.params.paySlip} passwordClient={passwordClient} />}</Stack.Screen>
    </Stack.Navigator>
  );
}
