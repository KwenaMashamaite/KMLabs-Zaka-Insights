import { ActivityIndicator, Pressable, Text, View } from 'react-native';
import { TransactionStyles } from '../transactionStyles';

interface TransactionStateProps {
  styles: TransactionStyles;
  isLoading: boolean;
  error: string | null;
  emptyTitle: string;
  emptyCopy: string;
  onRetry?: () => void;
}

export function TransactionState({ styles, isLoading, error, emptyTitle, emptyCopy, onRetry }: TransactionStateProps) {
  if (isLoading) {
    return <View style={styles.statePanel}><ActivityIndicator color="#ffffff" /><Text style={styles.stateCopy}>Loading your transactions…</Text></View>;
  }

  if (error) {
    return <View style={styles.statePanel}><Text style={[styles.stateTitle, styles.errorCopy]}>Couldn’t load this view</Text><Text style={[styles.stateCopy, styles.errorCopy]}>{error}</Text>{onRetry ? <Pressable onPress={onRetry} style={[styles.button, styles.secondaryButton, { marginTop: 15, flex: 0, minWidth: 110 }]}><Text style={styles.secondaryButtonText}>Try again</Text></Pressable> : null}</View>;
  }

  return <View style={styles.statePanel}><Text style={styles.stateTitle}>{emptyTitle}</Text><Text style={styles.stateCopy}>{emptyCopy}</Text></View>;
}
