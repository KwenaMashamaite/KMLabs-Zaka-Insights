import { useState } from 'react';
import { ScrollView, Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { petrolUsageHistory } from '../viewmodels/petrolUsage';
import type { PetrolUsageKind } from '../viewmodels/petrolUsage';

export function PetrolUsagePanel({ statements }: { statements: PetrolCardStatement[] }) {
  const { colors } = useAppTheme();
  const [kind, setKind] = useState<PetrolUsageKind>('fuel');
  const rows = petrolUsageHistory(statements, kind);
  const max = Math.max(1, ...rows.map(({ reading }) => reading));
  const unit = kind === 'fuel' ? 'L' : 'km';
  const format = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: kind === 'fuel' ? 2 : 0 });
  return <View style={{ gap: spacing.md }}>
    <SegmentedTabs<PetrolUsageKind> label="Usage measurement" compact value={kind} onChange={setKind}
      options={[{ value: 'fuel', label: 'Fuel usage' }, { value: 'distance', label: 'Distance' }]} />
    {!rows.length ? <FeedbackNotice title="No usage history" message="No readings for this measurement are available for these statements." tone="info" /> :
      <Panel style={{ gap: spacing.md }}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{kind === 'fuel' ? 'Litres fuelled' : 'Kilometres covered'}</Text>
        <ScrollView horizontal contentContainerStyle={{ alignItems: 'flex-end', gap: spacing.md }}>
          {rows.map((row) => <View key={row.id} style={{ alignItems: 'center', gap: spacing.xs }}>
            <Text style={[typography.caption, { color: colors.text }]}>{format.format(row.reading)} {unit}</Text>
            <View style={{ height: Math.max(2, row.reading / max * 90), width: 22, backgroundColor: row.reading === 0 ? colors.border : colors.positive, borderRadius: 4 }} />
            <Text style={[typography.caption, { color: colors.muted }]}>{benefitStatementMonth(row.month)}</Text>
          </View>)}
        </ScrollView>
      </Panel>}
  </View>;
}
