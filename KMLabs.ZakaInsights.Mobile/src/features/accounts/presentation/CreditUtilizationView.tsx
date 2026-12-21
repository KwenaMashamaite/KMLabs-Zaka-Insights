import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useRef, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { CreditUtilization } from '../models/CreditUtilization';
import type { CreditUtilizationClient } from '../services/CreditUtilizationClient';
import { creditTarget, creditUsage, latestCreditSnapshot } from '../viewmodels/creditUtilization';
import type { CreditAccountIdentity } from '../viewmodels/creditUtilization';

import { AppArtwork } from '../../../shared/components/AppArtwork';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { accountCreditHistoryPages, creditDateLabel, creditRangeLabel } from '../viewmodels/creditPeriods';
import { AccountBrandRow } from './AccountBrandRow';
import { CombinedCreditPlot } from './CombinedCreditPlot';

const money = new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' });
const percent = (value?: number | null) => value == null ? 'Unavailable' : value.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%';

export function CreditUtilizationView({ client, account, onBack }: {
  client: CreditUtilizationClient; account: CreditAccountIdentity & { name?: string }; onBack: () => void;
}) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState<string>();
  const [error, setError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const flight = useRef(false);
  usePreventRemove(busy, () => {});
  const load = useCallback((signal: AbortSignal) => client.get(account, signal), [account, client]);
  const state = useLoadBoundary('credit-utilization:' + JSON.stringify(account), load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const value = creditTarget(draft ?? '');
  const canSave = value !== undefined && value !== state.data?.targetPercent;

  async function save() {
    if (flight.current || value === undefined || !canSave || !state.data) return;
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
    <Screen header={<ScreenHeader eyebrow="Accounts" title="Credit utilisation" description="Track credit usage and set a target for this card."
      onBack={busy ? undefined : onBack} />}
      refreshControl={busy ? undefined : refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading utilisation history" failureTitle="Couldn’t load credit utilisation"
        empty={false} emptyTitle="No history" emptyMessage="" onRetry={refresh}>
        {state.data ? <View style={styles.stack}>
          {saved ? <SuccessFeedback title="Utilisation target updated" onShown={() => setSaved(false)} /> : null}
          <CreditUtilizationPanel value={state.data} account={account} disabled={busy}
            onEditTarget={() => { setError(undefined); setSaved(false); setDraft(state.data?.targetPercent?.toString() ?? ''); }} />
        </View> : null}
      </LoadBoundary>
      {draft !== undefined ? <BottomSheet visible title="Utilisation target" dismissible={!busy} onClose={() => { if (!flight.current) setDraft(undefined); }}
        footer={<SheetConfirmationAction confirmLabel="Save target" confirmDisabled={!canSave} busy={busy}
          onConfirm={() => void save()} />}>
        <AccountBrandRow identity={account} />
        <TextField label="Target percentage" placeholder="Enter a percentage" value={draft} keyboardType="decimal-pad" disabled={busy} onChangeText={(next) => { setDraft(next); setError(undefined); }}
          trailing={<Text accessibilityElementsHidden style={[typography.compactLabel, { color: colors.muted }]}>%</Text>}
          error={draft.trim() && value === undefined ? 'Enter a value greater than 0% and no more than 100%.' : undefined} />
        <FeedbackNotice title="Targets are not credit limits" message="Choose how much of your credit limit you aim to use. Your bank’s limit won’t change." tone="info" />
        {error ? <FeedbackNotice title="Couldn’t save the target" message={error} /> : null}
      </BottomSheet> : null}
    </Screen>
  );
}

export function CreditUtilizationPanel({ value, account, disabled, onEditTarget }: {
  value: CreditUtilization; account: CreditAccountIdentity & { name?: string }; disabled: boolean; onEditTarget: () => void;
}) {
  const { colors, themeMode } = useAppTheme();
  const [pageIndex, setPageIndex] = useState(0);
  const [expanded, setExpanded] = useState(false);
  const pages = accountCreditHistoryPages(value);
  const currentIndex = Math.max(0, Math.min(pageIndex, pages.length - 1));
  const page = pages[currentIndex];
  const latest = latestCreditSnapshot(value);
  const accent = themeMode === 'dark' ? '#b6acd6' : '#655486';
  const divider = [styles.section, { borderTopColor: colors.softBorder }];
  const chartRows = page?.points.map((point) => ({
    date: point.date,
    value: creditUsage(point.utilizedAmount, point.creditLimit),
    target: point.targetAmount == null ? undefined : creditUsage(point.targetAmount, point.creditLimit),
  })) ?? [];

  return <View style={styles.stack}>
    <Panel style={[styles.card, { borderColor: colors.feedback.info.border }]}>
      <AccountBrandRow identity={account} name={account.name || 'Credit card'} />
      <View style={divider}>
        <View style={styles.spread}>
          <Text style={[typography.body, { color: colors.muted }]}>Latest utilisation</Text>
          {latest ? <Text style={[typography.caption, { color: colors.informationText }]}>{creditDateLabel(latest.date)}</Text> : null}
        </View>
        {latest ? <>
          <Text style={[typography.display, styles.numeric, { color: colors.text }]}>{percent(latest.percent)}</Text>
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
            style={[styles.track, { backgroundColor: colors.offset }]}>
            <View style={[styles.fill, { width: `${latest.progress}%`, backgroundColor: colors.informationText }]} />
          </View>
          <View style={styles.spread}>
            <Text style={[typography.compactLabel, styles.numeric, { color: colors.text }]}>{money.format(latest.used)} used</Text>
            <Text style={[typography.body, styles.numeric, { color: colors.muted }]}>{money.format(latest.limit)} limit</Text>
          </View>
        </> : <Text style={[typography.body, { color: colors.muted }]}>No current utilisation available</Text>}
      </View>
      <View style={[...divider, styles.spread]}>
        <Text style={[typography.body, styles.grow, { color: colors.muted }]}>
          {value.targetPercent == null ? 'No target set' : 'Target · ' + percent(value.targetPercent)}
        </Text>
        <ActionButton label={value.targetPercent == null ? 'Set target' : 'Edit target'} variant="secondary" icon="edit"
          disabled={disabled} onPress={onEditTarget} />
      </View>
    </Panel>
    {page ? <Panel style={styles.card}>
      <View style={styles.spread}>
        <View style={styles.grow}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Utilisation history</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{creditRangeLabel(page)}</Text>
        </View>
        <View style={styles.controls}>
          {([{ direction: 'Older', index: currentIndex + 1, flip: true }, { direction: 'Newer', index: currentIndex - 1, flip: false }]).map((item) => {
            const outOfRange = !pages[item.index];
            return <Pressable key={item.direction} accessibilityRole="button" accessibilityLabel={item.direction + ' months'}
              accessibilityState={{ disabled: outOfRange }} disabled={outOfRange} onPress={() => setPageIndex(item.index)}
              style={[styles.arrow, { borderColor: colors.softBorder, backgroundColor: colors.surfaceRaised,
                opacity: outOfRange ? 0.5 : 1 }]}>
              <View style={item.flip && styles.flipped}>
                <ControlIcon name="chevron-right" color={colors.informationText} size={16} />
              </View>
            </Pressable>;
          })}
        </View>
      </View>
      <CombinedCreditPlot kind="bar" rows={chartRows} color={accent} targetColor={colors.informationText}
        formatValue={percent} formatTick={percent} />
      {chartRows.some(({ target }) => target !== undefined) ?
        <Text style={[typography.caption, { color: colors.informationText }]}>Dashed marks show the utilisation target.</Text> : null}
      <View style={divider}>
        <Pressable accessibilityRole="button" accessibilityState={{ expanded }} onPress={() => setExpanded(!expanded)}
          style={styles.disclosure}>
          <AppArtwork name="calendar" size={22} />
          <Text style={[typography.contentHeading, styles.grow, { color: colors.text }]}>Monthly values</Text>
          <View style={expanded && styles.flipped}>
            <ControlIcon name="chevron-down" size={18} color={colors.informationText} />
          </View>
        </Pressable>
        {expanded ? <>
          <View style={styles.spread}>
            <Text accessibilityRole="header" style={[typography.caption, { color: colors.muted }]}>Date</Text>
            <Text accessibilityRole="header" style={[typography.caption, { color: colors.muted }]}>Utilisation</Text>
          </View>
          {[...chartRows].reverse().map(({ date, value, target }) =>
            <View key={date} style={[...divider, styles.spread]}>
              <Text style={[typography.body, { color: colors.text }]}>{creditDateLabel(date)}</Text>
              <Text accessibilityLabel={percent(value) + (target === undefined ? '' : ', target ' + percent(target))}
                style={[typography.compactLabel, styles.numeric, { color: accent }]}>{percent(value)}</Text>
            </View>)}
        </> : null}
      </View>
    </Panel> : <EmptyState icon="chart" title="No utilisation history" message="Monthly values will appear after eligible statements are imported." />}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  card: { padding: spacing.md, gap: spacing.md },
  section: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm, gap: spacing.sm },
  spread: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm },
  grow: { flexGrow: 1, flexShrink: 1, minWidth: 0 },
  numeric: { fontVariant: ['tabular-nums'] },
  track: { height: 7, borderRadius: radius.sm, overflow: 'hidden' },
  fill: { height: '100%', borderRadius: radius.sm },
  controls: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  arrow: { width: 44, height: 44, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm,
    alignItems: 'center', justifyContent: 'center' },
  flipped: { transform: [{ rotate: '180deg' }] },
  disclosure: { flexDirection: 'row', alignItems: 'center', minHeight: 44, gap: spacing.sm },
});
