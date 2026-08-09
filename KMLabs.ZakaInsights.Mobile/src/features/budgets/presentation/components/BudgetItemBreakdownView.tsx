import { Circle, Svg } from 'react-native-svg';
import { Pressable, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { BudgetChartType } from '../../models/BudgetChartType';
import { BudgetItemBreakdownEntry } from '../../models/BudgetItemBreakdownEntry';
import { formatCurrency, clampPercentage } from '../../viewmodels/budgetFormatting';
import { BudgetStyles } from '../budgetStyles';

interface BudgetItemBreakdownViewProps {
  chartType: BudgetChartType;
  colors: AppColors;
  entries: BudgetItemBreakdownEntry[];
  onChartTypeChange: (value: BudgetChartType) => void;
  styles: BudgetStyles;
  total: number;
}

export function BudgetItemBreakdownView({ chartType, colors, entries, onChartTypeChange, styles, total }: BudgetItemBreakdownViewProps) {
  if (entries.length === 0) {
    return <View style={styles.emptyPanel}><Text style={styles.emptyTitle}>No breakdown available</Text><Text style={styles.emptyCopy}>Matching transactions need names or categories before a breakdown can be shown.</Text></View>;
  }
  return <View style={styles.breakdownCard}><View style={styles.breakdownHeader}><View><Text style={styles.breakdownEyebrow}>TOTAL SPEND</Text><Text style={styles.breakdownTotal}>{formatCurrency(total)}</Text></View></View><View style={styles.chartSwitch}>{(['pie', 'bar'] as BudgetChartType[]).map((value) => <Pressable key={value} onPress={() => onChartTypeChange(value)} style={[styles.chartSwitchItem, chartType === value && styles.chartSwitchItemActive]}><Text style={[styles.chartSwitchText, chartType === value && styles.chartSwitchTextActive]}>{value === 'pie' ? 'Pie chart' : 'Bar graph'}</Text></Pressable>)}</View>{chartType === 'pie' ? <ItemPie colors={colors} entries={entries} styles={styles} total={total} /> : <View style={styles.breakdownList}>{entries.map((entry) => <ItemRow entry={entry} key={entry.name} styles={styles} total={total} />)}</View>}</View>;
}

function ItemPie({ colors, entries, styles, total }: { colors: AppColors; entries: BudgetItemBreakdownEntry[]; styles: BudgetStyles; total: number }) {
  const size = 164;
  const radius = 64;
  const circumference = 2 * Math.PI * radius;
  return <><View style={styles.breakdownRing}><Svg height={size} width={size}><Circle cx={size / 2} cy={size / 2} fill="none" r={radius} stroke={colors.surfaceRaised} strokeWidth="24" /><Circle cx={size / 2} cy={size / 2} fill="none" r={radius} rotation="-90" stroke={colors.action} strokeDasharray={`${circumference} ${circumference}`} strokeWidth="24" /></Svg><View style={styles.breakdownRingCenter}><Text style={styles.breakdownRingCount}>{entries.reduce((sum, entry) => sum + entry.transactionCount, 0)}</Text><Text style={styles.breakdownRingLabel}>transactions</Text></View></View><View style={styles.breakdownList}>{entries.map((entry) => <ItemRow entry={entry} key={entry.name} styles={styles} total={total} />)}</View></>;
}

function ItemRow({ entry, styles, total }: { entry: BudgetItemBreakdownEntry; styles: BudgetStyles; total: number }) {
  const percentage = total > 0 ? entry.amount / total * 100 : 0;
  return <View style={styles.breakdownRow}><View style={styles.breakdownRowHeader}><Text style={styles.breakdownRowName}>{entry.name}</Text><Text style={styles.breakdownRowAmount}>{formatCurrency(entry.amount)}</Text></View><View style={styles.breakdownRowBar}><View style={[styles.breakdownRowBarFill, { width: `${clampPercentage(percentage)}%` }]} /></View><Text style={styles.breakdownRowMeta}>{percentage.toFixed(1)}% · {entry.transactionCount} transactions</Text></View>;
}
