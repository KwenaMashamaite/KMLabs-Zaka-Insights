import { EmptyState } from '../../../shared/feedback/EmptyState';
import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Keyboard, StyleSheet, useWindowDimensions, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { spacing } from '../../../theme/layoutTokens';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import type { PayslipIdentity } from '../models/PayslipIdentity';
import { payslipRemovalKey } from '../viewmodels/payslipRemoval';
import { allSalaryProviders, formatSalaryMonth } from '../viewmodels/salaryPayslipList';
import { useSalaryPayslipsViewModel } from '../viewmodels/useSalaryPayslipsViewModel';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryPayslipYearList } from './components/SalaryPayslipYearList';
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
  const { fontScale, width } = useWindowDimensions();
  const stackToolbar = fontScale > 1.25 || width < 340;
  const model = useSalaryPayslipsViewModel(client);
  const [choosingProvider, setChoosingProvider] = useState(false);
  const refresh = () => { void model.state.refresh(); };
  const refreshControl = useLoadRefreshControl(model.state.activity, refresh);
  const searchKey = model.search.trim().toLowerCase();
  const filtered = searchKey !== '' || model.selectedProvider !== allSalaryProviders;
  const providerLabel = model.selectedProvider === allSalaryProviders ? 'All providers' : model.selectedProvider;
  const hasPayslips = model.state.data?.some((record) => !removedPayslips.has(payslipRemovalKey(record))) ?? false;
  const visiblePaySlips = model.filteredPaySlips.filter((record) => !removedPayslips.has(payslipRemovalKey(record)));

  return (
    <Screen header={<ScreenHeader title="Salary" description="Browse payslips and follow changes in your pay." />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SalaryWorkspaceTabs active="payslips" onChange={(value) => {
          if (value === 'history') navigation.navigate('History');
          if (value === 'benefits') navigation.navigate('Benefits');
        }} />
        <View style={[styles.toolbar, stackToolbar && styles.toolbarStack]}>
          <View style={stackToolbar ? undefined : styles.search}>
            <SearchField accessibilityLabel="Search payslips" placeholder="Search payslips"
              value={model.search} onChangeText={model.setSearch} />
          </View>
          <View style={stackToolbar ? undefined : styles.provider}>
            <ActionButton label={providerLabel} accessibilityLabel={`Choose provider, ${providerLabel}`}
              variant="secondary" icon="filter" trailingIcon="chevron-down" style={styles.providerButton}
              disabled={!hasPayslips && !filtered} onPress={() => { Keyboard.dismiss(); setChoosingProvider(true); }} />
          </View>
        </View>
        {lastRemovedPayslip ? <FeedbackNotice title="Payslip deleted" tone="success"
          message={lastRemovedPayslip.provider + ' · ' + formatSalaryMonth(lastRemovedPayslip.salaryMonth)}
          actionLabel="Dismiss" onAction={onDismissRemoval} /> : null}
        <LoadBoundary state={model.state} loadingLabel="Loading payslips" failureTitle="Couldn’t load payslips" empty={!hasPayslips}
          emptyTitle="No payslips yet" emptyMessage="Import a payslip from Uploads to see it here." onRetry={refresh}>
          {visiblePaySlips.length === 0 ? (
            <EmptyState icon="search" title="No payslips match" message="Try a different search or provider."
              actionLabel="Clear filters" onAction={() => { model.setSearch(''); model.setSelectedProvider(allSalaryProviders); }} />
          ) : (
            <SalaryPayslipYearList key={JSON.stringify([model.selectedProvider, searchKey])} paySlips={visiblePaySlips}
              filtered={filtered} onOpen={(paySlip) => navigation.navigate('PayslipDetails', { paySlip })} />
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
  toolbar: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'stretch', gap: spacing.sm },
  toolbarStack: { flexDirection: 'column' },
  search: { flexGrow: 3, flexShrink: 1, minWidth: 140, flexBasis: 140 },
  provider: { flexGrow: 1, flexShrink: 1, minWidth: 150, flexBasis: 150, maxWidth: 220 },
  providerButton: { minHeight: 50, paddingHorizontal: 10, gap: spacing.xs },
});
