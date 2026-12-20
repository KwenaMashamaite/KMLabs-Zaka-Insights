import { useCallback, useRef, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { SearchField } from '../../../../shared/components/SearchField';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { TextField } from '../../../../shared/components/TextField';
import { ErrorNotice } from '../../../../shared/feedback/ErrorNotice';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { GroupingCategoryRuleInput, GroupingDescriptionMatch } from '../../models/GroupingCategoryRule';
import { TransactionCategory } from '../../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import {
  blankGroupingRule, changeGroupingRuleScope, groupingDescriptionOptions, eligibleGroupingComponents, eligibleGroupingParents, groupingDraft, groupingMatchNames,
  groupingRequest, validateGroupingRule,
} from '../../viewmodels/groupingCategoryDraft';
import { findBudgetIcon } from '../../../budgets/viewmodels/budgetIconCatalog';
import { groupingIcons } from './GroupingCategoryRow';
import { categoryPickerHasSelection, partitionFilterCategories, type FilterCategoryChoices } from '../../viewmodels/transactionFilterCategories';
import { providerCategoryOptions } from '../../viewmodels/transactionCategoryOperations';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { TransactionCategoryPickerContent } from './TransactionCategoryPickerContent';
import { GroupingChoiceRow, GroupingHint, GroupingPickerField, GroupingRuleCard, type GroupingChoiceOption } from './GroupingCategoryFields';

const iconGroups = ['Default', 'Food and household', 'Transport', 'Home and bills', 'Money',
  'Lifestyle', 'Health and protection', 'People and giving', 'Travel and occasions', 'Other'];
const iconOptions = groupingIcons.map(({ value, label }) => ({
  value, label, icon: value, group: value === 'category' ? 'Default' : findBudgetIcon(value)?.group ?? 'Other',
})).sort((a, b) => iconGroups.indexOf(a.group) - iconGroups.indexOf(b.group));

const parentHint = 'Choose a parent to group related spending. Matching transactions also count towards the parent, unless excluded.';

interface Choice {
  title: string;
  options: GroupingChoiceOption[];
  kind?: 'icon' | 'parent' | 'description' | 'category';
  categoryChoices?: FilterCategoryChoices;
  subtitle?: string;
  selected: string[];
  multiple?: boolean;
  confirm: (values: string[]) => void;
}

interface GroupingCategoryEditorProps {
  client: ITransactionsApiClient;
  categories: TransactionCategory[];
  category?: TransactionCategory;
  parentId?: number;
  onClose: () => void;
  onSaved: (category: TransactionCategory) => void;
}

export function GroupingCategoryEditor({ client, categories, category, parentId, onClose, onSaved }: GroupingCategoryEditorProps) {
  const { colors } = useAppTheme();
  const { iconFor } = useCategoryIconPreferences();
  const lockedParentId = category ? undefined : parentId;
  const [draft, setDraft] = useState(() => groupingDraft(category, lockedParentId));
  const effectiveDraft = lockedParentId == null ? draft : { ...draft, parentCategoryId: lockedParentId };
  const [rule, setRule] = useState<{ index: number; value: GroupingCategoryRuleInput }>();
  const [choice, setChoice] = useState<Choice>();
  const [search, setSearch] = useState('');
  const [error, setError] = useState<string>();
  const [ruleError, setRuleError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const writing = useRef(false);
  const load = useCallback(async (signal: AbortSignal) => {
    const [providerOptions, custom] = await Promise.all([client.getCategoryOptions(signal), client.getCustomCategories(signal)]);
    return { providerOptions, custom };
  }, [client]);
  const options = useLoadBoundary('grouping-rule-options', load, Boolean(rule));
  const loadDescriptions = useCallback((signal: AbortSignal) => client.getCategoryRuleOptions(signal), [client]);
  const descriptions = useLoadBoundary('grouping-rule-descriptions', loadDescriptions, choice?.kind === 'description');
  const parents = eligibleGroupingParents(categories, category?.id);
  const components = eligibleGroupingComponents(categories, effectiveDraft.parentCategoryId, category?.id);

  function close() {
    if (writing.current) return;
    if (choice) {
      setChoice(undefined);
      setSearch('');
    } else if (rule) {
      setRule(undefined);
      setRuleError(undefined);
    } else {
      onClose();
    }
  }

  function choose(entry: Choice) {
    setSearch('');
    setChoice(entry);
  }

  async function save() {
    if (writing.current) return;
    const result = groupingRequest(effectiveDraft, categories, category?.id);
    if ('error' in result) {
      setError(result.error);
      return;
    }
    writing.current = true;
    setBusy(true);
    setError(undefined);
    const signal = new AbortController().signal;
    try {
      const saved = category
        ? await client.updateGroupingCategory(category.id, result.request, signal)
        : await client.createGroupingCategory(result.request, signal);
      onSaved(saved);
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'The category could not be saved. Try again.');
    } finally {
      writing.current = false;
      setBusy(false);
    }
  }

  function editRule(index: number) {
    setRuleError(undefined);
    setRule({ index, value: draft.rules[index] ?? { ...blankGroupingRule } });
  }

  function patchRule(patch: Partial<GroupingCategoryRuleInput>) {
    setRuleError(undefined);
    setRule((current) => current ? { ...current, value: { ...current.value, ...patch } } : current);
  }

  function setRuleScope(scope: Partial<Pick<GroupingCategoryRuleInput, 'provider' | 'category'>>) {
    setRuleError(undefined);
    setRule((current) => current ? { ...current, value: changeGroupingRuleScope(current.value, scope) } : current);
  }

  function applyRule() {
    if (!rule) return;
    const problem = validateGroupingRule(rule.value);
    if (problem) {
      setRuleError(problem);
      return;
    }
    setDraft((current) => ({ ...current, rules: current.rules.map((item, index) => index === rule.index ? rule.value : item)
      .concat(rule.index === current.rules.length ? [rule.value] : []) }));
    setRule(undefined);
    setError(undefined);
  }

  function pickComponents(excluded: boolean) {
    const key = excluded ? 'excludedComponentCategoryIds' : 'componentCategoryIds';
    const other = excluded ? 'componentCategoryIds' : 'excludedComponentCategoryIds';
    const eligible = components.filter((item) => !draft[other].includes(item.id));
    choose({
      title: excluded ? 'Exclude grouped categories' : 'Include grouped categories', multiple: true,
      options: eligible.map((item) => ({ value: String(item.id), label: item.name, icon: item.icon ?? 'category' })),
      selected: draft[key].filter((id) => eligible.some((item) => item.id === id)).map(String),
      confirm: (ids) => setDraft((current) => ({ ...current, [key]: ids.map(Number) })),
    });
  }

  const categoryChoices = rule && options.data ? partitionFilterCategories([
    ...providerCategoryOptions(rule.value.provider, options.data.providerOptions, true),
    ...(rule.value.category ? [rule.value.category] : []),
  ], options.data.custom) : undefined;
  const providers = [...new Set([...(options.data?.providerOptions ?? []).map((item) => item.provider), rule?.value.provider || ''].filter(Boolean))];
  const formTitle = category ? 'Edit category group' : 'New category group';
  const confirm = choice ? () => { choice.confirm(choice.selected); close(); } : rule ? applyRule : () => void save();
  const categoryError = groupingRequest(effectiveDraft, categories, category?.id);
  const confirmDisabled = choice ? choice.kind === 'category'
    ? !categoryPickerHasSelection(choice.categoryChoices, choice.selected[0], true)
    : !choice.multiple && !choice.selected.length
    : rule ? Boolean(validateGroupingRule(rule.value)) : 'error' in categoryError;
  const selectedParent = categories.find((item) => item.id === effectiveDraft.parentCategoryId);
  const selectedIcon = groupingIcons.find((item) => item.value === draft.icon);
  const rulesTitle = rule && rule.index < draft.rules.length ? 'Edit matching rule' : 'New matching rule';
  const choiceOptions = choice?.kind === 'description' && rule ? [
    { value: '', label: 'Any description' },
    ...groupingDescriptionOptions(descriptions.data ?? [], rule.value).map((value) => ({ value, label: value })),
  ] : choice?.options ?? [];
  const query = search.trim().toLowerCase();
  const visibleOptions = choiceOptions.filter((item) => item.label.toLowerCase().includes(query));
  const groups = [...new Set(visibleOptions.map((item) => item.group))];
  const title = choice?.title ?? (rule ? rulesTitle : formTitle);

  function removeRule(index: number) {
    setDraft((current) => ({ ...current, rules: current.rules.filter((_, itemIndex) => itemIndex !== index) }));
    setError(undefined);
  }

  function renderChoice() {
    if (!choice) return null;
    if (choice.kind === 'category' && rule) return <TransactionCategoryPickerContent
      selected={choice.selected[0]} choices={choice.categoryChoices} allowAny
      bankGuidance={'Categories available from ' + bankProviderPresentation(rule.value.provider).label + ' for this matching rule.'}
      onSelect={(value) => setChoice((current) => current ? { ...current, selected: [value] } : current)} />;
    const searchPlaceholder = choice.kind === 'description' ? 'Search descriptions'
      : choice.kind === 'icon' ? 'Search icons' : choice.kind === 'parent' || choice.multiple ? 'Search categories' : 'Search options';
    return (
      <>
        <SearchField placeholder={searchPlaceholder} value={search} onChangeText={setSearch} />
        {choice.kind === 'description' && !descriptions.data && !descriptions.failure ? (
          <LoadingSkeleton label="Loading transaction descriptions" rows={3} />
        ) : null}
        {choice.kind === 'description' && descriptions.failure ? (descriptions.data
          ? <ErrorNotice error={descriptions.failure} title="Couldn’t refresh descriptions" retained busy={descriptions.activity !== 'idle'}
              onRetry={() => void descriptions.refresh()} />
          : <ErrorState error={descriptions.failure} title="Couldn’t load descriptions" busy={descriptions.activity !== 'idle'}
              onRetry={() => void descriptions.refresh()} />) : null}
        {groups.map((group) => (
          <View key={group ?? 'options'} style={styles.stack}>
            {group ? <Text accessibilityRole="header" style={[typography.caption, { color: colors.muted, fontWeight: '700' }]}>{group}</Text> : null}
            {visibleOptions.filter((item) => item.group === group).map((item) => (
              <GroupingChoiceRow key={item.value} option={item} multiple={choice.multiple}
                selected={choice.selected.includes(item.value)} onPress={() => setChoice((current) => current ? {
                  ...current,
                  selected: current.multiple ? (current.selected.includes(item.value)
                    ? current.selected.filter((value) => value !== item.value) : [...current.selected, item.value]) : [item.value],
                } : current)} />
            ))}
          </View>
        ))}
        {!visibleOptions.length && (choice.kind !== 'description' || descriptions.data) ? (
          <Text style={[typography.caption, { color: colors.muted }]}>No matching options.</Text>
        ) : null}
        {choice.kind === 'description' && descriptions.data && choiceOptions.length === 1 && !query ? (
          <Text style={[typography.caption, { color: colors.muted }]}>No transaction descriptions are available for this selection.</Text>
        ) : null}
      </>
    );
  }

  return (
    <BottomSheet key={choice ? 'choice-' + choice.title : rule ? 'rule' : 'category'}
      visible dismissible={!busy} title={title}
      subtitle={choice?.subtitle ?? (!choice && rule ? (draft.name.trim()
        ? 'Choose which transactions to add to “' + draft.name.trim() + '”.' : 'Choose which transactions to add to this category.') : undefined)}
      onClose={close} footer={<SheetConfirmationAction busy={busy} confirmLabel={choice ? 'Apply' : rule ? 'Use rule' : 'Save group'}
        confirmDisabled={confirmDisabled} onConfirm={confirm} />}>
      <View style={styles.stack}>
        {choice ? renderChoice() : rule ? (
          <>
            <TextField label="Rule name (optional)" placeholder="Enter a rule name" value={rule.value.name ?? ''} maxLength={120}
              onChangeText={(name) => patchRule({ name })} />
            <GroupingPickerField label="Statement provider" value={rule.value.provider ? bankProviderPresentation(rule.value.provider).label : 'Choose a provider'}
              provider={rule.value.provider} disabled={!providers.length} onPress={() => choose({
                title: 'Statement provider', options: providers.map((value) => ({ value, label: bankProviderPresentation(value).label, provider: value })),
                selected: rule.value.provider ? [rule.value.provider] : [],
                confirm: ([provider]) => setRuleScope({ provider }),
              })} />
            {!options.data && !options.failure ? <LoadingSkeleton label="Loading statement providers" rows={1} /> : null}
            {options.failure ? (options.data
              ? <ErrorNotice error={options.failure} title="Couldn’t refresh rule options" retained busy={options.activity !== 'idle'}
                  onRetry={() => void options.refresh()} />
              : <ErrorState error={options.failure} title="Couldn’t load rule options" busy={options.activity !== 'idle'}
                  onRetry={() => void options.refresh()} />) : null}
            {options.data && !providers.length ? <Text style={[typography.caption, { color: colors.muted }]}>
              Import a statement before adding a matching rule.
            </Text> : null}
            <GroupingHint>Choose a transaction category, a transaction description, or both.</GroupingHint>
            <GroupingPickerField label="Transaction category (optional)" value={rule.value.category || 'Any category'}
              categoryArtwork={Boolean(rule.value.category)} icon={rule.value.category ? iconFor(rule.value.category) : undefined}
              disabled={!rule.value.provider || !categoryChoices || Boolean(options.failure)}
              onPress={() => choose({
                title: 'Choose a category', kind: 'category', options: [], categoryChoices,
                selected: [rule.value.category ?? ''], confirm: ([value]) => setRuleScope({ category: value || null }),
              })} />
            <GroupingPickerField label="Transaction description (optional)" value={rule.value.descriptionValue || 'Any description'}
              disabled={!rule.value.provider} onPress={() => choose({
                title: 'Transaction description', kind: 'description',
                subtitle: [bankProviderPresentation(rule.value.provider).label, rule.value.category].filter(Boolean).join(' · '),
                options: [], selected: [rule.value.descriptionValue ?? ''], confirm: ([value]) => patchRule({
                  descriptionValue: value || null, descriptionMatchType: value ? rule.value.descriptionMatchType ?? 1 : null,
                }),
              })} />
            <GroupingPickerField label="Description match" value={rule.value.descriptionMatchType ? groupingMatchNames[rule.value.descriptionMatchType] : 'Choose a match'}
              disabled={!rule.value.descriptionValue} onPress={() => choose({
                title: 'Description match', options: Object.entries(groupingMatchNames).map(([value, label]) => ({ value, label })),
                selected: rule.value.descriptionMatchType ? [String(rule.value.descriptionMatchType)] : [],
                confirm: ([value]) => patchRule({ descriptionMatchType: Number(value) as GroupingDescriptionMatch }),
              })} />
            {ruleError ? <FeedbackNotice title="Check the matching rule" message={ruleError} /> : null}
          </>
        ) : (
          <>
            <TextField label="Group name" placeholder="Enter a name" maxLength={120} value={draft.name} disabled={busy}
              onChangeText={(name) => { setError(undefined); setDraft((current) => ({ ...current, name })); }} />
            <GroupingPickerField label="Icon" value={selectedIcon?.label ?? draft.icon} icon={draft.icon}
              disabled={busy} onPress={() => choose({
                title: 'Category icon', kind: 'icon', options: iconOptions, selected: [draft.icon],
                confirm: ([icon]) => setDraft((current) => ({ ...current, icon })),
              })} />
            {lockedParentId != null ? (
              <GroupingPickerField label="Parent category" value={selectedParent?.name ?? ''} icon={selectedParent?.icon} />
            ) : (
              <GroupingPickerField label="Parent category (optional)" value={selectedParent?.name ?? 'None'} icon={selectedParent ? selectedParent.icon ?? 'category' : undefined}
                hint={parentHint} disabled={busy} onPress={() => choose({
                  title: 'Parent category', kind: 'parent',
                  subtitle: 'A parent category groups related spending under one total while letting you track this category separately.',
                  options: [{ value: '', label: 'None', hint: 'Keep this category separate' },
                    ...[...parents].sort((a, b) => a.name.localeCompare(b.name)).map((item) => ({
                      value: String(item.id), label: item.name, icon: item.icon ?? 'category',
                    }))], selected: [String(draft.parentCategoryId ?? '')],
                  confirm: ([parent]) => setDraft((current) => ({ ...current, parentCategoryId: parent ? Number(parent) : null })),
                })} />
            )}
            <GroupingHint>Combine rules from different providers. You can also include or exclude grouped categories.</GroupingHint>
            <Panel>
              {[false, true].map((excluded) => {
                const ids = excluded ? draft.excludedComponentCategoryIds : draft.componentCategoryIds;
                const label = excluded ? 'Exclude grouped categories' : 'Include grouped categories';
                return (
                  <Pressable key={label} accessibilityRole="button" disabled={busy} onPress={() => pickComponents(excluded)}
                    style={[styles.componentRow, excluded && { borderTopWidth: StyleSheet.hairlineWidth, borderTopColor: colors.softBorder }]}>
                    {excluded ? <Text style={[typography.body, { color: colors.informationText }]}>−</Text>
                      : <ControlIcon name="plus" color={colors.informationText} />}
                    <View style={styles.headingCopy}>
                      <Text style={[typography.body, { color: colors.text, fontWeight: '700' }]}>{label}</Text>
                      {ids.length ? <Text style={[typography.caption, { color: colors.muted }]}>
                        {categories.filter((item) => ids.includes(item.id)).map((item) => item.name).join(', ')}
                      </Text> : null}
                    </View>
                    <ControlIcon name="chevron-right" color={colors.muted} size={16} />
                  </Pressable>
                );
              })}
            </Panel>
            <View style={styles.headingRow}>
              <Text accessibilityRole="header" style={[typography.contentHeading, styles.headingCopy, { color: colors.text }]}>Matching rules</Text>
              {draft.rules.length ? <ActionButton label="Add rule" icon="plus" variant="secondary" disabled={busy}
                onPress={() => editRule(draft.rules.length)} /> : null}
            </View>
            {!draft.rules.length ? (
              <>
                <Text style={[typography.caption, { color: colors.muted }]}>Add a rule or include an existing grouped category to save.</Text>
                <ActionButton label="Add rule" icon="plus" variant="secondary" disabled={busy} onPress={() => editRule(0)} />
              </>
            ) : null}
            {draft.rules.map((item, index) => (
              <GroupingRuleCard key={index} rule={item} index={index} disabled={busy}
                onEdit={() => editRule(index)} onRemove={() => removeRule(index)} />
            ))}
            {error ? <FeedbackNotice title="Couldn’t save the category" message={error} /> : null}
            {!error && draft.name.trim() && 'error' in categoryError && (draft.rules.length || draft.componentCategoryIds.length || draft.excludedComponentCategoryIds.length)
              ? <GroupingHint>{categoryError.error}</GroupingHint> : null}
          </>
        )}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  componentRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 44, paddingVertical: spacing.sm },
  headingRow: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  headingCopy: { flex: 1, minWidth: 0 },
});
