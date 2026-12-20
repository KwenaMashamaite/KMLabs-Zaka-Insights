import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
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
const titles = { providers: 'Statement providers', category: 'Statement category', match: 'Description match', description: 'Transaction description' };

export function BudgetRuleSheet({ model, itemName, onClose }: { model: BudgetItemFormViewModel; itemName?: string; onClose: () => void }) {
  const { colors } = useAppTheme();
  const refresh = useLoadRefreshControl(model.rulesState.activity, () => { void model.rulesState.refresh(); });
  const [stage, setStage] = useState<RuleStage>('rule');
  const [selection, setSelection] = useState<string[]>([]);
  const [query, setQuery] = useState('');
  const close = () => { if (stage === 'rule') onClose(); else setStage('rule'); };
  const open = (next: RuleStage, selected: string[]) => {
    setQuery('');
    setSelection(selected);
    setStage(next);
  };
  const edit = model.editingRuleIndex !== null;
  const matchLabel = descriptionMatchTypes.find((choice) => choice.value === model.descriptionMatchType)?.label;
  const providersLabel = model.ruleProviders.map((provider) => bankProviderPresentation(provider).label).join(', ');
  const options = stage === 'providers' ? [...new Set([...model.providers, ...model.ruleProviders])].map((value) => ({ value, label: bankProviderPresentation(value).label }))
    : stage === 'category' ? [...new Set(['', ...model.filteredCategories, model.ruleCategory])].map((value) => ({ value, label: value || 'Any category' }))
    : stage === 'match' ? [{ value: '', label: 'Optional' }, ...descriptionMatchTypes.map((match) => ({ value: String(match.value), label: match.label }))]
    : stage === 'description' ? ['', ...model.filteredDescriptions].map((value) => ({ value, label: value || 'Any description' }))
    : [];
  const matches = options.filter(({ label }) => label.toLowerCase().includes(query.trim().toLowerCase()));

  function applyChoice() {
    if (stage === 'providers' && (selection.length !== model.ruleProviders.length || selection.some((provider) => !model.ruleProviders.includes(provider)))) {
      model.setRuleProviders(selection);
      model.setRuleCategory('');
      model.setRuleDescription('');
    }
    if (stage === 'category') {
      const category = selection[0] ?? '';
      if (category !== model.ruleCategory) model.setRuleDescription('');
      model.setRuleCategory(category);
    }
    if (stage === 'description') {
      const description = selection[0] ?? '';
      model.setRuleDescription(description);
      if (description) model.setDescriptionMatchType(1);
    }
    if (stage === 'match') {
      const match = descriptionMatchTypes.find(({ value }) => String(value) === selection[0]);
      model.setDescriptionMatchType(match?.value ?? null);
      if (!match || (match.value === 1 && !model.filteredDescriptions.includes(model.ruleDescription))) model.setRuleDescription('');
    }
    setStage('rule');
  }

  // Closing a picker returns to the editor. Give the new stage its own dismissal state.
  return (
    <BottomSheet key={stage} visible refreshControl={stage === 'match' ? undefined : refresh} title={stage === 'rule' ? (edit ? 'Edit matching rule' : itemName ? 'New matching rule' : 'Add matching rule') : titles[stage]}
      subtitle={stage === 'rule' ? (itemName ? `Choose which transactions to add to “${itemName.trim()}”.` : 'Match imported transactions to this budget item.')
        : stage === 'providers' ? 'Choose one or more banks for this rule.'
        : stage === 'description' ? [providersLabel, model.ruleCategory].filter(Boolean).join(' · ') : undefined} onClose={close}
      footer={<SheetActionFooter>
        {stage === 'rule' ? (
          <ActionButton label={edit ? 'Save rule' : itemName ? 'Use rule' : 'Add rule'} disabled={!model.rulesState.data || !model.canAddRule}
            onPress={() => { if (model.addRule()) onClose(); }} />
        ) : <ActionButton label="Apply" onPress={applyChoice}
          disabled={!model.rulesState.data || (stage === 'description' && !selection.length)} />}
      </SheetActionFooter>}>
      <LoadBoundary state={model.rulesState} loadingLabel="Loading matching rules" failureTitle="Couldn’t load matching options"
        empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void model.rulesState.refresh(); }}>
        <View style={styles.stack}>
          {stage === 'rule' ? (
            <>
              <TextField label="Rule name (optional)" placeholder="Enter a rule name" value={model.ruleName} onChangeText={model.setRuleName} />
              <SelectField label="Statement providers" value={providersLabel || 'Choose providers'}
                onPress={() => open('providers', model.ruleProviders)} />
              <View style={styles.guide}>
                <ControlIcon name="info" size={16} color={colors.informationText} />
                <Text style={[typography.caption, styles.guideText, { color: colors.informationText }]}>
                  Choose a statement category, a transaction description, or both.
                </Text>
              </View>
              <SelectField label="Statement category (optional)" value={model.ruleCategory || 'Any category'}
                disabled={!model.ruleProviders.length} onPress={() => open('category', [model.ruleCategory])} />
              {model.descriptionMatchType === 2 || model.descriptionMatchType === 3 ? (
                <TextField label="Transaction description (optional)" placeholder="Enter text to match" value={model.ruleDescription} onChangeText={model.setRuleDescription} />
              ) : (
                <SelectField label="Transaction description (optional)" value={model.ruleDescription || 'Any description'}
                  disabled={!model.ruleProviders.length} onPress={() => open('description', [model.ruleDescription])} />
              )}
              <SelectField label="Description match" value={matchLabel ?? 'Choose how to match'}
                onPress={() => open('match', [model.descriptionMatchType ? String(model.descriptionMatchType) : ''])} />
            </>
          ) : (
            <>
              {(stage === 'category' || stage === 'description') ? <SearchField placeholder={stage === 'description' ? 'Search descriptions' : 'Search categories'} value={query} onChangeText={setQuery} /> : null}
              {matches.length ? matches.map(({ value, label }) => {
                const selected = selection.includes(value);
                return <BudgetSetupChoice key={value} label={label} leading={stage === 'providers' ? <BankProviderIcon provider={value} /> : undefined} selected={selected} multiple={stage === 'providers'}
                  onPress={() => setSelection((previous) => stage === 'providers'
                    ? (selected ? previous.filter((entry) => entry !== value) : [...previous, value]) : [value])} />;
              }) : <Text style={[typography.body, { color: colors.muted }]}>{query.trim() ? 'No matching options.' : 'No options available.'}</Text>}
            </>
          )}
        </View>
      </LoadBoundary>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.sm },
  guide: { alignItems: 'center', flexDirection: 'row', gap: spacing.sm },
  guideText: { flex: 1 },
});
