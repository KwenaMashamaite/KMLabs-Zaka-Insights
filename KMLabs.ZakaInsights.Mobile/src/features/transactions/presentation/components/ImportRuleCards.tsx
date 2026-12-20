import { Icon } from 'kmlabs.components.reactnative';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionOverrideRule } from '../../models/TransactionOverrideRule';
import { futureOverrideDate } from '../../viewmodels/futureOverrideRules';
import { TransactionCategoryArtwork } from './TransactionCategoryBadge';

export function ImportRuleChange({ rule, illustrated = false }: { rule: TransactionOverrideRule; illustrated?: boolean }) {
  const { colors } = useAppTheme();
  const original = rule.category;
  const replacement = rule.overrideCategory;
  if (!illustrated) {
    return <View style={styles.changeLine} accessibilityLabel={original + ' to ' + replacement}>
      <Text style={[typography.body, styles.inlineCategory, { color: colors.muted }]}>{original}</Text>
      <Icon name="arrowRight" color={colors.muted} size={20} />
      <Text style={[typography.body, styles.strong, styles.inlineCategory, { color: colors.informationText }]}>{replacement}</Text>
    </View>;
  }
  return <Panel style={[styles.comparison, { borderColor: colors.feedback.info.border }]}>
    <View style={styles.category}>
      <Text style={[typography.caption, styles.center, { color: colors.muted }]}>Original category</Text>
      <TransactionCategoryArtwork category={original} size={42} />
      <Text style={[typography.body, styles.center, styles.strong, { color: colors.text }]}>{original}</Text>
    </View>
    <Icon name="arrowRight" color={colors.informationText} size={24} />
    <View style={styles.category}>
      <Text style={[typography.caption, styles.center, { color: colors.muted }]}>New category</Text>
      <TransactionCategoryArtwork category={replacement} size={42} />
      <Text style={[typography.body, styles.center, styles.strong, { color: colors.informationText }]}>{replacement}</Text>
    </View>
  </Panel>;
}

export function ImportRuleListCard({ rule, onPress }: { rule: TransactionOverrideRule; onPress: () => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const provider = bankProviderPresentation(rule.provider).label;
  return <Pressable accessibilityRole="button"
    accessibilityLabel={rule.description + ', ' + provider + ', ' + rule.category + ' to ' + rule.overrideCategory}
    onPress={() => { recordInteraction(); onPress(); }} style={({ pressed }) => pressed && styles.pressed}>
    <Panel style={styles.row}>
      <BankProviderIcon provider={rule.provider} />
      <View style={styles.copy}>
        <Text style={[typography.body, styles.strong, { color: colors.text }]}>{rule.description}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{provider} · {futureOverrideDate(rule.createdAtUtc)}</Text>
        <ImportRuleChange rule={rule} />
      </View>
      <ControlIcon name="chevron-right" size={16} color={colors.muted} />
    </Panel>
  </Pressable>;
}

export function ImportRuleIdentityCard({ rule, confirmation = false }: { rule: TransactionOverrideRule; confirmation?: boolean }) {
  const { colors } = useAppTheme();
  const provider = bankProviderPresentation(rule.provider).label;
  return <Panel style={styles.stack}>
    <View style={styles.row}>
      <BankProviderIcon provider={rule.provider} />
      <View style={styles.copy}>
        <Text style={[typography.body, styles.strong, { color: colors.text }]}>{confirmation ? rule.description : provider}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{confirmation ? provider : 'Created ' + futureOverrideDate(rule.createdAtUtc)}</Text>
      </View>
      {!confirmation ? <View style={styles.status}>
        <View style={[styles.dot, { backgroundColor: colors.positive }]} />
        <Text style={[typography.caption, styles.strong, { color: colors.feedback.success.foreground }]}>Active</Text>
      </View> : null}
    </View>
    <View style={[styles.divider, { borderColor: colors.softBorder }]} />
    {confirmation ? <View style={styles.centerChange}><ImportRuleChange rule={rule} /></View>
      : <View style={styles.description}>
        <Text style={[typography.caption, { color: colors.muted }]}>Transaction description</Text>
        <Text style={[typography.body, styles.strong, { color: colors.text }]}>{rule.description}</Text>
      </View>}
  </Panel>;
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  stack: { gap: spacing.md },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  description: { gap: spacing.xs },
  strong: { fontWeight: '700' },
  changeLine: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.xs, marginTop: spacing.xs },
  inlineCategory: { flexShrink: 1, minWidth: 0 },
  centerChange: { alignItems: 'center' },
  comparison: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  category: { flex: 1, minWidth: 0, alignItems: 'center', gap: spacing.sm },
  center: { textAlign: 'center' },
  status: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, flexShrink: 0 },
  dot: { width: 7, height: 7, borderRadius: 4 },
  divider: { borderTopWidth: StyleSheet.hairlineWidth },
  pressed: { opacity: 0.78 },
});
