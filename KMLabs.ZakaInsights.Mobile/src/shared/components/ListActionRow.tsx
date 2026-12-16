import { Children, ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { spacing } from '../../theme/layoutTokens';

export function ListActionRow({ children }: { children: ReactNode }) {
  return (
    <View style={styles.row}>
      {Children.map(children, (child) => child == null ? null : <View style={styles.slot}>{child}</View>)}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  slot: { flexGrow: 1, flexShrink: 0, maxWidth: '100%' },
});
