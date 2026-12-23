import { View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { StateText } from '../../../shared/feedback/StateText';
import { errorPresentation } from '../../../shared/feedback/errorPresentation';
import { spacing } from '../../../theme/layoutTokens';
import type { FinancialChatTurn } from '../models/FinancialChatTurn';

export function ChatTurnFeedback({ turn, current, reconciling, onCheckStatus, onRetry, onEdit }: {
  turn: FinancialChatTurn; current: boolean; reconciling: boolean;
  onCheckStatus: () => void; onRetry: () => void; onEdit: () => void;
}) {
  const error = turn.error ?? { statusCode: turn.statusCode };
  const reference = turn.traceReference && !turn.error?.referenceId ? 'Reference: ' + turn.traceReference : undefined;
  if (reconciling) {
    const presentation = turn.state === 'failed'
      ? errorPresentation(error, 'Couldn’t get a response', false, 'Your message is still here.')
      : undefined;
    return <FeedbackNotice title={presentation?.heading ?? 'Response status unconfirmed'}
      icon={presentation?.icon} message={[presentation?.message, 'Check the previous request’s status before sending again.', reference].filter(Boolean).join(' ')}
      actionLabel="Check status" onAction={onCheckStatus} />;
  }
  if (turn.state !== 'failed' && turn.state !== 'stopped') return null;
  return <>
    {turn.state === 'stopped' ? <StateText live>Stopped waiting. No reply was received.</StateText>
      : <ErrorNotice error={error} title="Couldn’t get a response" detail={['Your message is still here.', reference].filter(Boolean).join(' ')} />}
    {current ? <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm }}>
      <ActionButton label="Retry" variant="secondary" disabled={turn.writeRetryBlocked || turn.error?.kind === 'sessionExpired' || turn.error?.kind === 'forbidden'} onPress={onRetry} />
      <ActionButton label="Edit message" variant="secondary" onPress={onEdit} />
    </View> : null}
  </>;
}
