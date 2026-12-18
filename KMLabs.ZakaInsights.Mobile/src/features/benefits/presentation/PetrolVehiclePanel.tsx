import { Icon } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { Panel } from '../../../shared/components/Panel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { petrolVehicleDetails } from '../viewmodels/petrolVehicle';

export function PetrolVehiclePanel({ statement }: { statement: PetrolCardStatement }) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 320 || fontScale > 1.25;
  const { identity, odometer, usage, hasVehicle } = petrolVehicleDetails(statement);

  const metric = (label: string, value: string | undefined) => <View style={[styles.metric, stacked && styles.metricStacked]}>
    <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
    <Text style={[typography.contentHeading, styles.reading, { color: value === undefined ? colors.muted : colors.text }]}>{value ?? 'Unavailable'}</Text>
  </View>;

  return <View style={styles.stack}>
    {hasVehicle ? <>
      <Panel style={[styles.card, { borderColor: colors.border }]}>
        <View style={styles.vehicleHeader}>
          <View style={styles.vehicleCopy}>
            <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>{identity.name ?? 'Vehicle details'}</Text>
            <View style={styles.registration}>
              <Text style={[typography.body, { color: colors.muted }]}>Registration</Text>
              {identity.registration ? <Text style={[typography.segment, styles.plate, {
                color: colors.text, backgroundColor: colors.surfaceRaised, borderColor: colors.border,
              }]}>{identity.registration}</Text> : <Text style={[typography.body, { color: colors.muted }]}>Unavailable</Text>}
            </View>
          </View>
          <AppArtwork name="vehicle" size={stacked ? 48 : 76} />
        </View>
        <View style={[styles.divided, styles.pair, stacked && styles.stacked, { borderColor: colors.softBorder }]}>
          {metric('Fuel type', identity.fuelType)}
          <View accessible={false} style={[styles.divider, stacked && styles.horizontalDivider, { backgroundColor: colors.softBorder }]} />
          {metric('Tank capacity', identity.tankCapacity)}
        </View>
      </Panel>
      <Panel style={styles.card}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Odometer</Text>
        <View style={[styles.pair, stacked && styles.stacked]}>
          {metric('Opening', odometer.opening)}
          {!stacked && odometer.opening !== undefined && odometer.closing !== undefined
            ? <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={styles.arrow}>
              <Icon name="arrowRight" size={23} color={colors.muted} />
            </View> : null}
          {metric('Closing', odometer.closing)}
        </View>
        <View style={[styles.divided, styles.distance, { borderColor: colors.softBorder }]}>
          <Text style={[typography.body, styles.shrink, { color: colors.muted }]}>Distance travelled</Text>
          <Text style={[typography.contentHeading, styles.reading, styles.shrink, { color: odometer.distanceTravelled === undefined ? colors.muted : colors.informationText }]}>
            {odometer.distanceTravelled ?? 'Unavailable'}
          </Text>
        </View>
      </Panel>
    </> : <FeedbackNotice title="Vehicle details unavailable" message="No vehicle details were reported on this statement." tone="info" />}
    <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Statement usage</Text>
    <View style={[styles.pair, stacked && styles.stacked]}>
      <Panel style={stacked ? undefined : styles.usageCard}>{metric('Fuel added', usage.fuelAdded)}</Panel>
      <Panel style={stacked ? undefined : styles.usageCard}>{metric('Distance covered', usage.distanceCovered)}</Panel>
    </View>
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.lg },
  card: { gap: spacing.lg },
  vehicleHeader: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  vehicleCopy: { flex: 1, minWidth: 0, gap: spacing.sm },
  registration: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  plate: { flexShrink: 1, borderWidth: 1, borderRadius: radius.sm, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs },
  pair: { flexDirection: 'row', gap: spacing.md },
  stacked: { flexDirection: 'column' },
  metric: { flex: 1, minWidth: 0, gap: spacing.xs },
  metricStacked: { flex: 0 },
  divider: { width: StyleSheet.hairlineWidth, alignSelf: 'stretch' },
  horizontalDivider: { width: '100%', height: StyleSheet.hairlineWidth },
  arrow: { justifyContent: 'center' },
  distance: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: spacing.sm },
  divided: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md },
  shrink: { flexShrink: 1 },
  reading: { fontVariant: ['tabular-nums'] },
  usageCard: { flex: 1, minWidth: 0 },
});
