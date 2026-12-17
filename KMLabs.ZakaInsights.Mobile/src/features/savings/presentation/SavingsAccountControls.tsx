import { Pressable, StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { SelectionMark } from '../../../shared/components/SelectionMark';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { SavingsAccount } from '../models/SavingsAccount';

function SavingsScopeIcon({ provider }: { provider?: string }) {
  return provider ? <BankProviderIcon provider={provider} /> : <AppArtwork name="accounts" size={30} />;
}

export function SavingsAccountTrigger({ account, label = 'Account', value, onPress, expanded, disabled = false, compact = false }: {
  account?: SavingsAccount; label?: string; value: string; onPress: () => void;
  expanded?: boolean; disabled?: boolean; compact?: boolean;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return (
    <View style={styles.field}>
      {!compact ? <Text style={[typography.compactLabel, { color: colors.muted }]}>{label}</Text> : null}
      <Pressable accessibilityRole="button" accessibilityLabel={label + ', ' + value}
        accessibilityState={{ disabled, expanded }} disabled={disabled}
        onPress={() => { recordInteraction(); onPress(); }}
        style={({ pressed }) => [styles.trigger, { backgroundColor: colors.surface, borderColor: colors.border },
          (pressed || disabled) && styles.pressed]}>
        <SavingsScopeIcon provider={account?.provider} />
        <Text style={[typography.input, styles.copy, { color: colors.text }]}>{value}</Text>
        <ControlIcon name="chevron-down" color={colors.muted} size={18} />
      </Pressable>
    </View>
  );
}

export function SavingsAccountOption({ account, title, detail, selected, onPress }: {
  account?: SavingsAccount; title: string; detail: string; selected: boolean; onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return (
    <Pressable accessibilityLabel={title + ', ' + detail} accessibilityRole="radio"
      accessibilityState={{ checked: selected }}
      onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => pressed && styles.pressed}>
      <Panel variant={selected ? 'selected' : 'default'} style={styles.option}>
        <SavingsScopeIcon provider={account?.provider} />
        <View style={styles.copy}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{detail}</Text>
        </View>
        <SelectionMark selected={selected} />
      </Panel>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  field: { gap: spacing.xs },
  trigger: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, minHeight: 52,
    borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.sm },
  option: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm, minHeight: 52, padding: spacing.md },
  copy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  pressed: { opacity: 0.78 },
});
