import { Icon, InformationHelp } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { ChartTrack } from '../../../../shared/charts/ChartTrack';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { LedgerGraphPoint } from '../../viewmodels/ledgerGraphSeries';
import type { TransactionSummary } from '../../models/TransactionSummary';
import { formatMoney } from '../../viewmodels/transactionFormatting';
import { categoryShare, signedSummaryMoney, summaryTotals } from '../../viewmodels/transactionSummaryPresentation';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

export function LedgerFlowCard({ summaries, compact }: { summaries: TransactionSummary[]; compact: boolean }) {
  const { colors } = useAppTheme();
  const totals = summaryTotals(summaries);
  const maximum = Math.max(totals.income ?? 0, totals.spending ?? 0);
  const rows: { icon: AppArtworkName; title: string; value: number | null; color?: string }[] = [
    { icon: 'moneyIn', title: 'Money in', value: totals.income, color: colors.positive },
    { icon: 'moneyOut', title: 'Money out', value: totals.spending, color: colors.informationText },
    { icon: 'bankFees', title: 'Fees', value: totals.fees },
  ];
  return <Panel style={styles.stack}>
    <View style={styles.headline}>
      <View style={styles.row}>
        <Text style={[typography.body, { color: colors.muted }]}>Net movement</Text>
        {compact ? <InformationHelp subject="net movement" document={{ title: 'Net movement',
          introduction: 'Net movement is money in minus money out, before fees.' }} /> : null}
      </View>
      <Text accessibilityRole="header" style={[styles.hero, { color: totals.net !== null && totals.net > 0
        ? colors.positive : totals.net !== null && totals.net < 0 ? colors.error : colors.text }]}>{signedSummaryMoney(totals.net)}</Text>
    </View>
    {rows.map(({ icon, title, value, color }, index) => <View key={title}
      style={[styles.flowItem, (compact || index !== 1) && styles.rule, { borderColor: colors.softBorder }]}>
      <View style={styles.row}>
        <AppArtwork name={icon} size={25} />
        <Text style={[typography.body, styles.name, { color: colors.text }]}>{title}</Text>
        <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(value)}</Text>
      </View>
      {!compact && color && value != null && maximum > 0 ? <ChartTrack percent={100 * value / maximum} color={color} /> : null}
    </View>)}
    {!compact ? <View style={[styles.note, styles.rule, { borderColor: colors.softBorder }]}>
      <Icon name="info" size={16} color={colors.informationText} />
      <Text style={[typography.caption, styles.noteCopy, { color: colors.muted }]}>Net movement is money in minus money out, before fees.</Text>
    </View> : null}
  </Panel>;
}

const totalLabels = { income: 'Total money in', spending: 'Total money out', fees: 'Total fees' } as const;

export function LedgerCategoryCard({ kind, points, total, onViewAll }: {
  kind: keyof typeof totalLabels;
  points: LedgerGraphPoint[];
  total: number | null;
  onViewAll?: () => void;
}) {
  const { colors, themeMode } = useAppTheme();
  const { iconFor } = useCategoryIconPreferences();
  const color = kind === 'fees' ? (themeMode === 'dark' ? '#b0afe8' : '#55538f') : kind === 'income' ? colors.positive : colors.informationText;
  const preview = Boolean(onViewAll);

  return <Panel style={styles.stack}>
    {preview ? <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Top spending categories</Text> : <>
      <View style={styles.headline}>
        <Text style={[typography.body, { color: colors.muted }]}>{totalLabels[kind]}</Text>
        <Text accessibilityRole="header" style={[styles.hero, { color: colors.text }]}>{formatMoney(total)}</Text>
      </View>
      <View style={styles.row}>
        <Text style={[typography.caption, styles.name, { color: colors.muted }]}>Category</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>Amount and share</Text>
      </View>
    </>}
    {points.map(({ label, values }, index) => {
      const amount = Math.abs(values[0]);
      const share = categoryShare(amount, total);
      return <View key={label + ':' + index} style={[styles.category, !preview && styles.rule, { borderColor: colors.softBorder }]}>
        <View style={styles.row}>
          <TransactionCategoryArtwork category={label} icon={iconFor(label)} size={27} />
          <Text style={[typography.body, styles.name, { color: colors.text }]}>{label}</Text>
          <View style={styles.share}>
            <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(amount)}</Text>
            {share && !preview ? <Text style={[typography.caption, styles.alignRight, { color }]}>{share.label}</Text> : null}
          </View>
        </View>
        {share ? <View style={styles.categoryTrack}><ChartTrack percent={share.percent} color={color} /></View> : null}
      </View>;
    })}
    {onViewAll ? <View style={[styles.rule, { borderColor: colors.softBorder }]}>
      <ActionButton label="View all spending categories" variant="text" trailingContent={(c) => <Icon name="arrowRight" size={17} color={c} />}
        onPress={onViewAll} />
    </View> : null}
  </Panel>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  headline: { gap: spacing.xs },
  hero: { ...typography.display, fontVariant: ['tabular-nums'] },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  name: { flex: 1, minWidth: 0 },
  amount: { ...typography.segment, fontVariant: ['tabular-nums'], textAlign: 'right', flexShrink: 1 },
  share: { alignItems: 'flex-end', maxWidth: '48%', flexShrink: 1, gap: spacing.xs },
  alignRight: { textAlign: 'right' },
  rule: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md },
  flowItem: { gap: spacing.sm },
  category: { gap: spacing.sm },
  categoryTrack: { marginStart: 35 },
  note: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm },
  noteCopy: { flex: 1, minWidth: 0 },
});
