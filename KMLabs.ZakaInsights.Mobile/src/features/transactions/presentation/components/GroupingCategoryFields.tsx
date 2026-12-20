import { useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon, type ControlIconName } from '../../../../shared/components/ControlIcon';
import { FieldFrame } from '../../../../shared/components/FieldFrame';
import { Panel } from '../../../../shared/components/Panel';
import { SelectionMark } from '../../../../shared/components/SelectionMark';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { GroupingCategoryRuleInput } from '../../models/GroupingCategoryRule';
import { groupingMatchNames } from '../../viewmodels/groupingCategoryDraft';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

export interface GroupingChoiceOption {
  value: string;
  label: string;
  group?: string;
  hint?: string;
  provider?: string;
  icon?: string;
  controlIcon?: ControlIconName;
}

export function GroupingPickerField({ label, value, icon, categoryArtwork = false, provider, hint, disabled = false, onPress }: {
  label: string; value: string; icon?: string; categoryArtwork?: boolean; provider?: string; hint?: string; disabled?: boolean; onPress?: () => void;
}) {
  const { colors } = useAppTheme();
  const [focused, setFocused] = useState(false);
  const recordInteraction = useSessionInteraction();
  const content = (
    <>
      {hint ? (
        <View style={styles.hint}>
          <Text style={[typography.caption, { color: colors.text, fontWeight: '700' }]}>{label}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{hint}</Text>
        </View>
      ) : null}
      <FieldFrame label={hint ? undefined : label} focused={focused} disabled={disabled}>
        <View style={styles.row}>
          {provider ? <BankProviderIcon provider={provider} /> : icon || categoryArtwork ? <TransactionCategoryArtwork category={value} icon={icon} /> : null}
          <Text style={[typography.input, styles.copy, { color: colors.text }]}>{value}</Text>
          {onPress ? <ControlIcon name="chevron-down" color={colors.muted} size={18} /> : null}
        </View>
      </FieldFrame>
    </>
  );
  if (!onPress) return content;
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label + ', ' + value}
      accessibilityState={{ disabled }} disabled={disabled}
      onFocus={() => setFocused(true)} onBlur={() => setFocused(false)}
      onPress={() => { recordInteraction(); onPress(); }}>
      {content}
    </Pressable>
  );
}

export function GroupingChoiceRow({ option, selected, multiple, disabled = false, onPress }: {
  option: GroupingChoiceOption; selected: boolean; multiple?: boolean; disabled?: boolean; onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return (
    <Pressable accessibilityRole={multiple ? 'checkbox' : 'radio'} accessibilityState={{ checked: selected, disabled }} disabled={disabled}
      onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => pressed && styles.pressed}>
      <Panel style={[styles.row, selected && { backgroundColor: colors.informationSurface, borderColor: colors.informationText }]}>
        {option.provider ? <BankProviderIcon provider={option.provider} /> : option.controlIcon ? <ControlIcon name={option.controlIcon} color={colors.muted} size={28} /> : option.icon ? (
          <TransactionCategoryArtwork category={option.label} icon={option.icon} />
        ) : null}
        <View style={styles.copy}>
          <Text style={[typography.body, { color: colors.text }]}>{option.label}</Text>
          {option.hint ? <Text style={[typography.caption, { color: colors.muted }]}>{option.hint}</Text> : null}
        </View>
        <SelectionMark multiple={multiple} selected={selected} />
      </Panel>
    </Pressable>
  );
}

export function GroupingHint({ children }: { children: ReactNode }) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.row}>
      <ControlIcon name="info" color={colors.informationText} size={16} />
      <Text style={[typography.caption, styles.copy, { color: colors.informationText }]}>{children}</Text>
    </View>
  );
}

export function GroupingRuleCard({ rule, index, disabled, onEdit, onRemove }: {
  rule: GroupingCategoryRuleInput; index: number; disabled: boolean; onEdit: () => void; onRemove: () => void;
}) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const title = rule.name?.trim() || 'Matching rule ' + (index + 1);
  return (
    <Panel style={styles.row}>
      <Pressable style={styles.edit} accessibilityRole="button" accessibilityLabel={'Edit ' + title} disabled={disabled}
        onPress={() => { recordInteraction(); onEdit(); }}>
        <BankProviderIcon provider={rule.provider} />
        <View style={styles.copy}>
          <Text style={[typography.body, { color: colors.text, fontWeight: '700' }]}>{title}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {[bankProviderPresentation(rule.provider).label, rule.category].filter(Boolean).join(' · ')}
          </Text>
          {rule.descriptionValue && rule.descriptionMatchType ? (
            <Text style={[typography.caption, { color: colors.muted }]}>
              {groupingMatchNames[rule.descriptionMatchType]} “{rule.descriptionValue}”
            </Text>
          ) : null}
        </View>
        <ControlIcon name="chevron-right" color={colors.muted} size={16} />
      </Pressable>
      <Pressable style={styles.remove} accessibilityRole="button" accessibilityLabel={'Remove ' + title} disabled={disabled}
        onPress={() => { recordInteraction(); onRemove(); }}>
        <ControlIcon name="close" color={colors.informationText} size={18} />
      </Pressable>
    </Panel>
  );
}

const styles = StyleSheet.create({
  hint: { gap: spacing.xs, marginBottom: spacing.xs },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0 },
  edit: { flex: 1, minWidth: 0, flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 44 },
  remove: { minWidth: 44, minHeight: 44, alignItems: 'center', justifyContent: 'center' },
  pressed: { opacity: 0.78 },
});
