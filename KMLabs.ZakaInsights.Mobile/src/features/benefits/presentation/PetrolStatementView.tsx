import { PetrolVehiclePanel } from './PetrolVehiclePanel';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { PetrolUsagePanel } from './PetrolUsagePanel';
import { useCallback, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { formatCurrency } from '../../salary/viewmodels/salaryPayslipList';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';
import type { BenefitsApiClient } from '../services/BenefitsApiClient';
import { benefitProviderName, benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { exactPetrolStatement, sortedPetrolTransactions } from '../viewmodels/petrolStatementDetail';
import type { PetrolSort } from '../viewmodels/petrolStatementDetail';

const sortOptions: { key: PetrolSort; label: string }[] = [
  { key: 'recent', label: 'Date · newest first' }, { key: 'oldest', label: 'Date · oldest first' },
  { key: 'odometer', label: 'Odometer · highest first' }, { key: 'litres', label: 'Litres · highest first' },
  { key: 'highest', label: 'Amount · highest first' }, { key: 'lowest', label: 'Amount · lowest first' },
];

interface PetrolStatementViewProps {
  client: BenefitsApiClient;
  identity: PetrolStatementIdentity;
  onPdf: (identity: PetrolStatementIdentity) => void;
  onBack: () => void;
}

const number = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 });
const unit = (value: number | null | undefined, suffix: string) => typeof value === 'number' && Number.isFinite(value) ? number.format(value) + ' ' + suffix : undefined;
const money = (value: number | null | undefined) => typeof value === 'number' && Number.isFinite(value) ? formatCurrency(value) : undefined;

export function PetrolStatementView({ client, identity, onBack, onPdf }: PetrolStatementViewProps) {
  const { colors } = useAppTheme();
  const [tab, setTab] = useState<'transactions' | 'usage' | 'statements' | 'vehicle'>('transactions');
  const [sort, setSort] = useState<PetrolSort>('recent');
  const [draftSort, setDraftSort] = useState<PetrolSort>();
  const [selectedId, setSelectedId] = useState<number>();
  const load = useCallback(async (signal: AbortSignal) => exactPetrolStatement(await client.getPetrolCards(signal), identity), [client, identity]);
  const state = useLoadBoundary('petrol-statement:' + JSON.stringify(identity), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const statement = state.data?.statement;
  const card = state.data?.card;
  const transactions = sortedPetrolTransactions(statement?.transactions ?? [], sort);
  const selected = transactions.find((item) => item.id === selectedId);
  const scope = benefitProviderName(identity.provider) + (statement ? ' · ' + benefitStatementMonth(statement.statementMonth) : '');

  const fields = (facts: Array<[string, string | undefined | null]>) => facts.map(([label, value]) => value ? (
    <View key={label} style={styles.fact}>
      <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
      <Text selectable style={[typography.compactLabel, { color: colors.text }]}>{value}</Text>
    </View>
  ) : null);

  return (
    <Screen header={<ScreenHeader eyebrow="Benefits" title="Petrol card" subtitle={scope} onBack={onBack} />} refreshControl={refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading petrol-card statement" failureTitle="Couldn’t load this statement" empty={!statement}
        emptyTitle="Petrol-card statement unavailable" emptyMessage="Return to Benefits to select another imported statement." onRetry={refresh}>
        {statement && card ? <View style={styles.stack}>
          <SegmentedTabs<'transactions' | 'usage' | 'statements' | 'vehicle'> label="Petrol card views" compact value={tab} onChange={setTab}
            options={[{ value: 'transactions', label: 'Transactions' }, { value: 'vehicle', label: 'Vehicle' }, { value: 'statements', label: 'Statements' }, { value: 'usage', label: 'Usage' }]} />
          {tab === 'vehicle' ? <PetrolVehiclePanel statement={statement} /> : tab === 'usage' ? <PetrolUsagePanel statements={card.statements} /> : tab === 'statements' ? <>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Statement history</Text>
            {[...card.statements].sort((a, b) => b.statementMonth.localeCompare(a.statementMonth)).map((item) => {
              const title = benefitStatementMonth(item.statementMonth);
              const caption = formatCurrency(item.totalAmount);
              return Number.isSafeInteger(item.documentId) && item.documentId! > 0
                ? <SheetAction key={item.id} label={title} hint={caption + ' · Open retained PDF'} icon="receipt"
                  onPress={() => onPdf({ provider: identity.provider, cardId: identity.cardId, statementId: item.id })} />
                : <FeedbackNotice key={item.id} title={title} message={caption + ' · Retained PDF unavailable'} tone="info" />;
            })}
          </> : <>
          <Panel style={styles.stack}>
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{statement.companyName || 'Statement totals'}</Text>
            {fields([
              ['Statement total', money(statement.totalAmount)], ['Company limit', money(card.companyLimit)],
              ['Employee contribution', Number.isFinite(card.companyLimit) ? money(Math.max(statement.totalAmount - card.companyLimit, 0)) : undefined],
              ['Fuel added', unit(statement.usage?.litresFuelled, 'L')], ['Distance covered', unit(statement.usage?.kilometresCovered, 'km')],
            ])}
          </Panel>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Statement transactions</Text>
          <SelectField label="Sort transactions" value={sortOptions.find(({ key }) => key === sort)?.label ?? 'Date'}
            expanded={draftSort !== undefined} onPress={() => setDraftSort(sort)} />
          {!transactions.length ? <FeedbackNotice title="No imported transactions on this statement" tone="info" /> : transactions.map((item) => (
            <SheetAction key={item.id} icon="receipt" label={item.merchant || item.description || 'Statement transaction'}
              hint={[item.transactionDate.slice(0, 10), unit(item.litres, 'L'), money(item.totalAmount)].filter(Boolean).join(' · ')}
              onPress={() => setSelectedId(item.id)} />
          ))}
          </>}
        </View> : null}
      </LoadBoundary>
      {draftSort !== undefined ? <BottomSheet visible title="Sort transactions" onClose={() => setDraftSort(undefined)}
        footer={<ActionButton label="Done" onPress={() => { setSort(draftSort); setDraftSort(undefined); }} />}>
        {sortOptions.map(({ label, key }) => <SelectablePanel key={key} label={label} selected={draftSort === key} onPress={() => setDraftSort(key)} />)}
      </BottomSheet> : null}
      {selectedId != null ? <BottomSheet visible title={selected?.litres ? 'Fuel transaction' : 'Statement transaction'} subtitle={scope} onClose={() => setSelectedId(undefined)}
        footer={<ActionButton label="Done" onPress={() => setSelectedId(undefined)} />}>
        {selected ? fields([
          ['Description', selected.description], ['Merchant', selected.merchant], ['Town', selected.town], ['Oil company', selected.oilCompany],
          ['Date', selected.transactionDate.slice(0, 10)], ['Time', selected.transactionTime?.slice(0, 5)], ['Amount', money(selected.totalAmount)],
          ['Fuel', unit(selected.litres, 'L')], ['Odometer', unit(selected.odometer, 'km')], ['Distance', unit(selected.distanceKilometres, 'km')],
          ['Cost per litre', money(selected.costPerLitre)], ['VAT-inclusive amount', money(selected.vatInclusiveAmount)], ['Interest', money(selected.interestAmount)],
        ]) : <FeedbackNotice title="This transaction is no longer available" />}
      </BottomSheet> : null}
    </Screen>
  );
}
const styles = StyleSheet.create({
  stack: { gap: spacing.md }, fact: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' },
});
