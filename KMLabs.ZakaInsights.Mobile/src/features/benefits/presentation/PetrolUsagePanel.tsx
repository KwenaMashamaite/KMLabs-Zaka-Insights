import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { Text, View } from 'react-native';
import { CartesianChart } from '../../../shared/charts/CartesianChart';
import { datePosition } from '../../../shared/charts/chartScale';
import { Panel } from '../../../shared/components/Panel';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import { benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { petrolUsageAcrossCards } from '../viewmodels/petrolUsage';
import type { PetrolUsageKind } from '../viewmodels/petrolUsage';

export function PetrolUsagePanel({ card, cards }: { card: PetrolCardBenefit; cards: PetrolCardBenefit[] }) {
  const { colors } = useAppTheme();
  const [kind, setKind] = useWorkspacePosition<PetrolUsageKind>('petrolUsageKind', 'fuel');
  const [scope, setScope] = useWorkspacePosition<'single' | 'all'>('petrolUsageScope', 'single');
  const showAll = scope === 'all' && cards.length > 1;
  const rows = petrolUsageAcrossCards(showAll ? cards : [card], kind);
  const unit = kind === 'fuel' ? 'L' : 'km';
  const format = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 });
  return <View style={{ gap: spacing.md }}>
    <SegmentedTabs<PetrolUsageKind> label="Usage measurement" compact value={kind} onChange={setKind}
      options={[{ value: 'fuel', label: 'Fuel usage' }, { value: 'distance', label: 'Distance' }]} />
    {cards.length > 1 ? <SegmentedTabs<'single' | 'all'> label="Petrol cards to include" compact value={scope}
      onChange={setScope} options={[{ value: 'single', label: 'Selected card' }, { value: 'all', label: 'All imported cards' }]} /> : null}
    {!rows.length ? <FeedbackNotice title="No usage history" message="No readings for this measurement are available for these statements." tone="info" /> :
      <Panel style={{ gap: spacing.md }}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{kind === 'fuel' ? 'Litres fuelled' : 'Kilometres covered'}</Text>
        <CartesianChart points={rows.map((row) => ({ key: row.key, label: benefitStatementMonth(row.month) + (showAll ? '\n' + row.cardLabel.split(' · ').at(-1) : ''),
          detailLabel: [benefitStatementMonth(row.month), showAll ? row.cardLabel : undefined].filter(Boolean).join(' · '),
          position: datePosition(row.month, 'month'), values: [row.reading] }))}
          series={[{ label: kind === 'fuel' ? 'Fuel usage' : 'Distance', color: colors.positive }]}
          unitLabel={kind === 'fuel' ? 'Litres (L)' : 'Distance (km)'}
          formatValue={(reading) => format.format(reading) + ' ' + unit}
          valueLabel="statement values" />
      </Panel>}
  </View>;
}
