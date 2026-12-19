import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectField } from '../../../../shared/components/SelectField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { GroupingCategoryRuleInput, GroupingDescriptionMatch } from '../../models/GroupingCategoryRule';
import { TransactionCategory } from '../../models/TransactionApiTypes';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import {
  blankGroupingRule, eligibleGroupingComponents, eligibleGroupingParents, groupingDraft, groupingMatchNames,
  groupingRequest, ruleSummary, validateGroupingRule,
} from '../../viewmodels/groupingCategoryDraft';
import { GroupingCategoryRow, groupingIcons } from './GroupingCategoryRow';

interface Choice {
  title: string;
  options: { value: string; label: string }[];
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
  const [draft, setDraft] = useState(() => groupingDraft(category, parentId));
  const [rule, setRule] = useState<{ index: number; value: GroupingCategoryRuleInput }>();
  const [choice, setChoice] = useState<Choice>();
  const [search, setSearch] = useState('');
  const [error, setError] = useState<string>();
  const [ruleError, setRuleError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const writing = useRef(false);
  const load = useCallback((signal: AbortSignal) => client.getCategoryOptions(signal), [client]);
  const options = useLoadBoundary('grouping-rule-options', load);
  const parents = eligibleGroupingParents(categories, category?.id);
  const components = eligibleGroupingComponents(categories, draft.parentCategoryId, category?.id);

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
    const result = groupingRequest(draft, categories, category?.id);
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
      title: excluded ? 'Exclude categories' : 'Include categories', multiple: true,
      options: eligible.map((item) => ({ value: String(item.id), label: item.name })),
      selected: draft[key].filter((id) => eligible.some((item) => item.id === id)).map(String),
      confirm: (ids) => setDraft((current) => ({ ...current, [key]: ids.map(Number) })),
    });
  }

  const categoryTypes = options.data?.find((item) => item.provider.toLowerCase() === rule?.value.provider.toLowerCase())?.transactionTypes ?? [];
  const providers = [...new Set([...(options.data ?? []).map((item) => item.provider), rule?.value.provider || ''].filter(Boolean))];
  const formTitle = category ? 'Edit grouping category' : 'New grouping category';
  const confirm = choice ? () => { choice.confirm(choice.selected); close(); } : rule ? applyRule : () => void save();

  return (
    <BottomSheet key={choice ? 'choice' : rule ? 'rule' : 'form'} visible dismissible={!busy} title={choice?.title ?? (rule ? 'Matching rule' : formTitle)}
      subtitle={choice ? undefined : rule ? 'Choose when a transaction belongs to this group.' : 'Grouping category'}
      onClose={close} footer={<SheetConfirmationAction busy={busy} confirmLabel={choice ? 'Apply' : rule ? 'Use rule' : 'Save category'}
        confirmDisabled={Boolean(choice && !choice.multiple && choice.selected.length === 0)} onConfirm={confirm} />}>
      <View style={styles.stack}>
        {choice ? (
          <>
            <SearchField placeholder="Search options" value={search} onChangeText={setSearch} />
            {choice.options.filter((item) => item.label.toLowerCase().includes(search.trim().toLowerCase())).map((item) => (
              <SelectablePanel key={item.value} label={item.label} multiple={choice.multiple}
                selected={choice.selected.includes(item.value)} onPress={() => setChoice((current) => current ? {
                  ...current,
                  selected: current.multiple ? (current.selected.includes(item.value)
                    ? current.selected.filter((value) => value !== item.value) : [...current.selected, item.value]) : [item.value],
                } : current)} />
            ))}
            {!choice.options.some((item) => item.label.toLowerCase().includes(search.trim().toLowerCase())) ? (
              <Text style={[typography.caption, { color: colors.muted }]}>No matching options.</Text>
            ) : null}
          </>
        ) : rule ? (
          <>
            <TextField label="Rule name (optional)" value={rule.value.name ?? ''} maxLength={120} onChangeText={(name) => patchRule({ name })} />
            <SelectField label="Provider" value={rule.value.provider || 'Choose a provider'} disabled={!providers.length} onPress={() => choose({
              title: 'Provider', options: providers.map((value) => ({ value, label: value })),
              selected: rule.value.provider ? [rule.value.provider] : [],
              confirm: ([provider]) => patchRule(provider === rule.value.provider ? {} : { provider, category: null }),
            })} />
            {!options.data && !options.failure ? <Text style={[typography.caption, { color: colors.muted }]}>Loading provider options…</Text> : null}
            {options.failure ? <FeedbackNotice title="Couldn’t load rule options" message={loadFailureCopy(options.failure, Boolean(options.data))}
              actionLabel="Try again" onAction={() => void options.refresh()} /> : null}
            <SelectField label="Provider category (optional)" value={rule.value.category || 'Any category'} disabled={!rule.value.provider}
              onPress={() => choose({
                title: 'Provider category', options: [{ value: '', label: 'Any category' },
                  ...[...new Set([...categoryTypes, rule.value.category || ''].filter(Boolean))].map((value) => ({ value, label: value }))],
                selected: [rule.value.category ?? ''], confirm: ([value]) => patchRule({ category: value || null }),
              })} />
            <TextField label="Description condition (optional)" value={rule.value.descriptionValue ?? ''} maxLength={240}
              onChangeText={(descriptionValue) => patchRule({ descriptionValue })} />
            <SelectField label="Description match" value={rule.value.descriptionMatchType ? groupingMatchNames[rule.value.descriptionMatchType] : 'Choose a match'}
              onPress={() => choose({
                title: 'Description match', options: Object.entries(groupingMatchNames).map(([value, label]) => ({ value, label })),
                selected: rule.value.descriptionMatchType ? [String(rule.value.descriptionMatchType)] : [],
                confirm: ([value]) => patchRule({ descriptionMatchType: Number(value) as GroupingDescriptionMatch }),
              })} />
            {rule.index < draft.rules.length ? <ActionButton label="Remove rule" variant="danger" onPress={() => {
              setDraft((current) => ({ ...current, rules: current.rules.filter((_, index) => index !== rule.index) }));
              close();
            }} /> : null}
            {ruleError ? <FeedbackNotice title="Check the matching rule" message={ruleError} /> : null}
          </>
        ) : (
          <>
            <TextField label="Category name" maxLength={120} value={draft.name} disabled={busy}
              onChangeText={(name) => { setError(undefined); setDraft((current) => ({ ...current, name })); }} />
            <SelectField label="Icon" value={groupingIcons.find((item) => item.value === draft.icon)?.label ?? draft.icon}
              disabled={busy} onPress={() => choose({
                title: 'Category icon', options: groupingIcons, selected: [draft.icon],
                confirm: ([icon]) => setDraft((current) => ({ ...current, icon })),
              })} />
            <SelectField label="Parent category" value={categories.find((item) => item.id === draft.parentCategoryId)?.name ?? 'None'}
              disabled={busy} onPress={() => choose({
                title: 'Parent category', options: [{ value: '', label: 'None' },
                  ...parents.map((item) => ({ value: String(item.id), label: item.name }))], selected: [String(draft.parentCategoryId ?? '')],
                confirm: ([parent]) => setDraft((current) => ({ ...current, parentCategoryId: parent ? Number(parent) : null })),
              })} />
            <ActionButton label="Include categories" variant="secondary" disabled={busy} onPress={() => pickComponents(false)} />
            <ActionButton label="Exclude categories" variant="secondary" disabled={busy} onPress={() => pickComponents(true)} />
            {[['Included', draft.componentCategoryIds], ['Excluded', draft.excludedComponentCategoryIds]].map(([label, ids]) => {
              const selected = ids as number[];
              return selected.length ? <Text key={String(label)} style={[typography.caption, { color: colors.muted }]}>
                {label}: {categories.filter((item) => selected.includes(item.id)).map((item) => item.name).join(', ')}
              </Text> : null;
            })}
            <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Matching rules</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>Rules are optional when you include another grouping category.</Text>
            {draft.rules.map((item, index) => (
              <GroupingCategoryRow key={index} label={item.name || 'Matching rule ' + (index + 1)}
                description={ruleSummary(item)} onPress={busy ? undefined : () => editRule(index)} />
            ))}
            <ActionButton label="Add rule" variant="secondary" disabled={busy} onPress={() => editRule(draft.rules.length)} />
            {error ? <FeedbackNotice title="Couldn’t save the category" message={error} /> : null}
          </>
        )}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.sm } });
