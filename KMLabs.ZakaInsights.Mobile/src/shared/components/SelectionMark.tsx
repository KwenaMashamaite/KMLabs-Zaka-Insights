import { StyleSheet, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius } from '../../theme/layoutTokens';
import { ControlIcon } from './ControlIcon';

interface SelectionMarkProps {
  selected: boolean;
  multiple?: boolean;
}

/** Draws the state only; the parent pressable owns the role and interaction. */
export function SelectionMark({ selected, multiple = false }: SelectionMarkProps) {
  const { colors } = useAppTheme();
  const ink = selected ? colors.text : colors.muted;
  return (
    <View accessible={false} accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
      pointerEvents="none" style={[styles.mark, multiple ? styles.checkbox : styles.radio, { borderColor: ink }]}>
      {selected ? (multiple
        ? <ControlIcon name="check" color={ink} size={14} />
        : <View style={[styles.dot, { backgroundColor: ink }]} />) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  mark: { alignItems: 'center', justifyContent: 'center', width: 22, height: 22, flexShrink: 0, borderWidth: 2 },
  radio: { borderRadius: 11 },
  checkbox: { borderRadius: radius.sm },
  dot: { width: 10, height: 10, borderRadius: 5 },
});
