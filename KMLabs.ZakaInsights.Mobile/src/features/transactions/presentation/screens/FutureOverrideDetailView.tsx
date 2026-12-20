import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { classifyLoadFailure, LoadFailure } from '../../../../shared/feedback/LoadController';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionOverrideRule } from '../../models/TransactionApiTypes';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { cancelFutureOverride } from '../../viewmodels/futureOverrideRules';
import { ImportRuleChange, ImportRuleIdentityCard } from '../components/ImportRuleCards';

interface FutureOverrideDetailProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'FutureOverrideDetail'>;
  rule: TransactionOverrideRule;
  month?: string;
}

export function FutureOverrideDetailView({ client, navigation, rule, month }: FutureOverrideDetailProps) {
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
        navigation.popTo('FutureOverrides', { month, cancelledRule: { provider: rule.provider, id: rule.id } });
      }
    } catch (failure) {
      if (!controller.signal.aborted) setError(classifyLoadFailure(failure));
    } finally {
      request.current = null;
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  const goBack = () => { if (!request.current) navigation.goBack(); };
  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']}
      header={<ScreenHeader title="Import rule" description="See which category applies to future imports." onBack={goBack} />}
      footer={<ActionButton label="Stop rule" variant="danger" busy={busy} disabled={busy}
        onPress={() => setConfirming(true)} />}>
      <View style={styles.stack}>
        <ImportRuleIdentityCard rule={rule} />
        <ImportRuleChange rule={rule} illustrated />
        <View style={styles.hint}>
          <ControlIcon name="info" color={colors.informationText} size={18} />
          <Text style={[typography.body, styles.copy, { color: colors.informationText }]}>Stopping this rule only affects future imports. Past transactions keep their current categories.</Text>
        </View>
      </View>
      {confirming ? (
        <BottomSheet visible title="Stop this rule?"
          subtitle="This rule will no longer change future imports. Transactions you’ve already imported will keep their categories."
          dismissible={!busy} onClose={keepRule}
          footer={<SheetConfirmationAction busy={busy} danger confirmLabel="Stop rule"
            onConfirm={() => void confirm()} />}>
          <View style={styles.stack}>
            <ImportRuleIdentityCard rule={rule} confirmation />
            {error ? <FeedbackNotice title="Couldn’t stop the import rule" message={loadFailureCopy(error, false)} /> : null}
          </View>
        </BottomSheet>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  hint: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.xs },
  copy: { flex: 1, minWidth: 0 },
});
