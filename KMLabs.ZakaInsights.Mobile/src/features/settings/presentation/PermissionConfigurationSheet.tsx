import { LabelledToggle, OutlineButton, Pill } from 'kmlabs.components.reactnative';
import { useState, type ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Toggle } from '../../../shared/components/Toggle';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { AgentCapabilityPermission, AgentOperationPermission, AgentSubAreaPermission } from '../models/AgentToolPermissionsSettings';
import { operationStatus, parentAllowed, type PermissionKind } from '../viewmodels/agentPermissionPresentation';

export function PermissionConfigurationSheet({ capability, saving, disabled, notice, onClose, onParent, onOperation }: {
  capability: AgentCapabilityPermission;
  saving: boolean;
  disabled: boolean;
  notice?: ReactNode;
  onClose: () => void;
  onParent: (areaKey: string, kind: PermissionKind, allowed: boolean) => void;
  onOperation: (areaKey: string, operationKey: string, allowed: boolean) => void;
}) {
  const { colors } = useAppTheme();
  const [expanded, setExpanded] = useState<string>();
  return <BottomSheet visible title={capability.name + ' permissions'} onClose={onClose} dismissible={!saving}
    subtitle="Set access by sub-area, then optionally restrict individual operations.">
    <View style={styles.list}>
      {notice}
      {capability.subAreas.map((area) => <View key={area.key} style={styles.area}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{area.name}</Text>
        {!!area.description && <Text style={[typography.body, { color: colors.muted }]}>{area.description}</Text>}
        <View style={styles.toggles}>
          <LabelledToggle label="Read" disabled={disabled || !area.supportsRead} value={parentAllowed(area, 'read')}
            onChange={(allowed) => onParent(area.key, 'read', allowed)} />
          <LabelledToggle label="Write" disabled={disabled || !area.supportsWrite} value={parentAllowed(area, 'write')}
            onChange={(allowed) => onParent(area.key, 'write', allowed)} />
        </View>
        {area.operations.length ? <OutlineButton disabled={saving}
          label={expanded === area.key ? 'Hide individual operations' : 'Configure ' + area.operations.length + ' operations'}
          onPress={() => setExpanded((current) => current === area.key ? undefined : area.key)} /> : null}
        {expanded === area.key ? <View style={styles.operations}>
          {area.operations.map((operation) => <OperationRow key={operation.key} area={area} operation={operation} disabled={disabled}
            onChange={(allowed) => onOperation(area.key, operation.key, allowed)} />)}
        </View> : null}
      </View>)}
    </View>
  </BottomSheet>;
}

function OperationRow({ area, operation, disabled, onChange }: {
  area: AgentSubAreaPermission; operation: AgentOperationPermission; disabled: boolean; onChange: (allowed: boolean) => void;
}) {
  const { colors } = useAppTheme();
  const parent = parentAllowed(area, operation.kind);
  const status = operationStatus(area, operation);
  return <View style={[styles.operation, { borderColor: colors.border }]}>
    <View style={styles.copy}>
      <Text style={[typography.compactLabel, { color: colors.text }]}>{operation.name}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{operation.description}</Text>
      <Text style={[typography.caption, { color: status === 'Granted' ? colors.positive : colors.muted }]}>{status}</Text>
    </View>
    <View style={styles.operationControls}>
      <Pill compact label={operation.kind === 'read' ? 'Read' : 'Write'} tone="neutral" />
      <Toggle accessibilityLabel={operation.name + ' permission'}
        disabled={disabled || !operation.isSupported || !parent}
        value={operation.isSupported && parent && operation.isEffective} onValueChange={onChange} />
    </View>
  </View>;
}

const styles = StyleSheet.create({
  list: { gap: spacing.lg },
  area: { gap: spacing.sm },
  toggles: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.lg },
  operations: { gap: spacing.sm },
  operation: { alignItems: 'center', borderRadius: radius.md, borderWidth: 1, flexDirection: 'row', gap: spacing.sm, padding: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  operationControls: { alignItems: 'center', gap: spacing.xs },
});
