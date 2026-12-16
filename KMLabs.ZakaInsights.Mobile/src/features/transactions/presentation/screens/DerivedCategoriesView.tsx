import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SelectField } from '../../../../shared/components/SelectField';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useDerivedCategoriesViewModel } from '../../viewmodels/useDerivedCategoriesViewModel';
import { formatMonth, formatMoney } from '../../viewmodels/transactionFormatting';

interface DerivedCategoriesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'DerivedCategories'>;
}

const workspaces = [
  { value: 'ledger', label: 'Ledger' }, { value: 'categories', label: 'Categories' }, { value: 'overrides', label: 'Overrides' },
] as const;
const categoryTabs = [{ value: 'derived', label: 'Derived' }, { value: 'managed', label: 'Managed' }] as const;

export function DerivedCategoriesView({ client, navigation }: DerivedCategoriesViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useDerivedCategoriesViewModel(client);
  const [periodOpen, setPeriodOpen] = useState(false);
  const [pendingMonth, setPendingMonth] = useState<string>();
  const { state, month, months, items } = viewModel;
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const closePeriod = () => { setPeriodOpen(false); setPendingMonth(undefined); };

  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']} refreshControl={refreshControl}
      header={<ScreenHeader showBrand title="Categories" description="Explore the categories in your imported transactions." subtitle={month ? formatMonth(month) : undefined} />}
    >
      <View style={styles.stack}>
        <SegmentedTabs label="Transaction views" options={[...workspaces]} value="categories" onChange={(value) => {
          if (value === 'ledger') {
            navigation.replace('Ledger');
          } else if (value === 'overrides') {
            navigation.replace('FutureOverrides');
          }
        }} />
        <SegmentedTabs label="Category views" options={[...categoryTabs]} value="derived" onChange={(value) => {
          if (value === 'managed') {
            navigation.replace('TransactionCategories', { month });
          }
        }} />
        <SelectField label="Period" value={month ? formatMonth(month) : 'Imported statement month'}
          disabled={!months.length} expanded={periodOpen} onPress={() => { setPendingMonth(month); setPeriodOpen(true); }} />
        <LoadBoundary state={state} loadingLabel="Loading derived categories" failureTitle="Couldn’t load categories"
          empty={items.length === 0} emptyTitle="No categories in this period"
          emptyMessage="Categories appear after transactions are imported for this period."
          onRetry={refresh} refreshingLabel="Refreshing categories…">
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Categories in this period</Text>
          <View style={styles.rows}>
            {items.map((item) => {
              const count = item.transactionCount + (item.transactionCount === 1 ? ' transaction' : ' transactions');
              return (
                <Pressable key={item.name} accessibilityRole="button" accessibilityLabel={`${item.name}, ${count}, ${formatMoney(item.amount)}`}
                  onPress={() => { if (month) navigation.navigate('CategoryBreakdown', { category: item.name, month }); }}
                  style={({ pressed }) => pressed && styles.pressed}
                >
                  <Panel style={styles.row}>
                    <View style={[styles.icon, { backgroundColor: colors.surfaceRaised }]}>
                      <ControlIcon name="category" color={colors.muted} size={18} />
                    </View>
                    <View style={styles.rowCopy}>
                      <Text style={[styles.name, { color: colors.text }]}>{item.name}</Text>
                      <Text style={[typography.caption, { color: colors.muted }]}>{count}</Text>
                    </View>
                    <Text style={[styles.amount, { color: colors.text }]}>{formatMoney(item.amount)}</Text>
                    <ControlIcon name="chevron-right" color={colors.muted} size={16} />
                  </Panel>
                </Pressable>
              );
            })}
          </View>
        </LoadBoundary>
      </View>
      {periodOpen ? (
        <ConfirmationSheet visible title="Choose a period" subtitle="Select an imported statement month."
          confirmLabel="Use period" confirmDisabled={!pendingMonth || !months.includes(pendingMonth)}
          onCancel={closePeriod} onConfirm={() => {
            if (pendingMonth && months.includes(pendingMonth)) {
              if (pendingMonth !== month) {
                viewModel.selectMonth(pendingMonth);
              }
              closePeriod();
            }
          }}
        >
          {months.map((option) => (
            <SelectablePanel key={option} label={formatMonth(option)} selected={pendingMonth === option} onPress={() => setPendingMonth(option)} />
          ))}
        </ConfirmationSheet>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  rows: { gap: spacing.sm },
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.sm },
  rowCopy: { flexGrow: 1, flexShrink: 1, minWidth: 84, gap: spacing.xs },
  name: { ...typography.body, fontWeight: '700' },
  amount: { ...typography.body, fontWeight: '800', flexShrink: 1 },
  icon: { width: 36, height: 36, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
  pressed: { opacity: 0.78 },
});
