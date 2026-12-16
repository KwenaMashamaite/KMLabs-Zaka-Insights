import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SelectField } from '../../../shared/components/SelectField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import type { PayslipIdentity } from '../models/PayslipIdentity';
import { payslipRemovalKey } from '../viewmodels/payslipRemoval';
import { allSalaryProviders, formatCurrency, formatSalaryMonth } from '../viewmodels/salaryPayslipList';
import { useSalaryPayslipsViewModel } from '../viewmodels/useSalaryPayslipsViewModel';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryProviderSheet } from './components/SalaryProviderSheet';
import { SalaryWorkspaceTabs } from './components/SalaryWorkspaceTabs';

interface SalaryPayslipsViewProps {
  client: ISalaryApiClient;
  removedPayslips: ReadonlySet<string>;
  lastRemovedPayslip?: PayslipIdentity;
  onDismissRemoval: () => void;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'Payslips'>;
}

export function SalaryPayslipsView({ client, navigation, removedPayslips, lastRemovedPayslip, onDismissRemoval }: SalaryPayslipsViewProps) {
  const { colors } = useAppTheme();
  const model = useSalaryPayslipsViewModel(client);
  const [choosingProvider, setChoosingProvider] = useState(false);
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const filtered = model.search.trim() !== '' || model.selectedProvider !== allSalaryProviders;
  const hasPayslips = model.state.data?.some((record) => !removedPayslips.has(payslipRemovalKey(record))) ?? false;
  const visiblePaySlips = model.filteredPaySlips.filter((record) => !removedPayslips.has(payslipRemovalKey(record)));

  return (
    <Screen header={<ScreenHeader title="Salary" description="Browse imported payslips and follow changes in your pay."
        titleAction={<ActionButton label="Benefits" icon="wallet" variant="secondary" onPress={() => navigation.navigate('Benefits')} />} onBack={navigation.getParent() ? () => navigation.getParent()?.goBack() : undefined} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SalaryWorkspaceTabs active="payslips" onChange={(value) => { if (value === 'history') navigation.navigate('History'); }} />
        <SelectField label="Provider" value={model.selectedProvider === allSalaryProviders ? 'All providers' : model.selectedProvider}
          onPress={() => setChoosingProvider(true)} expanded={choosingProvider} disabled={!hasPayslips && !filtered} />
        <SearchField label="Search payslips" placeholder="Month, provider or line item" value={model.search} onChangeText={model.setSearch} />
        {lastRemovedPayslip ? <FeedbackNotice title="Payslip deleted" tone="success"
          message={lastRemovedPayslip.provider + ' · ' + formatSalaryMonth(lastRemovedPayslip.salaryMonth)}
          actionLabel="Dismiss" onAction={onDismissRemoval} /> : null}
        <LoadBoundary state={model.state} loadingLabel="Loading payslips" failureTitle="Couldn’t load payslips" empty={!hasPayslips}
          emptyTitle="No payslips yet" emptyMessage="Import a payslip from Uploads to see it here." onRetry={refresh}>
          {visiblePaySlips.length === 0 ? (
            <FeedbackNotice title="No payslips match" message="Try a different search or provider." tone="info" variant="panel"
              actionLabel="Clear filters" onAction={() => { model.setSearch(''); model.setSelectedProvider(allSalaryProviders); }} />
          ) : (
            <View style={styles.stack}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Imported payslips</Text>
              {visiblePaySlips.map((paySlip) => {
                const month = formatSalaryMonth(paySlip.salaryMonth);
                const amount = formatCurrency(paySlip.nettPay);
                return (
                  <Pressable key={`${paySlip.provider}:${paySlip.id}:${paySlip.salaryMonth}`} accessibilityRole="button"
                    accessibilityLabel={`${month}, ${paySlip.provider}, nett pay ${amount}`}
                    onPress={() => navigation.navigate('PayslipDetails', { paySlip })}
                    style={({ pressed }) => pressed ? { opacity: 0.72 } : undefined}>
                    <Panel style={styles.row}>
                      <ControlIcon name="receipt" color={colors.muted} />
                      <View style={styles.copy}>
                        <Text style={[typography.contentHeading, { color: colors.text }]}>{month}</Text>
                        <Text style={[typography.caption, { color: colors.muted }]}>{paySlip.provider}</Text>
                      </View>
                      <View style={styles.amount}>
                        <Text style={[typography.caption, { color: colors.muted }]}>Nett pay</Text>
                        <Text style={[typography.compactLabel, { color: colors.text }]}>{amount}</Text>
                      </View>
                      <ControlIcon name="chevron-right" color={colors.muted} size={16} />
                    </Panel>
                  </Pressable>
                );
              })}
            </View>
          )}
        </LoadBoundary>
      </View>
      {choosingProvider ? <SalaryProviderSheet label="Choose provider" providers={model.providers} selectedProvider={model.selectedProvider}
        onSelect={model.setSelectedProvider} onClose={() => setChoosingProvider(false)} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  copy: { flexGrow: 1, flexShrink: 1, flexBasis: 120 },
  amount: { flexShrink: 1, alignItems: 'flex-end' },
});
