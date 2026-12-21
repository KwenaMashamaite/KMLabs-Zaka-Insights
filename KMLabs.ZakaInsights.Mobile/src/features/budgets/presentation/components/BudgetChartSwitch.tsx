import { Icon } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';

export function BudgetChartSwitch<T extends string>({ title, value, options, onChange }: {
  title: string;
  value: T;
  options: readonly { value: T; label: string; icon: 'bars' | 'horizontal' | 'line' | 'pie' }[];
  onChange: (value: T) => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <View accessibilityRole="tablist" accessibilityLabel={title} style={[styles.switcher, { backgroundColor: colors.surface, borderColor: colors.border }]}>
    {options.map((option) => {
      const selected = option.value === value;
      const iconColor = selected ? colors.informationText : colors.muted;
      return <Pressable key={option.value} accessibilityRole="tab" accessibilityLabel={option.label} accessibilityState={{ selected }}
        onPress={() => { interact(); onChange(option.value); }} style={({ pressed }) => [styles.option, selected && {
          backgroundColor: colors.surfaceRaised, borderColor: colors.feedback.info.border,
        }, pressed && styles.pressed]}>
        {option.icon === 'line' || option.icon === 'horizontal' ? <Svg width={18} height={18} viewBox="0 0 24 24" accessible={false}>
          <Path d={option.icon === 'line' ? 'm3 18 6-8 5 4 7-9' : 'M3 6h17M3 12h12M3 18h7'} stroke={iconColor} strokeWidth={1.7} strokeLinecap="round" strokeLinejoin="round" fill="none" />
        </Svg> : <Icon name={option.icon === 'pie' ? 'budgets' : 'barChart'} color={iconColor} size={18} />}
        <Text style={[typography.segment, styles.label, { color: selected ? colors.text : colors.muted }]}>{option.label}</Text>
      </Pressable>;
    })}
  </View>;
}

const styles = StyleSheet.create({
  switcher: { flexDirection: 'row', borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.xs, gap: spacing.xs },
  option: { flex: 1, minWidth: 0, alignItems: 'center', justifyContent: 'center', flexDirection: 'row', flexWrap: 'wrap',
    minHeight: 44, padding: spacing.xs, gap: spacing.xs, borderRadius: radius.sm, borderWidth: StyleSheet.hairlineWidth, borderColor: 'transparent' },
  label: { flexShrink: 1, textAlign: 'center' },
  pressed: { opacity: 0.78 },
});
