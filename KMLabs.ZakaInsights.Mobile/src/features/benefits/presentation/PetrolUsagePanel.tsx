import { Icon } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { Panel } from '../../../shared/components/Panel';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { petrolUsageAxisLabel, petrolUsageComparison, petrolUsageDifference, petrolUsageNumber, petrolUsageRange,
  petrolUsageStatements, petrolUsageUnits, petrolUsageValue, type PetrolUsageView, type PetrolUsageKind } from '../viewmodels/petrolUsage';
import { PetrolUsagePlot } from './PetrolUsagePlot';

const measurements = {
  fuel: { title: 'Fuel added', icon: 'fuel' },
  distance: { title: 'Distance covered', icon: 'vehicle' },
} as const;

interface PetrolUsagePanelProps {
  card: PetrolCardBenefit;
  cards: PetrolCardBenefit[];
  statement: PetrolCardStatement;
}

export function PetrolUsagePanel({ card, cards, statement }: PetrolUsagePanelProps) {
  const { colors, themeMode } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const compactTable = width < 350 || fontScale > 1.25;
  const recordInteraction = useSessionInteraction();
  const [kind, setKind] = useWorkspacePosition<PetrolUsageView>('petrolUsageKind', 'fuel');
  const [scope, setScope] = useWorkspacePosition<'single' | 'all'>('petrolUsageScope', 'single');
  const [expanded, setExpanded] = useWorkspacePosition<Partial<Record<PetrolUsageView, boolean>>>('petrolUsageValues', {});
  const showAll = kind === 'history' && scope === 'all' && cards.length > 1;
  const rows = kind === 'history' ? petrolUsageStatements(showAll ? cards : [card]) : petrolUsageComparison(card, statement);
  const showValues = expanded[kind] === true;
  const previousColor = themeMode === 'dark' ? '#B3ACD3' : '#73669A';
  const currentColor = colors.informationText;
  const inkFor = (metric: PetrolUsageKind, index: number) =>
    kind === 'history' ? metric === 'fuel' ? previousColor : currentColor : index === rows.length - 1 ? currentColor : previousColor;
  const spansYears = rows[0]?.month.slice(0, 4) !== rows.at(-1)?.month.slice(0, 4);
  const labelFor = (month: string) => benefitStatementMonth(month) || month;
  const pointLabel = (index: number) => {
    const row = rows[index];
    const month = kind === 'history' ? petrolUsageAxisLabel(row.month, spansYears) : labelFor(row.month);
    return showAll ? month + '\n' + row.cardLabel.split(' · ').at(-1) : month;
  };
  const plot = (metric: PetrolUsageKind) => <PetrolUsagePlot
    points={rows.map((row, index) => ({ key: row.key, label: pointLabel(index), value: row[metric], color: inkFor(metric, index) }))}
    showAxis={kind !== 'history'}
    formatTick={(value) => petrolUsageValue(metric, value)}
    formatValue={(value) => kind === 'history' ? petrolUsageNumber.format(value) : petrolUsageValue(metric, value)} />;

  return <View style={styles.stack}>
    <SegmentedTabs<PetrolUsageView> label="Usage measurement" compact value={kind}
      onChange={(next) => { recordInteraction(); setKind(next); }}
      options={[{ value: 'fuel', label: 'Fuel usage' }, { value: 'distance', label: 'Distance' }, { value: 'history', label: 'History' }]} />
    {kind === 'history' && cards.length > 1 ? <SegmentedTabs<'single' | 'all'> label="Petrol cards to include" compact value={scope}
      onChange={(next) => { recordInteraction(); setScope(next); }} options={[{ value: 'single', label: 'Selected card' }, { value: 'all', label: 'All cards' }]} /> : null}
    {!rows.length ? <FeedbackNotice title="No usage history" message="No statements are available for these cards." tone="info" /> :
      <Panel style={styles.stack}>
        {kind === 'history' ? <>
          <View style={styles.range}>
            <Text accessibilityRole="header" style={[typography.sectionTitle, styles.flex, { color: colors.text }]}>{petrolUsageRange(rows)}</Text>
            <Text style={[typography.body, { color: colors.muted }]}>{rows.length} {rows.length === 1 ? 'statement' : 'statements'}</Text>
          </View>
          {(['fuel', 'distance'] as const).map((metric, index) => <View key={metric} style={[styles.stack, index > 0 && styles.divided, { borderColor: colors.softBorder }]}>
            <View style={styles.inline}>
              <AppArtwork name={measurements[metric].icon} size={29} />
              <Text accessibilityRole="header" style={[typography.contentHeading, styles.flex, { color: colors.text }]}>
                {measurements[metric].title} ({petrolUsageUnits[metric]})
              </Text>
            </View>
            {plot(metric)}
          </View>)}
        </> : <>
          <View style={styles.inline}>
            <View style={styles.flex}>
              <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>{measurements[kind].title}</Text>
              <Text style={[typography.body, { color: colors.muted }]}>{petrolUsageDifference(rows, kind)}</Text>
            </View>
            <AppArtwork name={measurements[kind].icon} size={46} />
          </View>
          {plot(kind)}
        </>}
        <View style={[styles.rule, { borderColor: colors.softBorder }]}>
          <Pressable accessibilityRole="button" accessibilityLabel="Statement values" accessibilityState={{ expanded: showValues }}
            onPress={() => { recordInteraction(); setExpanded((current) => ({ ...current, [kind]: !showValues })); }}
            style={({ pressed }) => [styles.inline, styles.disclosure, pressed && styles.pressed]}>
            <AppArtwork name="calendar" size={26} />
            <Text style={[typography.contentHeading, styles.flex, { color: colors.text }]}>Statement values</Text>
            <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
              <Icon name={showValues ? 'chevronUp' : 'chevronDown'} color={colors.informationText} size={20} />
            </View>
          </Pressable>
          {showValues ? <View>
            {kind === 'history' && !compactTable ? <View style={[styles.valueRow, { borderColor: colors.softBorder }]}>
              <Text style={[typography.body, styles.monthColumn, { color: colors.muted }]}>Month</Text>
              <Text style={[typography.body, styles.valueColumn, { color: colors.muted }]}>Fuel added</Text>
              <Text style={[typography.body, styles.valueColumn, { color: colors.muted }]}>Distance</Text>
            </View> : null}
            {(kind === 'history' ? [...rows].reverse() : rows).map((row, index) => {
              const month = labelFor(row.month) + (showAll ? '\n' + row.cardLabel : '');
              if (kind !== 'history') return <View key={row.key} style={[styles.valueRow, { borderColor: colors.softBorder }]}>
                <View accessible={false} style={[styles.swatch, { backgroundColor: inkFor(kind, index) }]} />
                <Text style={[typography.body, styles.flex, { color: colors.text }]}>{month}</Text>
                <Text style={[typography.segment, styles.numeric, { color: colors.text }]}>{petrolUsageValue(kind, row[kind])}</Text>
              </View>;
              return <View key={row.key} style={[styles.valueRow, compactTable && styles.compactRow, { borderColor: colors.softBorder }]}>
                <Text style={[typography.body, !compactTable && styles.monthColumn, { color: colors.text }]}>{month}</Text>
                <Text accessibilityLabel={'Fuel added, ' + petrolUsageValue('fuel', row.fuel)}
                  style={[typography.segment, !compactTable && styles.valueColumn, styles.numeric, { color: colors.text }]}>
                  {compactTable ? 'Fuel added: ' : ''}{petrolUsageValue('fuel', row.fuel)}
                </Text>
                <Text accessibilityLabel={'Distance covered, ' + petrolUsageValue('distance', row.distance)}
                  style={[typography.segment, !compactTable && styles.valueColumn, styles.numeric, { color: colors.text }]}>
                  {compactTable ? 'Distance: ' : ''}{petrolUsageValue('distance', row.distance)}
                </Text>
              </View>;
            })}
          </View> : null}
        </View>
      </Panel>}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  inline: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  range: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', gap: spacing.sm },
  flex: { flex: 1, minWidth: 0, gap: spacing.xs },
  divided: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md },
  rule: { borderTopWidth: StyleSheet.hairlineWidth },
  disclosure: { minHeight: 46, paddingVertical: spacing.sm },
  pressed: { opacity: 0.72 },
  valueRow: { borderTopWidth: StyleSheet.hairlineWidth, flexDirection: 'row', alignItems: 'center', paddingVertical: spacing.md, gap: spacing.sm },
  compactRow: { flexDirection: 'column', alignItems: 'flex-start', gap: spacing.xs },
  swatch: { width: 10, height: 10, borderRadius: radius.sm },
  monthColumn: { flex: 1.25, minWidth: 0 },
  valueColumn: { flex: 1, minWidth: 0, textAlign: 'right' },
  numeric: { flexShrink: 1, fontVariant: ['tabular-nums'] },
});
