import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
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
import {
  FutureOverrideIdentity, futureOverrideDate, futureOverrideKey, futureOverrideSortLabel, removeCancelledOverride,
} from '../../viewmodels/futureOverrideRules';
import { useFutureOverridesViewModel } from '../../viewmodels/useFutureOverridesViewModel';
import { FutureOverrideSortSheet } from '../components/FutureOverrideSortSheet';

interface FutureOverridesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'FutureOverrides'>;
  cancelledRule?: FutureOverrideIdentity;
}

const workspace = [{ value: 'ledger', label: 'Ledger' }, { value: 'categories', label: 'Categories' }, { value: 'overrides', label: 'Overrides' }] as const;

export function FutureOverridesView({ client, navigation, cancelledRule }: FutureOverridesViewProps) {
  const { colors } = useAppTheme();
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
      header={<ScreenHeader showBrand title="Future overrides" description="See which category rules apply to future imports." />}>
      <View style={styles.stack}>
        <SegmentedTabs label="Transaction views" options={[...workspace]} value="overrides" onChange={(value) => {
          if (value === 'ledger') navigation.replace('Ledger');
          if (value === 'categories') navigation.replace('DerivedCategories');
        }} />
        <SearchField placeholder="Search future rules" value={vm.search} onChangeText={vm.setSearch} />
        <ActionButton label={futureOverrideSortLabel(vm.sort)} accessibilityLabel={`Sort future overrides. ${futureOverrideSortLabel(vm.sort)}`}
          variant="secondary" onPress={() => setSortOpen(true)} />
        <LoadBoundary state={vm.state} loadingLabel="Loading future overrides" failureTitle="Couldn’t load future overrides"
          empty={vm.rules.length === 0}
          emptyTitle={vm.search.trim() ? 'No matching future rules' : 'No future overrides'}
          emptyMessage={vm.search.trim() ? 'Try another bank, description or category.' : 'Category overrides that apply to future imports will appear here.'}
          onRetry={reload} refreshingLabel="Refreshing future overrides…">
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Active rules</Text>
          <View style={styles.rows}>
            {vm.rules.map((rule) => (
              <Pressable key={futureOverrideKey(rule)} accessibilityRole="button"
                accessibilityLabel={`${rule.description}, ${rule.provider}, ${rule.category} to ${rule.overrideCategory}`}
                onPress={() => navigation.navigate('FutureOverrideDetail', { rule })}
                style={({ pressed }) => pressed && styles.pressed}>
                <Panel style={styles.panel}>
                  <View style={styles.row}>
                    <ControlIcon name="category" size={19} color={colors.muted} />
                    <View style={styles.copy}>
                      <Text style={[styles.title, { color: colors.text }]}>{rule.description}</Text>
                      <Text style={[typography.caption, { color: colors.muted }]}>{rule.provider} · {futureOverrideDate(rule.createdAtUtc)}</Text>
                    </View>
                    <ControlIcon name="chevron-right" size={16} color={colors.muted} />
                  </View>
                  <Text style={[typography.caption, { color: colors.informationText }]}>{rule.category} → {rule.overrideCategory}</Text>
                </Panel>
              </Pressable>
            ))}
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
  panel: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, gap: spacing.xs },
  title: { ...typography.body, fontWeight: '800' },
  pressed: { opacity: 0.78 },
});
