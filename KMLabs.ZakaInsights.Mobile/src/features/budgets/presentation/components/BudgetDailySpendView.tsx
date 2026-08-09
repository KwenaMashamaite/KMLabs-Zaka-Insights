import { Line, Polyline, Rect, Svg } from 'react-native-svg';
import { Pressable, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { BudgetChartType } from '../../models/BudgetChartType';
import { BudgetDailySpendPoint } from '../../models/BudgetDailySpendPoint';
import { formatCurrency, formatShortDate } from '../../viewmodels/budgetFormatting';
import { BudgetStyles } from '../budgetStyles';

interface BudgetDailySpendViewProps {
  chartType: BudgetChartType;
  colors: AppColors;
  onChartTypeChange: (value: BudgetChartType) => void;
  points: BudgetDailySpendPoint[];
  styles: BudgetStyles;
  total: number;
  transactionCount: number;
}

export function BudgetDailySpendView({ chartType, colors, onChartTypeChange, points, styles, total, transactionCount }: BudgetDailySpendViewProps) {
  const max = Math.max(1, ...points.map((point) => point.amount));
  return <View style={styles.bodyGap}><View style={styles.chartSwitch}>{(['bar', 'pie'] as BudgetChartType[]).map((value) => <Pressable key={value} onPress={() => onChartTypeChange(value)} style={[styles.chartSwitchItem, chartType === value && styles.chartSwitchItemActive]}><Text style={[styles.chartSwitchText, chartType === value && styles.chartSwitchTextActive]}>{value === 'bar' ? 'Bar graph' : 'Movement'}</Text></Pressable>)}</View>{points.length === 0 ? <View style={styles.emptyPanel}><Text style={styles.emptyTitle}>No matching transactions</Text><Text style={styles.emptyCopy}>Adjust the budget rules or date range to include spending.</Text></View> : <View style={styles.chartCard}><View style={styles.chartHeader}><View><Text style={styles.chartEyebrow}>DAILY SPEND</Text><Text style={styles.chartTotal}>{formatCurrency(total)}</Text></View><Text style={styles.chartMeta}>{transactionCount} transactions</Text></View><View style={styles.chartPlot}><Text style={[styles.chartAxis, styles.chartAxisTop]}>{formatCurrency(max)}</Text><Text style={[styles.chartAxis, styles.chartAxisBottom]}>R0</Text><Svg height="190" viewBox="0 0 340 190" width="100%"><Line stroke={colors.border} strokeWidth="1" x1="18" x2="320" y1="30" y2="30" /><Line stroke={colors.border} strokeWidth="1" x1="18" x2="320" y1="100" y2="100" /><Line stroke={colors.border} strokeWidth="1" x1="18" x2="320" y1="170" y2="170" />{chartType === 'bar' ? points.map((point, index) => <Rect fill={colors.action} height={(point.amount / max) * 140} key={point.date} rx="4" width={Math.max(12, 260 / Math.max(1, points.length))} x={20 + (index / Math.max(1, points.length - 1)) * 280} y={170 - (point.amount / max) * 140} />) : <Polyline fill="none" points={points.map((point, index) => `${20 + (index / Math.max(1, points.length - 1)) * 280},${170 - (point.amount / max) * 140}`).join(' ')} stroke={colors.action} strokeLinecap="round" strokeLinejoin="round" strokeWidth="3" />}</Svg><View style={styles.chartLabels}>{points.filter((_, index) => index === 0 || index === points.length - 1 || index % Math.max(1, Math.floor(points.length / 4)) === 0).map((point) => <Text key={point.date} style={styles.chartLabel}>{formatShortDate(point.date)}</Text>)}</View></View></View>}</View>;
}
