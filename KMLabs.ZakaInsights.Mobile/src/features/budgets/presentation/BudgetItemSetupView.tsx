import { Icon } from 'kmlabs.components.reactnative';
import type { NativeStackNavigationProp, NativeStackScreenProps } from '@react-navigation/native-stack';
import { useCallback, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { EmptyState } from '../../../shared/feedback/EmptyState';
import { ErrorState } from '../../../shared/feedback/ErrorState';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../shared/feedback/LoadingSkeleton';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { GroupingCategorySetup } from '../../transactions/presentation/components/GroupingCategorySetup';
import { TransactionCategoryArtwork } from '../../transactions/presentation/components/TransactionCategoryBadge';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import type { Budget } from '../models/Budget';
import type { BudgetItem } from '../models/BudgetItem';
import type { BudgetRule } from '../models/BudgetRule';
import type { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { budgetSetupRelationships, budgetSetupRuleCopy, loadBudgetCategoryGroup } from '../viewmodels/budgetItemSetupData';
import { canonicalBudgetMonth } from '../viewmodels/budgetPeriodRules';
import type { useBudgetItemSetup } from '../viewmodels/useBudgetItemSetup';
import { useOpenBudgetRecord } from '../viewmodels/useOpenBudgetRecord';
import type { BudgetStackParamList } from './BudgetNavigation';
import { BudgetItemIcon } from './components/BudgetItemIcon';
import { BudgetItemPeriodSummary } from './components/BudgetItemPeriodSummary';

interface BudgetItemSetupContentProps {
  budget: Budget;
  item: BudgetItem;
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetItemDetail'>;
  editable: boolean;
  setup: ReturnType<typeof useBudgetItemSetup>;
}

export function BudgetItemSetupContent({ budget, item, client, navigation, editable, setup }: BudgetItemSetupContentProps) {
  const { colors } = useAppTheme();
  const recordLink = useOpenBudgetRecord();
  const interact = useSessionInteraction();
  const [expanded, setExpanded] = useWorkspacePosition('itemSetupRulesExpanded', true);
  const { included, excluded } = budgetSetupRelationships(item);
  const inherited = setup.data?.inheritedRules ?? [];
  const categoryId = item.transactionCategoryId;
  const category = setup.data?.group;
  const categoryName = category?.name ?? item.transactionCategoryName;
  const waitingForGroup = !!categoryId && !setup.data && !setup.failure;
  const groupUnavailable = !!categoryId && !!setup.data && !category;
  const count = item.rules.length + inherited.length;

  function openReference(id: number | null | undefined, title: string, relationship: string) {
    if (!id) {
      navigation.push('BudgetReference', { title, subtitle: 'Related budget item', facts: [{ label: 'Relationship', value: relationship }] });
      return;
    }
    const month = canonicalBudgetMonth(budget.month);
    void recordLink.open(id, async (signal) => {
      const record = await client.getBudgetItem(id, budget.id, month, signal);
      return record ? () => navigation.push('BudgetItemDetail', { budget, budgetItem: record }) : null;
    });
  }

  const budgetLink = (id: number | null | undefined, title: string, relationship: string) => (
    <SetupLink key={id ?? title} title={title} artwork={<BudgetItemIcon icon={id ? setup.data?.itemIcons.get(id) : undefined} size={32} />}
      busy={id != null && recordLink.pending === id} disabled={recordLink.pending !== null}
      onPress={() => openReference(id, title, relationship)} />
  );

  return <View style={styles.stack}>
    <BudgetItemPeriodSummary period={budget} item={item} setup />
    {recordLink.failure ? <FeedbackNotice title={recordLink.failure} /> : null}
    {categoryName || categoryId ? <SetupSection title="Category group">
      <SetupLink title={categoryName || 'Category group'}
        artwork={<TransactionCategoryArtwork category={categoryName || 'Category group'} icon={category?.icon} size={32} />}
        onPress={() => categoryId ? navigation.push('BudgetCategorySetup', { categoryId }) : navigation.push('BudgetReference', {
          title: categoryName || 'Category group', subtitle: 'Linked category group', facts: [{ label: 'Budget item', value: item.name }],
        })} />
    </SetupSection> : null}
    {item.parentBudgetItemName ? <SetupSection title="Parent budget item">
      {budgetLink(item.parentBudgetItemId, item.parentBudgetItemName, 'Parent budget item')}
    </SetupSection> : null}
    {included.length ? <SetupSection title="Included budget items" count={included.length}>
      {included.map(({ budgetItemId, name }) => budgetLink(budgetItemId, name, 'Included budget item'))}
    </SetupSection> : null}
    {excluded.length ? <SetupSection title="Excluded budget items" count={excluded.length}>
      {excluded.map(({ budgetItemId, name }) => budgetLink(budgetItemId, name, 'Excluded budget item'))}
    </SetupSection> : null}
    {setup.failure ? <ErrorState error={setup.failure} title="Couldn’t load linked setup details" busy={setup.activity !== 'idle'} onRetry={() => void setup.refresh()} /> : null}
    {waitingForGroup ? <LoadingSkeleton label="Loading category group rules" /> : null}
    {groupUnavailable ? <EmptyState icon="category" compact title="Category group unavailable"
      message="This item’s linked group is no longer available." /> : null}
    {count ? <Panel style={styles.rules}>
      <Pressable accessibilityRole="button" accessibilityLabel={`Matching rules, ${count}`} accessibilityState={{ expanded }}
        onPress={() => { interact(); setExpanded(!expanded); }} style={({ pressed }) => [styles.accordion, pressed && styles.pressed]}>
        <View style={styles.heading}>
          <Text accessibilityRole="header" style={[typography.contentHeading, styles.shrink, { color: colors.text }]}>Matching rules</Text>
          <SetupCount count={count} />
        </View>
        <Icon name={expanded ? 'chevronUp' : 'chevronDown'} color={colors.muted} size={18} />
      </Pressable>
      {expanded ? <View style={styles.ruleBody}>
        {item.rules.length ? <RuleSection title={inherited.length ? 'On this budget item' : undefined} rules={item.rules} /> : null}
        {inherited.length && category ? <RuleSection title={`From the ${category.name} group`} rules={inherited} /> : null}
      </View> : null}
    </Panel> : !waitingForGroup && !setup.failure && !groupUnavailable ? <EmptyState icon="category" title="No matching rules yet"
      message={editable ? 'To set up matching, go to Overview and select Actions → Edit budget item.' : 'No matching rules are configured for this item.'} /> : null}
  </View>;
}

function RuleSection({ title, rules }: { title?: string; rules: ReadonlyArray<BudgetRule & { isExcluded?: boolean }> }) {
  const { colors } = useAppTheme();
  return <View style={[styles.ruleGroup, { borderColor: colors.softBorder }]}>
    {title ? <Text style={[typography.caption, styles.origin, { color: colors.informationText }]}>{title}</Text> : null}
    {rules.map((rule, index) => {
      const copy = budgetSetupRuleCopy(rule);
      return <View key={rule.id + ':' + index} style={[styles.ruleRow, index > 0 && styles.divider, { borderColor: colors.softBorder }]}>
        <BankProviderIcon provider={rule.provider} size={34} />
        <View style={styles.ruleCopy}>
          <Text style={[typography.segment, { color: colors.text }]}>{copy.title}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>{copy.subtitle}</Text>
          {copy.description ? <Text style={[typography.body, { color: colors.text }]}>{copy.description}</Text> : null}
          {rule.isExcluded ? <Text style={[typography.caption, { color: colors.error }]}>Excluded by the category group</Text> : null}
        </View>
      </View>;
    })}
  </View>;
}

function SetupSection({ title, count, children }: { title: string; count?: number; children: ReactNode }) {
  const { colors } = useAppTheme();
  return <View style={styles.section}>
    <View style={styles.heading}>
      <Text accessibilityRole="header" style={[typography.contentHeading, styles.shrink, { color: colors.text }]}>{title}</Text>
      {count !== undefined ? <SetupCount count={count} /> : null}
    </View>
    {children}
  </View>;
}

function SetupCount({ count }: { count: number }) {
  const { colors } = useAppTheme();
  return <Text style={[typography.captionPill, styles.count,
    { color: colors.muted, backgroundColor: colors.solidSurfaceRaised }]}>{count}</Text>;
}

function SetupLink({ title, artwork, busy, disabled, onPress }: {
  title: string; artwork: ReactNode; busy?: boolean; disabled?: boolean; onPress: () => void;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Pressable accessibilityRole="button" accessibilityLabel={`View ${title}`}
    accessibilityState={{ busy, disabled }} disabled={disabled}
    onPress={() => { interact(); onPress(); }} style={({ pressed }) => pressed && styles.pressed}>
    <Panel style={styles.link}>
      {artwork}
      <View style={styles.ruleCopy}>
        <Text style={[typography.segment, { color: colors.text }]}>{title}</Text>
        {busy ? <Text style={[typography.caption, { color: colors.muted }]}>Opening budget item…</Text> : null}
      </View>
      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={[styles.eye, { backgroundColor: colors.informationSurface, borderColor: colors.feedback.info.border }]}>
        <Icon name="eye" size={18} color={colors.informationText} />
      </View>
    </Panel>
  </Pressable>;
}

export function BudgetCategorySetupView({ route, navigation, client }: NativeStackScreenProps<BudgetStackParamList, 'BudgetCategorySetup'>
  & { client: ITransactionsApiClient }) {
  const { categoryId } = route.params;
  const load = useCallback((signal: AbortSignal) => loadBudgetCategoryGroup(client, categoryId, signal), [client, categoryId]);
  const state = useLoadBoundary(`budget-category-setup:${categoryId}`, load);
  const refresh = () => { void state.refresh(); };
  const control = useLoadRefreshControl(state.activity, refresh);
  const [expanded, setExpanded] = useWorkspacePosition('budgetCategoryRulesExpanded', true);
  const group = state.data?.group;
  return <Screen refreshControl={control} header={<ScreenHeader title={group?.name ?? 'Category group'}
    titleLeading={group ? <TransactionCategoryArtwork category={group.name} icon={group.icon} size={38} /> : undefined}
    description="Review this category group’s relationships and rules." onBack={navigation.goBack} />}>
    <LoadBoundary state={state} empty={!group} emptyTitle="Category group unavailable" emptyMessage="This group is no longer available."
      loadingLabel="Loading category group" failureTitle="Couldn’t load the category group" onRetry={refresh}>
      {group && state.data ? <View style={styles.stack}>
        <GroupingCategorySetup group={group} groups={state.data.groups} rules={state.data.rules} expanded={expanded}
          onToggleRules={() => setExpanded(!expanded)}
          onOpenGroup={(id) => navigation.push('BudgetCategorySetup', { categoryId: id })} />
      </View> : null}
    </LoadBoundary>
  </Screen>;
}

export function BudgetReferenceView({ route, navigation }: NativeStackScreenProps<BudgetStackParamList, 'BudgetReference'>) {
  const { colors } = useAppTheme();
  const { title, subtitle, facts } = route.params;
  return <Screen header={<ScreenHeader title={title} description="Review the linked details for this budget item." subtitle={subtitle} onBack={navigation.goBack} />}>
    {facts.map(({ label, value }) => <Panel key={label}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.body, { color: colors.text }]}>{value}</Text>
    </Panel>)}
  </Screen>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.lg },
  section: { gap: spacing.sm },
  heading: { flexDirection: 'row', alignItems: 'center', flexShrink: 1, gap: spacing.sm },
  shrink: { flexShrink: 1 },
  count: { paddingHorizontal: spacing.sm, paddingVertical: 3, borderRadius: radius.sm, overflow: 'hidden' },
  link: { flexDirection: 'row', alignItems: 'center', minHeight: 52, gap: spacing.md },
  eye: { flexShrink: 0, width: 34, height: 34, borderRadius: radius.sm, borderWidth: StyleSheet.hairlineWidth,
    alignItems: 'center', justifyContent: 'center' },
  pressed: { opacity: 0.78 },
  rules: { paddingVertical: 0 },
  accordion: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', minHeight: 52, paddingVertical: spacing.sm, gap: spacing.sm },
  ruleBody: { paddingBottom: spacing.xs },
  ruleGroup: { borderTopWidth: StyleSheet.hairlineWidth },
  origin: { paddingTop: spacing.md },
  ruleRow: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.md, paddingVertical: spacing.md },
  divider: { borderTopWidth: StyleSheet.hairlineWidth },
  ruleCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
});
