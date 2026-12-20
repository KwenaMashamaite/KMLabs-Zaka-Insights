import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SearchField } from '../../../../shared/components/SearchField';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import {
  FutureOverrideIdentity, futureOverrideKey, futureOverrideSortLabel, removeCancelledOverride,
} from '../../viewmodels/futureOverrideRules';
import { useFutureOverridesViewModel } from '../../viewmodels/useFutureOverridesViewModel';
import { FutureOverrideSortSheet } from '../components/FutureOverrideSortSheet';
import { ImportRuleListCard } from '../components/ImportRuleCards';
import { categoryWorkspaceTabs, categorySubpanels } from '../components/TransactionTabs';

interface FutureOverridesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'FutureOverrides'>;
  cancelledRule?: FutureOverrideIdentity;
  month?: string;
}

export function FutureOverridesView({ client, navigation, cancelledRule, month }: FutureOverridesViewProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const vm = useFutureOverridesViewModel(client);
  const [sortOpen, setSortOpen] = useState(false);
  const { refresh, updateData } = vm.state;
  const reload = () => { void refresh(); };
  const refreshControl = useLoadRefreshControl(vm.state.activity, reload);

  useEffect(() => {
    if (cancelledRule) {
      updateData((rules) => removeCancelledOverride(rules, cancelledRule));
      navigation.setParams({ cancelledRule: undefined });
    }
  }, [cancelledRule, navigation, updateData]);

  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']} refreshControl={refreshControl}
      header={<ScreenHeader title="Categories" description="Organise transactions and budgets with categories." />}>
      <View style={styles.stack}>
        <PanelTabs label="Transaction views" options={categoryWorkspaceTabs} value="categories" onChange={(value) => {
          if (value === 'ledger') navigation.replace('Ledger');
        }} />
        <PanelTabs level="nested" label="Category views" options={categorySubpanels} value="importRules" onChange={(value) => {
          if (value === 'derived') navigation.replace('DerivedCategories', { month });
          if (value === 'managed') navigation.replace('TransactionCategories', { month: month === 'all' ? undefined : month });
        }} />
        <View style={styles.hint}>
          <ControlIcon name="info" color={colors.informationText} size={18} />
          <Text style={[typography.body, styles.copy, { color: colors.informationText }]}>Import rules are created when you change a transaction’s category, enable Future imports and save. On future imports, matching transactions use your chosen category instead of the bank’s.</Text>
        </View>
        <SearchField placeholder="Search rules" value={vm.search} onChangeText={vm.setSearch} />
        <View style={styles.heading}>
          <Text accessibilityRole="header" style={[typography.contentHeading, styles.copy, { color: colors.text }]}>Active rules</Text>
          <Pressable accessibilityRole="button" accessibilityLabel={'Sort rules, ' + futureOverrideSortLabel(vm.sort)}
            onPress={() => { recordInteraction(); setSortOpen(true); }} style={({ pressed }) => [styles.sort, pressed && styles.pressed]}>
            <ControlIcon name="sort" color={colors.informationText} size={20} />
            <Text style={[typography.caption, styles.sortLabel, { color: colors.informationText }]}>{futureOverrideSortLabel(vm.sort)}</Text>
          </Pressable>
        </View>
        <LoadBoundary state={vm.state} loadingLabel="Loading import rules" failureTitle="Couldn’t load import rules"
          empty={vm.rules.length === 0}
          emptyTitle={vm.search.trim() ? 'No matching rules' : 'No active import rules'}
          emptyMessage={vm.search.trim() ? 'Try another bank, description or category.' : 'Rules you create when changing categories for future imports will appear here.'}
          onRetry={reload}>
          <View style={styles.rows}>
            {vm.rules.map((rule) => <ImportRuleListCard key={futureOverrideKey(rule)} rule={rule}
              onPress={() => navigation.navigate('FutureOverrideDetail', { rule, month })} />)}
          </View>
        </LoadBoundary>
      </View>
      {sortOpen ? <FutureOverrideSortSheet sort={vm.sort} onClose={() => setSortOpen(false)}
        onApply={(sort) => { vm.setSort(sort); setSortOpen(false); }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  rows: { gap: spacing.sm },
  hint: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.xs },
  heading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0 },
  sort: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minHeight: 44, maxWidth: '60%' },
  sortLabel: { fontWeight: '700', flexShrink: 1 },
  pressed: { opacity: 0.78 },
});
