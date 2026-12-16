import { peakCreditPeriod } from '../viewmodels/creditPeriods';
import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { datePosition } from '../../../shared/charts/chartScale';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { CreditUtilization } from '../models/CreditUtilization';
import type { CreditUtilizationClient } from '../services/CreditUtilizationClient';
import { maskedPortfolioNumber, portfolioProviderLabel } from '../viewmodels/accountPortfolio';
import { creditTarget, creditUsage } from '../viewmodels/creditUtilization';
import type { CreditAccountIdentity } from '../viewmodels/creditUtilization';

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percent = (value?: number | null) => value == null ? 'Unavailable' : value.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%';

export function CreditUtilizationView({ client, account, onBack }: {
  client: CreditUtilizationClient; account: CreditAccountIdentity; onBack: () => void;
}) {
  const [draft, setDraft] = useState<string>();
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const flight = useRef(false);
  const load = useCallback((signal: AbortSignal) => client.get(account, signal), [account, client]);
  const state = useLoadBoundary('credit-utilization:' + JSON.stringify(account), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const value = creditTarget(draft ?? '');

  async function save() {
    if (flight.current || value === undefined || !state.data) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      const confirmed = await client.updateTarget(account, value, new AbortController().signal);
      if (confirmed.targetPercent !== value) throw new Error('Target was not confirmed.');
      state.updateData(() => confirmed);
      setDraft(undefined);
      setSaved(true);
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      setBusy(false);
      flight.current = false;
    }
  }

  return (
    <Screen header={<ScreenHeader eyebrow="Accounts" title="Credit utilisation" description="Track credit usage and set a utilisation target for this account."
      subtitle={portfolioProviderLabel(account.provider) + ' · ' + maskedPortfolioNumber(account.accountNumber)} onBack={busy ? undefined : onBack} />}
      refreshControl={busy ? undefined : refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading utilisation history" failureTitle="Couldn’t load credit utilisation"
        empty={false} emptyTitle="No history" emptyMessage="" onRetry={refresh}>
        {state.data ? <View style={styles.stack}>
          {saved ? <FeedbackNotice title="Utilisation target updated" tone="success" /> : null}
          <CreditUtilizationPanel value={state.data} />
          <SheetAction icon="edit" label="Utilisation target" hint={state.data.targetPercent == null ? 'No target set' : percent(state.data.targetPercent)}
            onPress={() => { setError(undefined); setSaved(false); setDraft(state.data?.targetPercent?.toString() ?? ''); }} />
        </View> : null}
      </LoadBoundary>
      {draft !== undefined ? <BottomSheet visible title="Utilisation target" dismissible={!busy} onClose={() => { if (!flight.current) setDraft(undefined); }}
        footer={<ConfirmationActions confirmLabel="Save target" confirmDisabled={value === undefined} busy={busy}
          onCancel={() => setDraft(undefined)} onConfirm={() => void save()} />}>
        <TextField label="Target percentage" value={draft} keyboardType="decimal-pad" disabled={busy} onChangeText={setDraft}
          error={draft.trim() && value === undefined ? 'Enter a value greater than 0% and no more than 100%.' : undefined} />
        <FeedbackNotice title="Targets are not credit limits" message="Changing this target won’t change the bank’s credit limit." tone="info" />
        {error ? <FeedbackNotice title="Couldn’t save the target" message={error} /> : null}
      </BottomSheet> : null}
    </Screen>
  );
}

export function CreditUtilizationPanel({ value, combined = false }: { value: CreditUtilization; combined?: boolean }) {
  const { colors } = useAppTheme();
  const rows = [...value.points].sort((a, b) => a.date.localeCompare(b.date));
  const last = rows[rows.length - 1];
  const points = rows.flatMap((row) => {
    const usage = creditUsage(row.utilizedAmount, row.creditLimit);
    return usage === undefined && !combined ? [] : [{ date: row.date, usage, used: row.utilizedAmount, target: row.targetAmount == null ? undefined : creditUsage(row.targetAmount, row.creditLimit) }];
  });
  const peak = combined ? peakCreditPeriod(value) : undefined;
  const chartPoints = points.map((point, index) => {
    const date = point.date.slice(0, 10);
    return { key: date + ':' + index, label: date, position: datePosition(date, 'month') };
  });
  return <View style={styles.stack}>
    {last ? <Panel style={styles.stack}>
      <Text style={[typography.caption, { color: colors.muted }]}>Latest utilisation · {last.date.slice(0, 10)}</Text>
      <Text style={[typography.display, { color: colors.text }]}>{percent(creditUsage(last.utilizedAmount, last.creditLimit))}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{money.format(last.utilizedAmount)} used of {money.format(last.creditLimit)}</Text>
      {combined && peak !== undefined ? <Text style={[typography.compactLabel, { color: colors.text }]}>Peak for this period · {percent(peak)}</Text> : null}
    </Panel> : <FeedbackNotice title="No utilisation history for this period" tone="info" />}
    {points.length ? <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Utilisation history</Text>
      <CartesianChart points={chartPoints.map((point, index) => ({ ...point,
        values: combined ? [points[index].usage] : [points[index].usage, points[index].target] }))}
        series={combined ? [{ label: 'Utilisation', color: colors.positive }] : [
          { label: 'Utilisation', color: colors.positive }, { label: 'Target', color: colors.informationText, kind: 'marker' },
        ]} maximum={100} unitLabel="Utilisation (%)" formatValue={percent} valueLabel="utilisation values" />
    </Panel> : null}
    {combined && points.length ? <Panel style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Balance used history</Text>
      <CartesianChart points={chartPoints.map((point, index) => ({ ...point, values: [points[index].used] }))}
        series={[{ label: 'Balance used', color: colors.informationText, kind: 'line' }]}
        unitLabel="Amount (ZAR)" formatValue={(amount) => money.format(amount)} valueLabel="balance values" />
    </Panel> : null}
  </View>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
