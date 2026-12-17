import { SheetActionFooter } from '../../../shared/components/SheetActionFooter';
import { useCallback, useState } from 'react';
import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SelectField } from '../../../shared/components/SelectField';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { formatCurrency } from '../../salary/viewmodels/salaryPayslipList';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';
import type { BenefitsApiClient } from '../services/BenefitsApiClient';
import { allBenefitProviders, benefitProviderName, benefitProviders, benefitStatementMonth, filterBenefitStatements } from '../viewmodels/petrolCardStatements';

interface BenefitsViewProps {
  client: Pick<BenefitsApiClient, 'getPetrolCards'>;
  provider: string;
  search: string;
  onProviderChange: (provider: string) => void;
  onSearchChange: (query: string) => void;
  onBack: () => void;
  workspaceTabs: ReactNode;
  onOpen: (identity: PetrolStatementIdentity) => void;
}

export function BenefitsView({ client, provider, search, onProviderChange, onSearchChange, onBack, workspaceTabs, onOpen }: BenefitsViewProps) {
  const { colors } = useAppTheme();
  const load = useCallback((signal: AbortSignal) => client.getPetrolCards(signal), [client]);
  const state = useLoadBoundary('petrol-card-benefits', load);
  const [draftProvider, setDraftProvider] = useState<string>();
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const cards = state.data ?? [];
  const providers = benefitProviders(cards);
  const matches = filterBenefitStatements(cards, provider, search);
  const imported = cards.some(({ statements }) => statements.length > 0);
  const providerLabel = (value: string) => value === allBenefitProviders ? 'All providers' : benefitProviderName(value);

  return (
    <Screen header={<ScreenHeader eyebrow="Salary" title="Benefits" description="Browse imported petrol-card statements by provider." onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        {workspaceTabs}
        <SearchField label="Search petrol-card statements" placeholder="Month, company or provider" value={search} onChangeText={onSearchChange} />
        <SelectField label="Provider" value={providerLabel(provider)} expanded={draftProvider !== undefined} onPress={() => setDraftProvider(provider)} />
        <LoadBoundary state={state} loadingLabel="Loading petrol-card statements" failureTitle="Couldn’t load petrol-card statements"
          empty={!matches.length} emptyTitle={imported ? 'No statements match' : 'No petrol-card statements'}
          emptyMessage={imported ? 'Try a different search or provider.' : 'Imported petrol-card statements will appear here.'}
          emptyActionLabel={imported ? 'Clear filters' : undefined}
          onEmptyAction={imported ? () => { onSearchChange(''); onProviderChange(allBenefitProviders); } : undefined} onRetry={refresh}>
          <View style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Imported statements</Text>
            {matches.map(({ cardId, provider: source, statement }) => (
              <Pressable key={JSON.stringify([source, cardId, statement.id])} accessibilityRole="button"
                accessibilityLabel={benefitStatementMonth(statement.statementMonth) + ' · ' + benefitProviderName(source)}
                onPress={() => onOpen({ provider: source, cardId, statementId: statement.id })}>
              <Panel style={styles.row}>
                <ControlIcon name="receipt" color={colors.muted} />
                <View style={styles.copy}>
                  <Text style={[typography.contentHeading, { color: colors.text }]}>{benefitStatementMonth(statement.statementMonth)}</Text>
                  <Text style={[typography.caption, { color: colors.muted }]}>{[benefitProviderName(source), statement.companyName].filter(Boolean).join(' · ')}</Text>
                </View>
                <View style={styles.total}>
                  <Text style={[typography.caption, { color: colors.muted }]}>Statement total</Text>
                  <Text style={[typography.compactLabel, { color: colors.text }]}>{formatCurrency(statement.totalAmount)}</Text>
                </View>
                <ControlIcon name="chevron-right" color={colors.muted} />
              </Panel>
              </Pressable>
            ))}
          </View>
        </LoadBoundary>
      </View>
      {draftProvider !== undefined ? <BottomSheet visible title="Choose provider" onClose={() => setDraftProvider(undefined)}
        footer={<SheetActionFooter>
          <ActionButton label="Cancel" variant="secondary" onPress={() => setDraftProvider(undefined)} />
          <ActionButton label="Done" disabled={!providers.includes(draftProvider)}
            onPress={() => { onProviderChange(draftProvider); setDraftProvider(undefined); }} />
        </SheetActionFooter>}>
        {providers.map((item) => <SelectablePanel key={item} label={providerLabel(item)} selected={draftProvider === item}
          onPress={() => setDraftProvider(item)} />)}
      </BottomSheet> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md }, row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  copy: { flexGrow: 1, flexShrink: 1, flexBasis: 130 }, total: { alignItems: 'flex-end', flexShrink: 1 },
});
