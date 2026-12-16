import { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../components/ControlIcon';
import { ActionButton } from '../components/ActionButton';
import { Panel } from '../components/Panel';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';
import { LoadSnapshot } from './LoadController';
import { FeedbackNotice, loadFailureCopy } from './FeedbackNotice';
import { LoadingSkeleton } from './LoadingSkeleton';

interface LoadBoundaryProps<T> {
  state: LoadSnapshot<T>;
  loadingLabel: string;
  failureTitle: string;
  empty: boolean;
  emptyTitle: string;
  emptyMessage: string;
  onRetry: () => void;
  emptyActionLabel?: string;
  onEmptyAction?: () => void;
  refreshingLabel?: string;
  children: ReactNode;
}

export function LoadBoundary<T>({
  state, loadingLabel, failureTitle, empty, emptyTitle, emptyMessage, onRetry,
  emptyActionLabel, onEmptyAction, refreshingLabel = 'Refreshing…', children,
}: LoadBoundaryProps<T>) {
  const { colors } = useAppTheme();

  if (state.data === undefined && !state.failure) {
    return <LoadingSkeleton label={loadingLabel} />;
  }

  if (state.data === undefined && state.failure) {
    return <FeedbackNotice title={failureTitle} message={loadFailureCopy(state.failure, false)} variant="panel" actionLabel="Try again" onAction={onRetry} />;
  }

  return (
    <View style={styles.content}>
      {state.failure ? (
        <FeedbackNotice
          title={state.failure.kind === 'connection' ? 'Connection unavailable' : 'Couldn’t refresh'}
          message={loadFailureCopy(state.failure, true)}
          tone="warning"
          actionLabel="Try again"
          onAction={onRetry}
        />
      ) : null}
      {state.activity === 'refresh' ? <FeedbackNotice title={refreshingLabel} tone="info" busy compact /> : null}
      {empty ? (
        <Panel style={styles.empty}>
          <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}><ControlIcon name="inbox" color={colors.muted} /></View>
          <Text style={[styles.title, { color: colors.text }]}>{emptyTitle}</Text>
          <Text style={[styles.copy, { color: colors.muted }]}>{emptyMessage}</Text>
          {emptyActionLabel && onEmptyAction ? (
            <ActionButton label={emptyActionLabel} onPress={onEmptyAction} style={styles.action} variant="secondary" />
          ) : null}
        </Panel>
      ) : children}
    </View>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
  empty: { gap: spacing.xs },
  icon: { alignItems: 'center', borderRadius: 8, height: 32, justifyContent: 'center', marginBottom: spacing.xs, width: 32 },
  title: { ...typography.contentHeading },
  copy: typography.body,
  action: { alignSelf: 'flex-start', marginTop: spacing.sm },
});
