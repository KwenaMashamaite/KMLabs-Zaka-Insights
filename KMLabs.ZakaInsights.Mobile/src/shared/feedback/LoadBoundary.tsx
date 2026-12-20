import { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { spacing } from '../../theme/layoutTokens';
import { EmptyState } from './EmptyState';
import { LoadSnapshot } from './LoadController';
import { ErrorNotice } from './ErrorNotice';
import { ErrorState } from './ErrorState';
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
  children: ReactNode;
}

export function LoadBoundary<T>({
  state, loadingLabel, failureTitle, empty, emptyTitle, emptyMessage, onRetry,
  emptyActionLabel, onEmptyAction, children,
}: LoadBoundaryProps<T>) {
  if (state.data === undefined && !state.failure) {
    return <LoadingSkeleton label={loadingLabel} />;
  }

  if (state.data === undefined && state.failure) {
    return <ErrorState error={state.failure} title={failureTitle} busy={state.activity !== 'idle'} onRetry={onRetry} />;
  }

  return (
    <View style={styles.content}>
      {state.failure ? <ErrorNotice error={state.failure} title="Couldn’t refresh" retained busy={state.activity !== 'idle'} onRetry={onRetry} /> : null}
      {empty ? (
        <EmptyState title={emptyTitle} message={emptyMessage} actionLabel={emptyActionLabel} onAction={onEmptyAction} />
      ) : children}
    </View>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.md },
});
