import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectField } from '../../../../shared/components/SelectField';
import { TextField } from '../../../../shared/components/TextField';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { descriptionMatchTypes } from '../../models/DescriptionMatchType';
import { BudgetItemFormViewModel } from '../../viewmodels/useBudgetItemFormViewModel';

type RuleStage = 'rule' | 'providers' | 'category' | 'match' | 'description';
const titles = { providers: 'Choose providers', category: 'Find a provider category', match: 'Choose description match', description: 'Find an imported description' };

export function BudgetRuleSheet({ model, onClose }: { model: BudgetItemFormViewModel; onClose: () => void }) {
  const { colors } = useAppTheme();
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
  const options = stage === 'providers' ? [...new Set([...model.providers, ...model.ruleProviders])].map((value) => ({ value, label: value }))
    : stage === 'category' ? [...new Set(['', ...model.filteredCategories, model.ruleCategory])].map((value) => ({ value, label: value || 'Any category' }))
    : stage === 'match' ? [{ value: '', label: 'Optional' }, ...descriptionMatchTypes.map((match) => ({ value: String(match.value), label: match.label }))]
    : stage === 'description' ? [...new Set([...model.filteredDescriptions, model.ruleDescription].filter(Boolean))].map((value) => ({ value, label: value }))
    : [];
  const matches = options.filter(({ label }) => label.toLowerCase().includes(query.trim().toLowerCase()));

  function applyChoice() {
    if (stage === 'providers') model.setRuleProviders(selection);
    if (stage === 'category') model.setRuleCategory(selection[0] ?? '');
    if (stage === 'description') model.setRuleDescription(selection[0] ?? '');
    if (stage === 'match') {
      const match = descriptionMatchTypes.find(({ value }) => String(value) === selection[0]);
      model.setDescriptionMatchType(match?.value ?? null);
      if (!match || (match.value === 1 && !model.filteredDescriptions.includes(model.ruleDescription))) model.setRuleDescription('');
    }
    setStage('rule');
  }

  // Closing a picker returns to the editor. Give the new stage its own dismissal state.
  return (
    <BottomSheet key={stage} visible title={stage === 'rule' ? (edit ? 'Edit matching rule' : 'Add matching rule') : titles[stage]}
      subtitle={stage === 'rule' ? 'Match imported transactions to this budget item.' : undefined} onClose={close}
      footer={<SheetActionFooter>
        {stage === 'rule' ? (
          <ActionButton label={edit ? 'Save rule' : 'Add rule'} disabled={!model.rulesState.data || !model.canAddRule}
            onPress={() => { if (model.addRule()) onClose(); }} />
        ) : <ActionButton label="Done" onPress={applyChoice}
          disabled={!model.rulesState.data || (stage === 'description' && !selection.length)} />}
      </SheetActionFooter>}>
      <LoadBoundary state={model.rulesState} loadingLabel="Loading matching rules" failureTitle="Couldn’t load matching options"
        empty={false} emptyTitle="" emptyMessage="" onRetry={() => { void model.rulesState.refresh(); }}>
        <View style={styles.stack}>
          {stage === 'rule' ? (
            <>
              <TextField label="Rule name (optional)" placeholder="Enter a rule name" value={model.ruleName} onChangeText={model.setRuleName} />
              <SelectField label="Providers" value={model.ruleProviders.join(', ') || 'Choose providers'}
                onPress={() => open('providers', model.ruleProviders)} />
              <SelectField label="Provider category" value={model.ruleCategory || 'Any category'}
                disabled={!model.ruleProviders.length} onPress={() => open('category', [model.ruleCategory])} />
              <SelectField label="Description match" value={matchLabel ?? 'Optional'}
                onPress={() => open('match', [model.descriptionMatchType ? String(model.descriptionMatchType) : ''])} />
              {model.descriptionMatchType === 1 ? (
                <SelectField label="Imported description" value={model.ruleDescription || 'Choose an imported description'}
                  disabled={!model.ruleProviders.length} onPress={() => open('description', model.ruleDescription ? [model.ruleDescription] : [])} />
              ) : model.descriptionMatchType !== null ? (
                <TextField label="Description text" placeholder="Enter text to match" value={model.ruleDescription} onChangeText={model.setRuleDescription} />
              ) : null}
              {!model.canAddRule ? (
                <Text style={[typography.body, { color: colors.muted }]}>
                  Choose at least one provider and a category or description.
                </Text>
              ) : null}
            </>
          ) : (
            <>
              {stage !== 'match' ? <SearchField placeholder="Search options" value={query} onChangeText={setQuery} /> : null}
              {matches.length ? matches.map(({ value, label }) => {
                const selected = selection.includes(value);
                return <SelectablePanel key={value} label={label} selected={selected} multiple={stage === 'providers'}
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
});
