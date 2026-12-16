import { useState } from 'react';
import { ScrollView, Text, View } from 'react-native';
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
  const [kind, setKind] = useState<PetrolUsageKind>('fuel');
  const [scope, setScope] = useState<'single' | 'all'>('single');
  const showAll = scope === 'all' && cards.length > 1;
  const rows = petrolUsageAcrossCards(showAll ? cards : [card], kind);
  const max = Math.max(1, ...rows.map(({ reading }) => reading));
  const unit = kind === 'fuel' ? 'L' : 'km';
  const format = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: kind === 'fuel' ? 2 : 0 });
  return <View style={{ gap: spacing.md }}>
    <SegmentedTabs<PetrolUsageKind> label="Usage measurement" compact value={kind} onChange={setKind}
      options={[{ value: 'fuel', label: 'Fuel usage' }, { value: 'distance', label: 'Distance' }]} />
    {cards.length > 1 ? <SegmentedTabs<'single' | 'all'> label="Petrol cards to include" compact value={scope}
      onChange={setScope} options={[{ value: 'single', label: 'Selected card' }, { value: 'all', label: 'All imported cards' }]} /> : null}
    {!rows.length ? <FeedbackNotice title="No usage history" message="No readings for this measurement are available for these statements." tone="info" /> :
      <Panel style={{ gap: spacing.md }}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{kind === 'fuel' ? 'Litres fuelled' : 'Kilometres covered'}</Text>
        <ScrollView horizontal contentContainerStyle={{ alignItems: 'flex-end', gap: spacing.md }}>
          {rows.map((row) => <View key={row.key} accessible accessibilityLabel={[benefitStatementMonth(row.month), showAll ? row.cardLabel : undefined, format.format(row.reading) + ' ' + unit].filter(Boolean).join(', ')} style={{ alignItems: 'center', gap: spacing.xs }}>
            <Text style={[typography.caption, { color: colors.text }]}>{format.format(row.reading)} {unit}</Text>
            <View style={{ height: Math.max(2, row.reading / max * 90), width: 22, backgroundColor: row.reading === 0 ? colors.border : colors.positive, borderRadius: 4 }} />
            <Text style={[typography.caption, { color: colors.muted }]}>{benefitStatementMonth(row.month)}</Text>
            {showAll ? <Text style={[typography.caption, { color: colors.muted }]}>{row.cardLabel}</Text> : null}
          </View>)}
        </ScrollView>
      </Panel>}
  </View>;
}
