import { useMemo } from 'react';
import { Icon } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { GroupingCategoryComponent } from '../../models/GroupingCategoryComponent';
import type { GroupingCategoryRule } from '../../models/GroupingCategoryRule';
import type { TransactionCategory } from '../../models/TransactionCategory';
import { groupingMatchNames } from '../../viewmodels/groupingCategoryDraft';
import { groupingRuleSources } from '../../viewmodels/groupingCategoryDetailPresentation';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

interface GroupingCategorySetupProps {
  group: TransactionCategory;
  groups: readonly TransactionCategory[];
  rules: readonly GroupingCategoryRule[];
  expanded: boolean;
  onToggleRules: () => void;
  onOpenGroup: (id: number) => void;
}

export function GroupingCategorySetup({ group, groups, rules, expanded, onToggleRules, onOpenGroup }: GroupingCategorySetupProps) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const icons = useMemo(() => new Map(groups.map(({ id, icon }) => [id, icon])), [groups]);
  const sourced = useMemo(() => groupingRuleSources(group, groups, rules), [group, groups, rules]);
  const components = group.components ?? [];
  const included = components.filter((item) => !item.isExcluded);
  const excluded = components.filter((item) => item.isExcluded);
  const parent = group.parentCategoryId != null ? [{ categoryId: group.parentCategoryId, name: group.parentCategoryName ?? 'Parent group', isExcluded: false }] : [];
  const children = (group.subcategories ?? []).filter((child) => !components.some((item) => item.categoryId === child.categoryId));

  function section(label: string, items: readonly GroupingCategoryComponent[], showCount = true) {
    if (!items.length) return null;
    return <View style={styles.stack}>
      <View style={styles.header}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
        {showCount ? <GroupCount value={items.length} /> : null}
      </View>
      <Panel style={styles.container}>
        {items.map((item, index) => <Pressable accessibilityRole="button" accessibilityLabel={'View ' + item.name}
          key={item.categoryId} style={({ pressed }) => [styles.link, index > 0 && styles.divider,
            { borderColor: colors.softBorder }, pressed && styles.pressed]}
          onPress={() => { interact(); onOpenGroup(item.categoryId); }}>
          <TransactionCategoryArtwork category={item.name} icon={icons.get(item.categoryId)} size={29} />
          <Text style={[styles.name, styles.copy, { color: colors.text }]}>{item.name}</Text>
          <View style={[styles.eye, { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}
            accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            <Icon name="eye" color={colors.informationText} size={18} />
          </View>
        </Pressable>)}
      </Panel>
    </View>;
  }

  return <>
    {section('Parent group', parent, false)}
    {section('Included groups', included)}
    {section('Excluded groups', excluded)}
    {section('Subgroups', children)}
    <Panel style={styles.container}>
      <Pressable accessibilityRole="button" accessibilityLabel={'Matching rules, ' + sourced.length}
        accessibilityState={{ expanded }}
        onPress={() => { interact(); onToggleRules(); }}
        style={({ pressed }) => [styles.accordion, pressed && styles.pressed]}>
        <View style={styles.header}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>Matching rules</Text>
          <GroupCount value={sourced.length} />
        </View>
        <Icon name={expanded ? 'chevronUp' : 'chevronDown'} size={18} color={colors.muted} />
      </Pressable>
      {expanded ? <View style={styles.ruleSection}>
        {sourced.map(({ rule, origin }) => {
          const title = rule.name?.trim() || rule.category?.trim() || 'Matching rule';
          const condition = rule.descriptionValue ? 'Description '
            + (rule.descriptionMatchType ? groupingMatchNames[rule.descriptionMatchType].toLowerCase() : 'contains')
            + ' “' + rule.descriptionValue + '”' : undefined;
          return <View key={rule.id} style={[styles.rule, styles.divider, { borderColor: colors.softBorder }]}>
            <BankProviderIcon provider={rule.provider} size={28} />
            <View style={styles.copy}>
              <Text style={[styles.name, { color: colors.text }]}>{title}</Text>
              <Text style={[typography.caption, { color: colors.muted }]}>{bankProviderPresentation(rule.provider).label}</Text>
              {condition ? <Text style={[typography.caption, { color: colors.text }]}>{condition}</Text> : null}
              {origin ? <Text style={[typography.caption, { color: rule.isExcluded ? colors.feedback.error.foreground : colors.informationText }]}>
                {'•  ' + origin}
              </Text> : null}
            </View>
          </View>;
        })}
        {!sourced.length ? <Text style={[typography.body, styles.empty, styles.divider, { color: colors.muted, borderColor: colors.softBorder }]}>
          No matching rules are configured for this group.
        </Text> : null}
      </View> : null}
    </Panel>
  </>;
}

function GroupCount({ value }: { value: number }) {
  const { colors } = useAppTheme();
  return <Text style={[typography.compactLabel, styles.count, { color: colors.text, backgroundColor: colors.solidSurfaceRaised }]}>{value}</Text>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  header: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm, flexShrink: 1 },
  count: { borderRadius: radius.sm, overflow: 'hidden', paddingHorizontal: spacing.sm, paddingVertical: 2 },
  container: { paddingVertical: 0, paddingHorizontal: spacing.md },
  link: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 48, paddingVertical: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  name: { ...typography.body, fontWeight: '700' },
  eye: { height: 32, width: 32, borderRadius: radius.sm, borderWidth: 1, alignItems: 'center', justifyContent: 'center' },
  accordion: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm, minHeight: 52 },
  ruleSection: { gap: 0 },
  rule: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, paddingVertical: spacing.sm },
  divider: { borderTopWidth: StyleSheet.hairlineWidth },
  empty: { paddingVertical: spacing.md },
  pressed: { opacity: 0.76 },
});
