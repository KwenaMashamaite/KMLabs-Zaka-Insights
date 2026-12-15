import { Pressable, Text, TextInput, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { descriptionMatchTypes } from '../../models/DescriptionMatchType';
import { BudgetItemFormViewModel } from '../../viewmodels/useBudgetItemFormViewModel';
import { BudgetStyles } from '../budgetStyles';

interface BudgetRuleSheetProps {
  onClose: () => void;
  styles: BudgetStyles;
  viewModel: BudgetItemFormViewModel;
  visible: boolean;
}

export function BudgetRuleSheet({ onClose, styles, viewModel, visible }: BudgetRuleSheetProps) {
  const canAddRule = viewModel.ruleProviders.length > 0 && (viewModel.ruleCategory.trim() !== '' || viewModel.ruleDescription.trim() !== '') && (!viewModel.ruleDescription.trim() || viewModel.descriptionMatchType != null);
  return (
    <BottomSheet visible={visible} eyebrow="Budget rule" title={viewModel.rules.length ? 'Add or edit rule' : 'Add rule'}
      subtitle="Match imported transactions to this budget item." onClose={onClose}
      footer={<View style={styles.sheetActions}>
        <ActionButton label="Cancel" variant="secondary" onPress={onClose} style={{ flex: 1 }} />
        <ActionButton label={viewModel.rules.length ? 'Save rule' : 'Add rule'} disabled={!canAddRule} onPress={() => { viewModel.addRule(); if (canAddRule) { onClose(); } }} style={{ flex: 1 }} />
      </View>}>
      <View style={styles.sheetFields}><View><Text style={styles.fieldLabel}>Rule name (optional)</Text><TextInput onChangeText={viewModel.setRuleName} placeholder="Groceries" placeholderTextColor="#858585" style={styles.field} value={viewModel.ruleName} /></View><Text style={styles.fieldLabel}>Providers</Text><View style={styles.iconGrid}>{viewModel.providers.map((provider) => { const active = viewModel.ruleProviders.includes(provider); return <Pressable key={provider} onPress={() => viewModel.setRuleProviders(active ? viewModel.ruleProviders.filter((value) => value !== provider) : [...viewModel.ruleProviders, provider])} style={[styles.componentButton, active && styles.componentButtonActive]}><Text style={[styles.componentButtonText, active && styles.componentButtonTextActive]}>{provider}</Text></Pressable>; })}</View><View><Text style={styles.fieldLabel}>Category</Text><TextInput onChangeText={viewModel.setRuleCategory} placeholder="Search categories" placeholderTextColor="#858585" style={styles.field} value={viewModel.ruleCategory} />{viewModel.ruleProviders.length > 0 ? <View style={styles.sheetFields}>{viewModel.filteredCategories.slice(0, 10).map((category) => <Pressable key={category} onPress={() => viewModel.setRuleCategory(category)} style={styles.option}><Text style={styles.optionText}>{category}</Text></Pressable>)}</View> : null}</View><View><Text style={styles.fieldLabel}>Description match</Text><View style={styles.iconGrid}>{descriptionMatchTypes.map((match) => <Pressable key={match.value} onPress={() => viewModel.setDescriptionMatchType(match.value)} style={[styles.componentButton, viewModel.descriptionMatchType === match.value && styles.componentButtonActive]}><Text style={[styles.componentButtonText, viewModel.descriptionMatchType === match.value && styles.componentButtonTextActive]}>{match.label}</Text></Pressable>)}</View></View><View><Text style={styles.fieldLabel}>Description text {viewModel.descriptionMatchType === 1 ? '(choose exact value)' : ''}</Text><TextInput onChangeText={(value) => { viewModel.setDescriptionSearch(value); viewModel.setRuleDescription(value); }} placeholder="Checkers" placeholderTextColor="#858585" style={styles.field} value={viewModel.ruleDescription} />{viewModel.descriptionMatchType === 1 && viewModel.ruleProviders.length > 0 ? <View style={styles.sheetFields}>{viewModel.filteredDescriptions.slice(0, 10).map((description) => <Pressable key={description} onPress={() => { viewModel.setRuleDescription(description); viewModel.setDescriptionSearch(description); }} style={styles.option}><Text style={styles.optionText}>{description}</Text></Pressable>)}</View> : null}</View></View>
    </BottomSheet>
  );
}
