import { Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { petrolVehicleDetails } from '../viewmodels/petrolVehicle';

export function PetrolVehiclePanel({ statement }: { statement: PetrolCardStatement }) {
  const { colors } = useAppTheme();
  const view = petrolVehicleDetails(statement);
  return <View style={{ gap: spacing.md }}>
    {view.hasVehicle ? <Panel style={{ gap: spacing.sm }}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{view.name ?? 'Vehicle details'}</Text>
      {view.details.map(({ label, value }) => <View key={label} style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, justifyContent: 'space-between' }}>
        <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
        <Text style={[typography.compactLabel, { color: colors.text }]}>{value ?? 'Unavailable'}</Text>
      </View>)}
    </Panel> : <FeedbackNotice title="Vehicle details unavailable" message="No vehicle details were reported on this statement." tone="info" />}
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm }}>
      {view.usage.map(({ label, value }) => <Panel key={label} style={{ flexBasis: 140, flexGrow: 1, gap: spacing.xs }}>
        <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
        <Text style={[typography.contentHeading, { color: colors.text }]}>{value ?? 'Unavailable'}</Text>
      </Panel>)}
    </View>
  </View>;
}
