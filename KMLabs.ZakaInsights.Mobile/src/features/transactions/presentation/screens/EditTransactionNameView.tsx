import { usePreventRemove } from '@react-navigation/native';
import { useEffect, useRef, useState } from 'react';
import { InformationHelp } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon, type ControlIconName } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { TextField } from '../../../../shared/components/TextField';
import { Toggle } from '../../../../shared/components/Toggle';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { classifyLoadFailure } from '../../../../shared/feedback/LoadController';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { toggleHelp } from '../../../settings/presentation/SettingsHelpFormats';
import type { TransactionRecord } from '../../models/TransactionRecord';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { TransactionSummaryCard } from '../components/TransactionSummaryCard';
import { useTransactionChanges } from '../TransactionChanges';

interface EditTransactionNameViewProps {
  client: ITransactionsApiClient;
  transaction: TransactionRecord;
  originRouteKey: string;
  onBack: () => void;
}

const existingHelp = toggleHelp('existing transactions',
  'Choose whether this name applies to matching transactions you’ve already imported.',
  'Saving uses this name for this transaction and existing matches.',
  'Other transactions you’ve already imported keep their current names.');
const futureHelp = toggleHelp('future imports',
  'Choose whether to use this name when you import matching transactions.',
  'Matching future imports use this name.',
  'Saving does not set a naming rule for future imports.');

export function EditTransactionNameView({ client, transaction, originRouteKey, onBack }: EditTransactionNameViewProps) {
  const { colors } = useAppTheme();
  const { refreshOrigin } = useTransactionChanges();
  const [name, setName] = useState(transaction.nameOverride ?? '');
  const [existing, setExisting] = useState(false);
  const [future, setFuture] = useState(false);
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef(false);
  const trimmedName = name.trim();
  const canSave = !busy && !saved && Boolean(trimmedName &&
    (trimmedName !== (transaction.nameOverride ?? '').trim() || existing || future));
  const scopeCopy = existing && future
    ? 'Applies to this transaction, existing matches, and matching future imports.'
    : existing ? 'Applies to this transaction and existing matches.'
      : future ? 'Applies to this transaction and matching future imports.'
        : 'Only this transaction will be named.';
  usePreventRemove(busy, () => {});
  useEffect(() => { if (saved) onBack(); }, [onBack, saved]);

  async function save() {
    if (flight.current || !canSave) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      await client.updateName(transaction.provider, transaction.id, {
        name: trimmedName, applyToMatchingTransactions: existing, applyToFutureTransactions: future,
      }, new AbortController().signal);
      refreshOrigin(originRouteKey);
      setSaved(true);
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  return (
    <Screen header={<ScreenHeader eyebrow="Transactions" title={transaction.nameOverride ? 'Edit transaction name' : 'Name transaction'}
      description="Give this transaction a name you recognise." onBack={busy ? undefined : onBack} />}
      footer={<ActionButton label="Save name" variant="primary" busy={busy} disabled={!canSave} onPress={() => void save()} />}>
      <View style={styles.stack}>
        <TransactionSummaryCard transaction={transaction} />
        <TextField label="Transaction name" placeholder="Enter a name" value={name} onChangeText={setName} disabled={busy} />
        <View style={styles.scopeHeading}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Also apply to</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>Matches use the same imported description.</Text>
        </View>
        <Panel style={styles.scopeOptions}>
          <NameScopeToggle label="Existing transactions" icon="history" information={existingHelp} selected={existing} disabled={busy}
            onChange={(next) => { if (!flight.current) setExisting(next); }} />
          <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
          <NameScopeToggle label="Future imports" icon="calendar" information={futureHelp} selected={future} disabled={busy}
            onChange={(next) => { if (!flight.current) setFuture(next); }} />
        </Panel>
        <View style={styles.scopeNote}>
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            <ControlIcon name="info" size={18} color={colors.informationText} />
          </View>
          <Text accessibilityLiveRegion="polite" style={[typography.body, styles.noteCopy, { color: colors.muted }]}>{scopeCopy}</Text>
        </View>
        {error ? <FeedbackNotice title="Couldn’t save this name" message={error} /> : null}
      </View>
    </Screen>
  );
}

function NameScopeToggle({ label, icon, information, selected, disabled, onChange }: {
  label: string;
  icon: ControlIconName;
  information: ReturnType<typeof toggleHelp>;
  selected: boolean;
  disabled: boolean;
  onChange: (value: boolean) => void;
}) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.scopeRow}>
      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        <ControlIcon name={icon} color={colors.informationText} size={24} />
      </View>
      <View style={styles.scopeCopy}>
        <Text style={[typography.contentHeading, styles.scopeLabel, { color: colors.text }]}>{label}</Text>
        <InformationHelp subject={label} document={information} />
      </View>
      <Toggle accessibilityLabel={label} value={selected} disabled={disabled} onValueChange={onChange} />
    </View>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  scopeHeading: { gap: spacing.xs },
  scopeOptions: { paddingVertical: spacing.xs },
  scopeRow: { minHeight: 52, flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  scopeCopy: { flex: 1, minWidth: 0, flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center' },
  scopeLabel: { flexShrink: 1 },
  divider: { height: StyleSheet.hairlineWidth },
  scopeNote: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  noteCopy: { flex: 1 },
});
