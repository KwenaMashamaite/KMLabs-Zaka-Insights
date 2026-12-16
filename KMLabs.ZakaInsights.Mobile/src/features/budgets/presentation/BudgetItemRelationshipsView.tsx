import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { Text, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { descriptionMatchTypes } from '../models/DescriptionMatchType';
import { formatCurrency, formatLongMonth } from '../viewmodels/budgetFormatting';
import { BudgetStackParamList } from './BudgetNavigation';
import { BudgetItemIcon } from './components/BudgetItemIcon';

export function BudgetItemRelationshipsView({ route, navigation }: NativeStackScreenProps<BudgetStackParamList, 'BudgetItemRelationships'>) {
  const { colors } = useAppTheme();
  const { budget, item, items } = route.params;
  const hasRelationships = item.parentBudgetItemName || item.transactionCategoryName || item.components.length || item.rules.length;
  const related = (id: number | null | undefined, title: string, description: string) => {
    const record = items.find((candidate) => candidate.id === id);
    return (
      <SheetAction leading={<BudgetItemIcon icon={record?.icon} size={36} />} label={title} hint={description} onPress={() => {
        if (record) navigation.push('BudgetItemDetail', { budget, budgetItem: record });
        else navigation.push('BudgetReference', { title, subtitle: 'Related budget item', facts: [{ label: 'Relationship', value: description }] });
      }} />
    );
  };

  return (
    <Screen header={<ScreenHeader title="Rules & relationships" description="See how matching rules, categories and components relate to this item." eyebrow="Budgets" onBack={navigation.goBack}
      subtitle={`${item.name} · ${formatLongMonth(budget.month)}`} />}>
      <View style={{ gap: spacing.sm }}>
        {item.parentBudgetItemName ? <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Parent budget item</Text>
          {related(item.parentBudgetItemId, item.parentBudgetItemName, 'Included component')}
        </> : null}
        {item.transactionCategoryName ? <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Category</Text>
          <SheetAction icon="category" label={item.transactionCategoryName} hint="Managed transaction category" onPress={() => {
            navigation.push('BudgetReference', { title: item.transactionCategoryName ?? 'Category', subtitle: 'Managed transaction category',
              facts: [{ label: 'Budget item', value: item.name }] });
          }} />
        </> : null}
        {item.components.length ? <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Components</Text>
          {item.components.map((entry) => (
            <View key={entry.budgetItemId}>{related(entry.budgetItemId, entry.name,
              `${entry.isExcluded ? 'Excluded' : 'Included'} · ${formatCurrency(entry.amount)}`)}</View>
          ))}
        </> : null}
        {item.rules.length ? <>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Matching rules</Text>
          {item.rules.map((rule, index) => {
            const title = rule.name || rule.category || rule.descriptionValue || 'Matching rule';
            const match = descriptionMatchTypes.find((choice) => choice.value === rule.descriptionMatchType);
            return <SheetAction key={`${rule.id}:${index}`} icon="category" label={title}
              hint={[rule.provider || 'Any provider', rule.category, match?.label].filter(Boolean).join(' · ')}
              onPress={() => navigation.push('BudgetReference', { title, subtitle: 'Configured budget rule', facts: [
                { label: 'Provider', value: rule.provider || 'Any provider' },
                { label: 'Provider category', value: rule.category || 'Any category' },
                ...(match ? [{ label: 'Match mode', value: match.label }] : []),
                ...(rule.descriptionValue ? [{ label: 'Description text', value: rule.descriptionValue }] : []),
              ] })} />;
          })}
        </> : null}
        {!hasRelationships ? <FeedbackNotice title="No rules or relationships" message="There are no category, component or matching rule details for this item." tone="info" /> : null}
      </View>
    </Screen>
  );
}

export function BudgetReferenceView({ route, navigation }: NativeStackScreenProps<BudgetStackParamList, 'BudgetReference'>) {
  const { colors } = useAppTheme();
  const { title, subtitle, facts } = route.params;
  return <Screen header={<ScreenHeader title={title} description="Review the linked details for this budget item." subtitle={subtitle} eyebrow="Budgets" onBack={navigation.goBack} />}>
    {facts.map(({ label, value }) => <Panel key={label}>
      <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.body, { color: colors.text }]}>{value}</Text>
    </Panel>)}
  </Screen>;
}
