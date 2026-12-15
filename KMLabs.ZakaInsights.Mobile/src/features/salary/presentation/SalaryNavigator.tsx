import { useReducedMotion } from '../../../shared/motion/useReducedMotion';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { useMemo, useState } from 'react';
import { AuthSession } from '../../auth/models/AuthSession';
import { createAuthenticatedApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
import { initialSalaryHistoryFilters } from '../viewmodels/salaryHistorySeries';
import { SalaryApiClient } from '../services/SalaryApiClient';
import { SalaryDocumentView } from './SalaryDocumentView';
import { SalaryHistoryView } from './SalaryHistoryView';
import { SalaryPayslipDetailsView } from './SalaryPayslipDetailsView';
import { SalaryPayslipsView } from './SalaryPayslipsView';
import { SalaryStackParamList } from './SalaryNavigation';

const Stack = createNativeStackNavigator<SalaryStackParamList>();

interface SalaryNavigatorProps {
  session: AuthSession;
}

export function SalaryNavigator({ session }: SalaryNavigatorProps) {
  const [historyFilters, setHistoryFilters] = useState(initialSalaryHistoryFilters);
  const reducedMotion = useReducedMotion();
  const client = useMemo(
    () => new SalaryApiClient(createAuthenticatedApiHttpClient(session.accessToken)),
    [session.accessToken],
  );

  return (
    <Stack.Navigator initialRouteName="Payslips" screenOptions={{ animation: reducedMotion ? 'none' : 'slide_from_right', headerShown: false }}>
      <Stack.Screen name="Payslips">{({ navigation }) => <SalaryPayslipsView client={client} navigation={navigation} />}</Stack.Screen>
      <Stack.Screen name="History">{({ navigation }) => <SalaryHistoryView client={client} navigation={navigation} filters={historyFilters} setFilters={setHistoryFilters} />}</Stack.Screen>
      <Stack.Screen name="PayslipDetails">{({ navigation, route }) => <SalaryPayslipDetailsView client={client} navigation={navigation} paySlip={route.params.paySlip} />}</Stack.Screen>
      <Stack.Screen name="PayslipDocument">{({ navigation, route }) => <SalaryDocumentView client={client} navigation={navigation} paySlip={route.params.paySlip} session={session} />}</Stack.Screen>
    </Stack.Navigator>
  );
}
