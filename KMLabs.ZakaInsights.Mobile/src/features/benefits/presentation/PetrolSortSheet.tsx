import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { SelectionMark } from 'kmlabs.components.reactnative';
import { ActionButton } from '../../../shared/components/ActionButton';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { SegmentedTabs } from '../../../shared/components/SegmentedTabs';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolSort } from '../viewmodels/petrolStatementDetail';
import { petrolSortFields, petrolSortFor, petrolSortLabel, petrolSortOrderLabel, petrolSortSelection,
  type PetrolSortOrder } from '../viewmodels/petrolTransactionPresentation';

export function PetrolSortControl({ sort, expanded, onPress }: { sort: PetrolSort; expanded: boolean; onPress: () => void }) {
  const { colors } = useAppTheme();
  const label = petrolSortLabel(sort);
  return <Panel style={styles.triggerPanel}>
    <Pressable accessibilityRole="button" accessibilityLabel={'Sort transactions, ' + label} accessibilityState={{ expanded }}
      onPress={onPress} style={({ pressed }) => [styles.trigger, pressed && styles.pressed]}>
      <AppArtwork name="sort" size={24} />
      <Text style={[styles.flex, typography.bodyLarge, { color: colors.text }]}>{label}</Text>
      <ControlIcon name="chevron-down" color={colors.muted} size={18} />
    </Pressable>
  </Panel>;
}

export function PetrolSortSheet({ sort, onClose, onApply }: { sort: PetrolSort; onClose: () => void; onApply: (sort: PetrolSort) => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [draft, setDraft] = useState(() => petrolSortSelection(sort));
  return <BottomSheet visible title="Sort transactions" onClose={onClose}
    footer={<ActionButton label="Apply sort" onPress={() => onApply(petrolSortFor(draft.field, draft.order))} />}>
    <View style={styles.stack}>
      <Text accessibilityRole="header" style={[typography.segment, { color: colors.muted }]}>Sort by</Text>
      <Panel style={styles.optionPanel}>
        <View accessibilityRole="radiogroup" accessibilityLabel="Sort by">
          {petrolSortFields.map(({ field, label, icon }, index) => {
            const selected = field === draft.field;
            return <Pressable key={field} accessibilityRole="radio" accessibilityState={{ checked: selected }}
              onPress={() => { recordInteraction(); setDraft({ ...draft, field }); }}
              style={({ pressed }) => [styles.option, index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderTopColor: colors.softBorder },
                pressed && styles.pressed]}>
              <AppArtwork name={icon} size={28} />
              <Text style={[styles.flex, selected ? typography.segment : typography.bodyLarge, { color: colors.text }]}>{label}</Text>
              <SelectionMark selected={selected} />
            </Pressable>;
          })}
        </View>
      </Panel>
      <Text accessibilityRole="header" style={[typography.segment, { color: colors.muted }]}>Order</Text>
      <SegmentedTabs<PetrolSortOrder> label="Sort order" value={draft.order}
        options={(['descending', 'ascending'] as const).map((value) => ({ value, label: petrolSortOrderLabel(draft.field, value) }))}
        onChange={(order) => { recordInteraction(); setDraft({ ...draft, order }); }} />
    </View>
  </BottomSheet>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  triggerPanel: { padding: 0 },
  trigger: { minHeight: 52, paddingHorizontal: spacing.md, paddingVertical: spacing.sm, flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  optionPanel: { paddingVertical: 0 },
  option: { minHeight: 52, paddingVertical: spacing.sm, flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  flex: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.72 },
});
