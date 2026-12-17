import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationActions } from '../../../../shared/components/ConfirmationActions';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { classifyLoadFailure, LoadFailure } from '../../../../shared/feedback/LoadController';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionOverrideRule } from '../../models/TransactionApiTypes';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { cancelFutureOverride, futureOverrideDate } from '../../viewmodels/futureOverrideRules';

interface FutureOverrideDetailProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'FutureOverrideDetail'>;
  rule: TransactionOverrideRule;
}

export function FutureOverrideDetailView({ client, navigation, rule }: FutureOverrideDetailProps) {
  const { colors } = useAppTheme();
  const [confirming, setConfirming] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<LoadFailure | null>(null);
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), []);
  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (request.current) event.preventDefault();
  }), [navigation]);

  function keepRule() {
    if (!request.current) {
      setError(null);
      setConfirming(false);
    }
  }

  async function confirm() {
    if (!confirming || request.current) return;
    const controller = new AbortController();
    request.current = controller;
    setBusy(true);
    setError(null);
    try {
      await cancelFutureOverride(client, rule, controller.signal);
      if (!controller.signal.aborted) {
        request.current = null;
        setConfirming(false);
        navigation.popTo('FutureOverrides', { cancelledRule: { provider: rule.provider, id: rule.id } });
      }
    } catch (failure) {
      if (!controller.signal.aborted) setError(classifyLoadFailure(failure));
    } finally {
      request.current = null;
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  const goBack = () => { if (!request.current) navigation.goBack(); };
  const fields = [['Matching description', rule.description], ['Original category', rule.category], ['Replacement category', rule.overrideCategory]];

  return (
    <Screen header={<ScreenHeader eyebrow="Transactions" title="Future override" description="Review how this rule categorises matching future imports."
      subtitle={rule.provider + ' · ' + futureOverrideDate(rule.createdAtUtc)} onBack={goBack} />}
      footer={<ActionButton label="Cancel rule" variant="danger" busy={busy} disabled={busy}
        onPress={() => setConfirming(true)} />}>
      <View style={styles.stack}>
        <Panel>
          {fields.map(([label, value], index) => (
            <View key={label} style={[styles.field, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
              <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
              <Text style={[styles.value, { color: colors.text }]}>{value}</Text>
            </View>
          ))}
        </Panel>
        <FeedbackNotice title="Active on future imports" message="Existing changes are not reverted here." tone="info" />
      </View>
      {confirming ? (
        <BottomSheet visible title="Cancel this future rule?"
          subtitle={rule.description + ' · ' + rule.provider + '\nNew imports will no longer use this rule. Existing changes aren’t reverted.'}
          dismissible={!busy} onClose={keepRule}
          footer={<ConfirmationActions busy={busy} danger cancelLabel="Keep it" confirmLabel="Cancel rule"
            onCancel={keepRule} onConfirm={() => void confirm()} />}>
          {error ? <FeedbackNotice title="Couldn’t cancel the future rule" message={loadFailureCopy(error, false)} /> : null}
        </BottomSheet>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  field: { gap: spacing.xs, paddingVertical: spacing.sm },
  value: { ...typography.body, fontWeight: '600' },
});
