import { useState } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { SelectionMark } from 'kmlabs.components.reactnative';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { Panel } from '../../../../shared/components/Panel';
import { SelectField } from '../../../../shared/components/SelectField';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { BudgetChartType } from '../../models/BudgetChartType';
import type { SpendView } from '../../viewmodels/budgetWorkspaceData';
import { spendOptions } from '../../viewmodels/budgetBreakdownPresentation';

const charts = [
  { value: 'bar', label: 'Bar graph', path: 'M3 12h4v9H3zM10 3h4v18h-4zM17 8h4v13h-4z' },
  { value: 'pie', label: 'Pie chart', path: 'M11 2a10 10 0 1 0 11 11H11zM13 2v9h9a10 10 0 0 0-9-9z' },
] as const;

interface BudgetBreakdownControlsProps {
  mode: SpendView;
  chartType: BudgetChartType;
  onModeChange: (value: SpendView) => void;
  onChartTypeChange: (value: BudgetChartType) => void;
}

export function BudgetBreakdownControls({ mode, chartType, onModeChange, onChartTypeChange }: BudgetBreakdownControlsProps) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const [open, setOpen] = useState(false);
  const selected = spendOptions.find((item) => item.value === mode);
  const stacked = width < 340 || fontScale > 1.5;

  return <>
    <View style={[styles.toolbar, stacked && styles.stacked]}>
      <View style={styles.trigger}>
        <SelectField label="Spend view" value={selected?.label ?? ''} expanded={open} onPress={() => setOpen(true)} />
      </View>
      <View accessibilityRole="radiogroup" accessibilityLabel="Chart type"
        style={[styles.chartGroup, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}>
        {charts.map(({ value, label, path }) => (
          <Pressable key={value} accessibilityLabel={label} accessibilityRole="radio"
            accessibilityState={{ checked: chartType === value }} onPress={() => onChartTypeChange(value)}
            style={({ pressed }) => [styles.chartButton, {
              opacity: pressed ? 0.72 : 1,
              borderColor: chartType === value ? colors.feedback.info.border : 'transparent',
              backgroundColor: chartType === value ? colors.informationSurface : 'transparent',
            }]}>
            <Svg width={22} height={22} viewBox="0 0 24 24" accessible={false}>
              <Path d={path} fill={chartType === value ? colors.informationText : colors.muted} />
            </Svg>
          </Pressable>
        ))}
      </View>
    </View>
    <BottomSheet visible={open} title="Spend view" onClose={() => setOpen(false)}>
      <View accessibilityRole="radiogroup" style={styles.options}>
        {spendOptions.map(({ value, label, description, icon }) => (
          <Pressable key={value} accessibilityRole="radio" accessibilityLabel={label}
            accessibilityHint={description} accessibilityState={{ checked: mode === value }}
            onPress={() => { onModeChange(value); setOpen(false); }}
            style={({ pressed }) => ({ opacity: pressed ? 0.78 : 1 })}>
            <Panel style={[styles.option, mode === value && { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}>
              <AppArtwork name={icon} size={36} />
              <View style={styles.optionCopy}>
                <Text style={[typography.segment, { color: mode === value ? colors.informationText : colors.text }]}>{label}</Text>
                <Text style={[typography.body, { color: colors.muted }]}>{description}</Text>
              </View>
              <SelectionMark selected={mode === value} />
            </Panel>
          </Pressable>
        ))}
      </View>
    </BottomSheet>
  </>;
}

const styles = StyleSheet.create({
  toolbar: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  stacked: { flexDirection: 'column', alignItems: 'stretch' },
  trigger: { flexGrow: 1, flexShrink: 1 },
  chartGroup: { flexDirection: 'row', borderWidth: 1, borderRadius: radius.md, padding: 3, gap: 2, alignSelf: 'flex-end' },
  chartButton: { width: 44, minHeight: 46, borderRadius: radius.sm, borderWidth: 1, alignItems: 'center', justifyContent: 'center' },
  options: { gap: spacing.sm },
  option: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  optionCopy: { flex: 1, gap: spacing.xs },
});
