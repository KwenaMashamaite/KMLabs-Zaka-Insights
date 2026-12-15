import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { formatMonth } from '../../viewmodels/transactionFormatting';
import { useTransactionCategoriesViewModel } from '../../viewmodels/useTransactionCategoriesViewModel';
import { GroupingCategoryEditor } from '../components/GroupingCategoryEditor';
import { GroupingCategoryRow } from '../components/GroupingCategoryRow';

interface TransactionCategoriesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'TransactionCategories'>;
  initialMonth?: string;
}

const workspaces = [{ value: 'ledger', label: 'Ledger' }, { value: 'categories', label: 'Categories' }, { value: 'overrides', label: 'Overrides' }] as const;
const tabs = [{ value: 'derived', label: 'Derived' }, { value: 'managed', label: 'Managed' }] as const;

export function TransactionCategoriesView({ client, navigation, initialMonth }: TransactionCategoriesViewProps) {
  const { colors } = useAppTheme();
  const vm = useTransactionCategoriesViewModel(client, initialMonth);
  const [adding, setAdding] = useState(false);
  const snapshot = vm.state.data;
  const refresh = () => { void vm.state.refresh(); };
  const refreshControl = useLoadRefreshControl(vm.state.activity, refresh);
  const month = snapshot?.month ?? initialMonth;

  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']} refreshControl={refreshControl}
      header={<ScreenHeader showBrand title="Categories" subtitle={month ? formatMonth(month) : undefined}
        titleAction={<ActionButton label="Add" disabled={!snapshot} onPress={() => setAdding(true)} />} />}>
      <View style={styles.stack}>
        <SegmentedTabs label="Transaction views" options={[...workspaces]} value="categories" onChange={(value) => {
          if (value === 'ledger') navigation.replace('Ledger');
          if (value === 'overrides') navigation.replace('FutureOverrides');
        }} />
        <SegmentedTabs label="Category views" options={[...tabs]} value="managed" onChange={(value) => {
          if (value === 'derived') navigation.replace('DerivedCategories');
        }} />
        <SearchField placeholder="Search grouping categories" value={vm.search} onChangeText={vm.setSearch} />
        <LoadBoundary state={vm.state} empty={false} loadingLabel="Loading managed categories" failureTitle="Couldn’t load categories"
          emptyTitle="No grouping categories" emptyMessage="" onRetry={refresh} refreshingLabel="Refreshing categories…">
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Grouping categories</Text>
          {vm.items.length === 0 ? (
            <Panel><Text style={[typography.body, { color: colors.muted }]}>{vm.search.trim()
              ? 'No grouping categories match your search.' : 'Add a grouping category to organise matching transactions.'}</Text></Panel>
          ) : vm.items.map((category) => {
            const rules = category.rules?.length ?? 0;
            const children = category.subcategories?.length ?? 0;
            const description = [rules + (rules === 1 ? ' rule' : ' rules'),
              category.parentCategoryName ? 'Parent: ' + category.parentCategoryName
                : children ? children + (children === 1 ? ' subcategory' : ' subcategories') : null].filter(Boolean).join(' · ');
            return <GroupingCategoryRow key={category.id} label={category.name} icon={category.icon} description={description}
              onPress={() => { if (month) navigation.navigate('GroupingCategory', { categoryId: category.id, month }); }} />;
          })}
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Transaction labels</Text>
          <GroupingCategoryRow label="Bank and custom labels" description="Used when categorising individual transactions. Labels are separate from grouping categories." />
          {snapshot?.labels.map((label) => <GroupingCategoryRow key={label.id} label={label.name} description="Custom transaction label" />)}
        </LoadBoundary>
      </View>
      {adding && snapshot ? <GroupingCategoryEditor client={client} categories={snapshot.categories}
        onClose={() => setAdding(false)} onSaved={(saved) => { vm.updateCategory(saved); setAdding(false); refresh(); }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
