import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { categoryPickerHasSelection, categoryPickerKey, partitionFilterCategories } from '../../../transactions/viewmodels/transactionFilterCategories';
import { useCategoryIconPreferences } from '../../../transactions/presentation/CategoryIconPreferences';
import { TransactionCategoryArtwork } from '../../../transactions/presentation/components/TransactionCategoryBadge';
import { TransactionCategoryPickerContent } from '../../../transactions/presentation/components/TransactionCategoryPickerContent';
import { BudgetSetupField } from './BudgetSetupField';
import { BudgetSetupChoice } from './BudgetSetupChoice';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectField } from '../../../../shared/components/SelectField';
import { TextField } from '../../../../shared/components/TextField';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { descriptionMatchTypes } from '../../models/DescriptionMatchType';
import { BudgetItemFormViewModel } from '../../viewmodels/useBudgetItemFormViewModel';

type RuleStage = 'rule' | 'providers' | 'category' | 'match' | 'description';
const titles = { providers: 'Statement providers', category: 'Choose a category', match: 'Description match', description: 'Transaction description' };

const matchGuidance = {
  1: 'The entire description must match.',
  2: 'The text can appear anywhere in the description.',
  3: 'The description must leave out this text.',
};

export function BudgetRuleSheet({ model, itemName, onClose, onRemove }: {
  model: BudgetItemFormViewModel; itemName?: string; onClose: () => void; onRemove?: () => void;
}) {
  const { colors } = useAppTheme();
  const [stage, setStage] = useState<RuleStage>('rule');
  const [selection, setSelection] = useState<string[]>([]);
  const [query, setQuery] = useState('');
  const { iconFor } = useCategoryIconPreferences();
  const custom = model.customCategoriesState;
  const choices = custom.data && model.rulesState.data ? partitionFilterCategories(model.filteredCategories, custom.data) : undefined;
  const categoryState = {
    ...custom, data: choices, failure: custom.failure ?? model.rulesState.failure,
    activity: model.rulesState.activity !== 'idle' ? model.rulesState.activity : custom.activity,
    refresh: async () => { await Promise.all([custom.refresh(), model.rulesState.refresh()]); },
  };
  const refresh = useLoadRefreshControl(stage === 'category' ? categoryState.activity : model.rulesState.activity, () => {
    if (stage === 'category') void categoryState.refresh();
    else void model.rulesState.refresh();
  });
  const close = () => { if (stage === 'rule') onClose(); else setStage('rule'); };
  const open = (next: RuleStage, selected: string[]) => {
    setQuery('');
    setSelection(selected);
    setStage(next);
  };
  const edit = model.editingRuleIndex !== null;
  const matchLabel = descriptionMatchTypes.find((choice) => choice.value === model.descriptionMatchType)?.label;
  const providersLabel = model.ruleProviders.map((provider) => bankProviderPresentation(provider).label).join(', ');
  const customCategory = custom.data?.find(({ name }) => categoryPickerKey(name) === categoryPickerKey(model.ruleCategory));
  const categoryProviders = model.ruleOptions.filter(({ provider, categories }) => model.ruleProviders.includes(provider)
    && categories.some((name) => categoryPickerKey(name) === categoryPickerKey(model.ruleCategory)));
  const categorySource = customCategory ? 'Custom category' : ['Bank category',
    ...categoryProviders.map(({ provider }) => bankProviderPresentation(provider).label)].join(' · ');
  const options: { value: string; label: string; description?: string }[] = stage === 'providers' ? [...new Set([...model.providers, ...model.ruleProviders])].map((value) => ({ value, label: bankProviderPresentation(value).label }))
    : stage === 'match' ? descriptionMatchTypes.map((match) => ({ value: String(match.value), label: match.label, description: matchGuidance[match.value] }))
    : stage === 'description' ? ['', ...model.filteredDescriptions].map((value) => ({ value, label: value || 'Any description' }))
    : [];
  const matches = options.filter(({ label }) => label.toLowerCase().includes(query.trim().toLowerCase()));
  const validDescriptionChoice = (choice?: string) => choice === '' || (choice !== undefined &&
    model.filteredDescriptions.some((description) => categoryPickerKey(description) === categoryPickerKey(choice)));

  function applyChoice() {
    if (stage === 'providers') model.setRuleProviders(selection);
    if (stage === 'category') {
      const category = selection[0] ?? '';
      if (!categoryPickerHasSelection(choices, category, true)) return;
      if (category !== model.ruleCategory) model.setRuleDescription('');
      model.setRuleCategory(category);
    }
    if (stage === 'description') {
      const description = selection[0];
      if (description === undefined || !validDescriptionChoice(description)) return;
      model.setRuleDescription(description);
      if (description) model.setDescriptionMatchType(1);
    }
    if (stage === 'match') {
      const match = descriptionMatchTypes.find(({ value }) => String(value) === selection[0]);
      model.setDescriptionMatchType(match?.value ?? null);
      if (!match || (match.value === 1 && !validDescriptionChoice(model.ruleDescription))) model.setRuleDescription('');
    }
    setStage('rule');
  }

  // Closing a picker returns to the editor. Give the new stage its own dismissal state.
  return (
    <BottomSheet key={stage} visible refreshControl={stage === 'match' ? undefined : refresh} title={stage === 'rule' ? (edit ? 'Edit matching rule' : itemName ? 'New matching rule' : 'Add matching rule') : titles[stage]}
      subtitle={stage === 'rule' ? (itemName ? `Choose which transactions to add to “${itemName.trim()}”.` : 'Match imported transactions to this budget item.')
        : stage === 'providers' ? 'Choose one or more banks for this rule.'
        : stage === 'match' ? (model.ruleDescription ? `Choose how to match “${model.ruleDescription}”.` : 'Choose how to match a transaction description.')
        : stage === 'description' ? [providersLabel, model.ruleCategory].filter(Boolean).join(' · ') : undefined} onClose={close}
      footer={<SheetActionFooter>
        {stage === 'rule' ? (
          <ActionButton label={edit ? 'Save rule' : itemName ? 'Use rule' : 'Add rule'} disabled={!model.rulesState.data || !model.canAddRule}
            onPress={() => { if (model.addRule()) onClose(); }} />
        ) : <ActionButton label="Apply" onPress={applyChoice}
          disabled={!model.rulesState.data || (stage === 'category' && !categoryPickerHasSelection(choices, selection[0], true))
            || (stage === 'description' && !validDescriptionChoice(selection[0])) || (stage === 'match' && !selection.length)} />}
      </SheetActionFooter>}>
      {stage === 'category' ? <View style={styles.stack}>
        <TransactionCategoryPickerContent selected={selection[0]} state={categoryState} allowAny
          bankGuidance={model.ruleProviders.length > 1
            ? 'Only categories available at every selected bank are shown.'
            : 'These categories come from statements imported from the bank you selected.'}
          customGuidance="You can use the same custom category across all the banks you select for this rule."
          onSelect={(value) => setSelection([value])} />
      </View> : <LoadBoundary state={model.rulesState} loadingLabel="Loading matching rules" failureTitle="Couldn’t load matching options"
        empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void model.rulesState.refresh(); }}>
        <View style={styles.stack}>
          {stage === 'rule' ? (
            <>
              <TextField label="Rule name (optional)" placeholder="Enter a rule name" value={model.ruleName} onChangeText={model.setRuleName} />
              <BudgetSetupField label="Statement providers" value={providersLabel || 'Choose providers'}
                leading={model.ruleProviders.length ? <View style={styles.logos}>{model.ruleProviders.slice(0, 3).map((provider) =>
                  <BankProviderIcon key={provider} provider={provider} size={24} />)}</View> : undefined}
                onPress={() => open('providers', model.ruleProviders)} />
              <View style={styles.guide}>
                <ControlIcon name="info" size={16} color={colors.informationText} />
                <Text style={[typography.caption, styles.guideText, { color: colors.informationText }]}>
                  Choose a bank or custom category, a transaction description, or both.
                </Text>
              </View>
              <BudgetSetupField label="Transaction category (optional)" value={model.ruleCategory || 'Any category'}
                description={model.ruleCategory ? categorySource : undefined}
                leading={model.ruleCategory ? <TransactionCategoryArtwork category={model.ruleCategory}
                  icon={customCategory?.icon ?? iconFor(model.ruleCategory)} size={28} /> : undefined}
                disabled={!model.ruleProviders.length} onPress={() => open('category', [model.ruleCategory])} />
              {!!model.rulesState.data && !!custom.data && !model.ruleCategoryAvailable ? (
                <Text style={[typography.caption, { color: colors.muted }]}>
                  This category isn’t available at every selected bank. Choose another category or Any category.
                </Text>
              ) : null}
              {model.descriptionMatchType === 2 || model.descriptionMatchType === 3 ? (
                <TextField label="Transaction description (optional)" placeholder="Enter text to match" value={model.ruleDescription} onChangeText={model.setRuleDescription} />
              ) : (
                <SelectField label="Transaction description (optional)" value={model.ruleDescription || 'Any description'}
                  disabled={!model.ruleProviders.length} onPress={() => open('description', [model.ruleDescription])} />
              )}
              <SelectField label="Description match" value={matchLabel ?? 'Choose how to match'}
                onPress={() => open('match', model.descriptionMatchType ? [String(model.descriptionMatchType)] : [])} />
              {edit && onRemove ? <ActionButton label="Remove from draft" icon="trash" variant="secondary" onPress={onRemove} /> : null}
            </>
          ) : (
            <>
              {stage === 'description' ? <>
                {model.ruleProviders.length > 1 ? (
                  <Text style={[typography.caption, { color: colors.muted }]}>
                    Only descriptions available at every selected bank are shown.
                  </Text>
                ) : null}
                <SearchField placeholder="Search descriptions" value={query} onChangeText={setQuery} />
              </> : null}
              {matches.length ? matches.map(({ value, label, description }) => {
                const selected = selection.includes(value);
                return <BudgetSetupChoice key={value} label={label} description={description} leading={stage === 'providers' ? <BankProviderIcon provider={value} /> : undefined} selected={selected} multiple={stage === 'providers'}
                  onPress={() => setSelection((previous) => stage === 'providers'
                    ? (selected ? previous.filter((entry) => entry !== value) : [...previous, value]) : [value])} />;
              }) : <Text style={[typography.body, { color: colors.muted }]}>{query.trim() ? 'No matching options.' : 'No options available.'}</Text>}
            </>
          )}
        </View>
      </LoadBoundary>}
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  guide: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm },
  guideText: { flex: 1 },
  logos: { flexDirection: 'row', gap: spacing.xs },
});
