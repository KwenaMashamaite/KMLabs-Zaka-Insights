import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { usePreventRemove } from '@react-navigation/native';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { TextField } from '../../../shared/components/TextField';
import { parseCompanyLimit } from '../viewmodels/petrolCompanyLimit';
import { PetrolVehiclePanel } from './PetrolVehiclePanel';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { PetrolUsagePanel } from './PetrolUsagePanel';
import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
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

import { PetrolStatementSummary } from './PetrolStatementSummary';
import { PetrolSortControl, PetrolSortSheet } from './PetrolSortSheet';
import { PetrolTransactionCard, PetrolTransactionDetails } from './PetrolTransactionCard';

interface PetrolStatementViewProps {
  client: BenefitsApiClient;
  identity: PetrolStatementIdentity;
  onPdf: (identity: PetrolStatementIdentity) => void;
  onBack: () => void;
}

export function PetrolStatementView({ client, identity, onBack, onPdf }: PetrolStatementViewProps) {
  const { colors } = useAppTheme();
  const [tab, setTab] = useWorkspacePosition<'transactions' | 'usage' | 'statements' | 'vehicle'>('petrolPanel', 'transactions');
  const [limitDraft, setLimitDraft] = useState<string>();
  const [limitBusy, setLimitBusy] = useState(false);
  const [limitFailed, setLimitFailed] = useState<AppError>();
  const [limitSaved, setLimitSaved] = useState(false);
  const limitFlight = useRef(false);
  usePreventRemove(limitBusy, () => {});
  const [sort, setSort] = useWorkspacePosition<PetrolSort>('petrolSort', 'recent');
  const [sortOpen, setSortOpen] = useState(false);
  const [selectedId, setSelectedId] = useState<number>();
  const load = useCallback(async (signal: AbortSignal) => {
    const cards = await client.getPetrolCards(signal);
    const exact = exactPetrolStatement(cards, identity);
    return exact ? { ...exact, cards } : null;
  }, [client, identity]);
  const state = useLoadBoundary('petrol-statement:' + JSON.stringify(identity), load);
  const refresh = () => { if (!limitBusy) void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const statement = state.data?.statement;
  const card = state.data?.card;
  const amount = parseCompanyLimit(limitDraft ?? '');
  async function saveLimit() {
    if (limitFlight.current || !card || amount === undefined) return;
    limitFlight.current = true;
    setLimitBusy(true);
    setLimitFailed(undefined);
    try {
      const companyLimit = await client.updateCompanyLimit(card.provider, card.id, amount, new AbortController().signal);
      state.updateData((current) => current ? { ...current, card: { ...current.card, companyLimit } } : current);
      setLimitDraft(undefined);
      setLimitSaved(true);
    } catch (cause) {
      setLimitFailed(toAppError(cause));
    } finally {
      limitFlight.current = false;
      setLimitBusy(false);
    }
  }
  const transactions = sortedPetrolTransactions(statement?.transactions ?? [], sort);
  const selected = transactions.find((item) => item.id === selectedId);
  const scope = tab === 'usage' ? undefined : benefitProviderName(identity.provider) + (statement ? ' · ' + benefitStatementMonth(statement.statementMonth) : '');

  return (
    <Screen header={<ScreenHeader eyebrow="Benefits" title="Petrol card" description="Review fuel usage, card activity and your company limit." subtitle={tab === 'transactions' || tab === 'vehicle' ? undefined : scope} onBack={limitBusy ? undefined : onBack} />} refreshControl={limitBusy ? undefined : refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading petrol-card statement" failureTitle="Couldn’t load this statement" empty={!statement}
        emptyTitle="Petrol-card statement unavailable" emptyMessage="Return to Benefits to select another imported statement." onRetry={refresh}>
        {statement && card ? <View style={styles.stack}>
          <PanelTabs<'transactions' | 'usage' | 'statements' | 'vehicle'> label="Petrol card views" value={tab} onChange={setTab}
            options={[{ value: 'transactions', label: 'Transactions' }, { value: 'vehicle', label: 'Vehicle' }, { value: 'usage', label: 'Usage' }, { value: 'statements', label: 'Statements' }]} />
          {tab === 'vehicle' ? <PetrolVehiclePanel statement={statement} /> : tab === 'usage' ? <PetrolUsagePanel statement={statement} card={card} cards={state.data?.cards ?? [card]} /> : tab === 'statements' ? <>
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
            <PetrolStatementSummary card={card} statement={statement} onEditLimit={() => {
              setLimitFailed(undefined);
              setLimitSaved(false);
              setLimitDraft(Number.isFinite(card.companyLimit) ? String(card.companyLimit) : '');
            }} />
            {limitSaved ? <FeedbackNotice title="Company limit updated" message="The contribution shown uses the saved limit." tone="success" /> : null}
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Statement transactions</Text>
            <PetrolSortControl sort={sort} expanded={sortOpen} onPress={() => setSortOpen(true)} />
            {!transactions.length ? <FeedbackNotice title="No transactions on this statement" tone="info" /> : transactions.map((item) => (
              <PetrolTransactionCard key={item.id} item={item} onPress={() => setSelectedId(item.id)} />
            ))}
          </>}
        </View> : null}
      </LoadBoundary>
      {limitDraft !== undefined ? <BottomSheet visible title="Company limit" subtitle="Recurring employer contribution" dismissible={!limitBusy}
        onClose={() => { if (!limitFlight.current) setLimitDraft(undefined); }}
        footer={<SheetConfirmationAction confirmLabel="Save limit" busy={limitBusy} confirmDisabled={amount === undefined}
          onConfirm={() => { void saveLimit(); }} />}>
        <TextField label="Monthly company limit (ZAR)" value={limitDraft} disabled={limitBusy} keyboardType="decimal-pad"
          error={limitDraft && amount === undefined ? 'Enter an amount of zero or more, with up to two decimal places.' : undefined}
          onChangeText={(value) => { setLimitDraft(value); setLimitFailed(undefined); }} />
        <FeedbackNotice title="Employee contribution" message="The amount above the company limit is the employee’s contribution." tone="info" />
        {limitFailed ? <ErrorNotice error={limitFailed} title="Couldn’t save the limit" detail="Your entered amount has been kept." /> : null}
      </BottomSheet> : null}
      {sortOpen ? <PetrolSortSheet sort={sort} onClose={() => setSortOpen(false)}
        onApply={(value) => { setSort(value); setSortOpen(false); }} /> : null}
      {selectedId != null ? <PetrolTransactionDetails item={selected} onClose={() => setSelectedId(undefined)} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
