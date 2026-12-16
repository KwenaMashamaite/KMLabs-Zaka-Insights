import { OutlineButton, Panel, Pill, SettingRow } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { Toggle } from '../../../shared/components/Toggle';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { AgentCapabilityPermission } from '../models/AgentToolPermissionsSettings';
import { capabilityAccessLabel, coarsePermission, parentAllowed, type PermissionKind } from '../viewmodels/agentPermissionPresentation';

export function PermissionCapabilityCard({ capability, disabled, onConfigure, onChange }: {
  capability: AgentCapabilityPermission;
  disabled: boolean;
  onConfigure: () => void;
  onChange: (kind: PermissionKind, allowed: boolean) => void;
}) {
  const { colors } = useAppTheme();
  const customRules = capability.accessLevel === 'Custom'
    ? capability.subAreas.filter((area) => parentAllowed(area, 'read') || parentAllowed(area, 'write')) : [];

  return <Panel style={styles.card}>
    <View style={styles.header}>
      <View style={styles.copy}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{capability.name}</Text>
        <Text style={[typography.body, { color: colors.muted }]}>{capability.description}</Text>
      </View>
      <Pill label={capabilityAccessLabel(capability.accessLevel)} tone={capability.accessLevel === 'None' ? 'neutral' : 'selected'} />
    </View>
    {customRules.length ? <View>
      {customRules.map((area) => <Text key={area.key} style={[typography.caption, { color: colors.muted }]}>
        {area.name}: {[parentAllowed(area, 'read') && 'Read', parentAllowed(area, 'write') && 'Write'].filter(Boolean).join(' + ')}
      </Text>)}
    </View> : null}
    {(['read', 'write'] as const).map((kind) => {
      const state = coarsePermission(capability, kind);
      const label = kind === 'read' ? 'Read access' : 'Write access';
      return <SettingRow key={kind} label={label}
        hint={state === 'unsupported' ? 'This access is unavailable for your account.' : undefined}>
        <Toggle accessibilityLabel={capability.name + ' ' + label.toLowerCase()} value={state === 'on'}
          disabled={disabled || state === 'unsupported'} onValueChange={(allowed) => onChange(kind, allowed)} />
      </SettingRow>;
    })}
    {capability.subAreas.some((area) => area.operations.length > 0) ? <OutlineButton disabled={disabled}
      label="Configure sub-areas" onPress={onConfigure} /> : null}
  </Panel>;
}

const styles = StyleSheet.create({
  card: { gap: spacing.md },
  header: { alignItems: 'flex-start', flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  copy: { flex: 1, minWidth: 130, gap: spacing.xs },
});
