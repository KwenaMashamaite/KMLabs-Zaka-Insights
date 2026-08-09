import { Circle, Line, Polyline, Svg } from 'react-native-svg';
import { Pressable, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { BudgetBreakdownEntry } from '../../models/BudgetBreakdownEntry';
import { BudgetChartType } from '../../models/BudgetChartType';
import { formatCurrency, clampPercentage } from '../../viewmodels/budgetFormatting';
import { BudgetStyles } from '../budgetStyles';

interface BudgetBreakdownViewProps {
  entries: BudgetBreakdownEntry[];
  chartType: BudgetChartType;
  colors: AppColors;
  onChartTypeChange: (value: BudgetChartType) => void;
  title: string;
  total: number;
  styles: BudgetStyles;
}

export function BudgetBreakdownView({ chartType, colors, entries, onChartTypeChange, styles, title, total }: BudgetBreakdownViewProps) {
  const visibleEntries = entries.slice(0, 12);
  if (visibleEntries.length === 0) {
    return <View style={styles.emptyPanel}><Text style={styles.emptyTitle}>No salary allocation yet</Text><Text style={styles.emptyCopy}>Add budget items or import transactions so ZakaInsights can show how this salary is being used.</Text></View>;
  }

  return <View style={styles.bodyGap}>
    <View style={styles.breakdownHeader}><View style={{ flex: 1, marginLeft: 20 }}><Text style={styles.breakdownEyebrow}>{title}</Text><Text style={styles.breakdownTotal}>{formatCurrency(total)}</Text></View></View>
    <View style={styles.chartSwitch}>{(['pie', 'bar'] as BudgetChartType[]).map((value) => <Pressable key={value} onPress={() => onChartTypeChange(value)} style={[styles.chartSwitchItem, chartType === value && styles.chartSwitchItemActive]}><Text style={[styles.chartSwitchText, chartType === value && styles.chartSwitchTextActive]}>{value === 'pie' ? 'Pie' : 'Bar'}</Text></Pressable>)}</View>
    {chartType === 'pie' ? <PieBreakdown colors={colors} entries={visibleEntries} styles={styles} total={total} /> : <BarBreakdown colors={colors} entries={visibleEntries} styles={styles} total={total} />}
  </View>;
}

function PieBreakdown({ colors, entries, styles, total }: { colors: AppColors; entries: BudgetBreakdownEntry[]; styles: BudgetStyles; total: number }) {
  const size = 164;
  const radius = 64;
  const circumference = 2 * Math.PI * radius;
  return <View style={styles.breakdownCard}><View style={styles.breakdownRing}><Svg height={size} width={size}><Circle cx={size / 2} cy={size / 2} fill="none" r={radius} stroke={colors.surfaceRaised} strokeWidth="24" /><Circle cx={size / 2} cy={size / 2} fill="none" r={radius} rotation="-90" stroke={colors.action} strokeDasharray={`${circumference} ${circumference}`} strokeDashoffset={0} strokeWidth="24" /></Svg><View style={styles.breakdownRingCenter}><Text style={styles.breakdownRingCount}>{entries.length}</Text><Text style={styles.breakdownRingLabel}>items</Text></View></View><View style={styles.breakdownList}>{entries.map((entry, index) => { const percentage = total > 0 ? entry.amount / total : 0; return <View key={entry.name} style={styles.breakdownRow}><View style={styles.breakdownRowHeader}><Text style={styles.breakdownRowName}>{entry.name}</Text><Text style={styles.breakdownRowAmount}>{formatCurrency(entry.amount)}</Text></View><View style={styles.breakdownRowBar}><View style={[styles.breakdownRowBarFill, { opacity: Math.max(0.35, 1 - index * 0.045), width: `${clampPercentage(percentage * 100)}%` }]} /></View><Text style={styles.breakdownRowMeta}>{(percentage * 100).toFixed(1)}% of salary{entry.transactionCount > 0 ? ` · ${entry.transactionCount} transactions` : ''}</Text></View>; })}</View></View>;
}

function BarBreakdown({ colors, entries, styles, total }: { colors: AppColors; entries: BudgetBreakdownEntry[]; styles: BudgetStyles; total: number }) {
  const max = Math.max(1, ...entries.map((entry) => entry.amount));
  const chartWidth = 340;
  const chartHeight = 190;
  const points = entries.map((entry, index) => `${20 + (index / Math.max(1, entries.length - 1)) * 300},${170 - (entry.amount / max) * 140}`).join(' ');
  return <View style={styles.chartCard}><View style={styles.chartHeader}><View><Text style={styles.chartEyebrow}>BUDGETED SPEND</Text><Text style={styles.chartTotal}>{formatCurrency(total)}</Text></View><Text style={styles.chartMeta}>{entries.length} items</Text></View><View style={styles.chartPlot}><Text style={[styles.chartAxis, styles.chartAxisTop]}>{formatCurrency(max)}</Text><Text style={[styles.chartAxis, styles.chartAxisBottom]}>R0</Text><Svg height="190" viewBox={`0 0 ${chartWidth} ${chartHeight}`} width="100%"><Line stroke={colors.border} strokeWidth="1" x1="20" x2="320" y1="30" y2="30" /><Line stroke={colors.border} strokeWidth="1" x1="20" x2="320" y1="100" y2="100" /><Line stroke={colors.border} strokeWidth="1" x1="20" x2="320" y1="170" y2="170" /><Polyline fill="none" points={points} stroke={colors.action} strokeWidth="3" /></Svg><View style={styles.chartLabels}>{entries.slice(0, 5).map((entry) => <Text key={entry.name} numberOfLines={1} style={styles.chartLabel}>{entry.name.slice(0, 8)}</Text>)}</View></View></View>;
}
