import { Children, isValidElement, type ReactNode, useState } from 'react';
import { StyleSheet, View, useWindowDimensions } from 'react-native';
import { spacing, typography } from '../../theme/layoutTokens';
import { footerMinimumWidth } from './sheetFooterLayout';

type SlotProps = { label?: string; icon?: unknown; busy?: boolean; trailingIcon?: unknown };

/** Keep actions equal unless a whole word needs a larger share. */
export function SheetActionFooter({ children }: { children: ReactNode }) {
  const { width, fontScale } = useWindowDimensions();
  const [measuredWidth, setMeasuredWidth] = useState(0);
  const actions = Children.toArray(children);
  const minimums = actions.map((action) => {
    if (!isValidElement<SlotProps>(action) || typeof action.props.label !== 'string') return 44;
    const { label, icon, busy, trailingIcon } = action.props;
    const accessoryWidth = (icon || busy ? 20 + spacing.sm : 0) + (trailingIcon ? 16 + spacing.sm : 0);
    return footerMinimumWidth(label, typography.button.fontSize, fontScale, spacing.lg, accessoryWidth);
  });
  const available = measuredWidth || (width - 2 * spacing.screen);
  const stacked = minimums.reduce((sum, minimum) => sum + minimum, 0) + Math.max(0, actions.length - 1) * spacing.sm > available;

  return <View onLayout={({ nativeEvent }) => setMeasuredWidth(nativeEvent.layout.width)} style={[styles.row, stacked && styles.stacked]}>
    {Children.map(actions, (action, index) => (
      <View style={!stacked && [styles.slot, { minWidth: minimums[index] }]}>{action}</View>
    ))}
  </View>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.sm, alignItems: 'stretch' },
  stacked: { flexDirection: 'column' },
  slot: { flexBasis: 0, flexGrow: 1 },
});
