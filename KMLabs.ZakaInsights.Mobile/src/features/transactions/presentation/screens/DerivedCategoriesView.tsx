import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useDerivedCategoriesViewModel } from '../../viewmodels/useDerivedCategoriesViewModel';
import { formatMonth, formatMoney } from '../../viewmodels/transactionFormatting';
import { GroupingCategoryRow } from '../components/GroupingCategoryRow';

interface DerivedCategoriesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'DerivedCategories'>;
  initialMonth?: string;
}

const workspaces = [
  { value: 'ledger', label: 'Ledger' }, { value: 'categories', label: 'Categories' }, { value: 'overrides', label: 'Overrides' },
] as const;
const categoryTabs = [{ value: 'derived', label: 'From statements' }, { value: 'managed', label: 'My categories' }] as const;

export function DerivedCategoriesView({ client, navigation, initialMonth }: DerivedCategoriesViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useDerivedCategoriesViewModel(client, initialMonth);
  const [periodOpen, setPeriodOpen] = useState(false);
  const [pendingMonth, setPendingMonth] = useState<string>();
  const { state, month, months, items } = viewModel;
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const closePeriod = () => { setPeriodOpen(false); setPendingMonth(undefined); };

  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']} refreshControl={refreshControl}
      header={<ScreenHeader title="Categories" description="Organise transactions and budgets with categories." />}
    >
      <View style={styles.stack}>
        <PanelTabs label="Transaction views" options={[...workspaces]} value="categories" onChange={(value) => {
          if (value === 'ledger') {
            navigation.replace('Ledger');
          } else if (value === 'overrides') {
            navigation.replace('FutureOverrides');
          }
        }} />
        <PanelTabs level="nested" label="Category views" options={[...categoryTabs]} value="derived" onChange={(value) => {
          if (value === 'managed') {
            navigation.replace('TransactionCategories', { month });
          }
        }} />
        <View style={styles.hint}>
          <ControlIcon name="info" color={colors.informationText} size={18} />
          <Text style={[typography.body, styles.copy, { color: colors.muted }]}>Categories come from your providers’ statements. Changes you make to transaction categories are reflected here.</Text>
        </View>
        <Pressable accessibilityRole="button" accessibilityLabel={month && months.length ? 'Statement month, ' + formatMonth(month) : 'Statement month'}
          accessibilityState={{ disabled: !months.length, expanded: periodOpen }} disabled={!months.length}
          onPress={() => { setPendingMonth(month); setPeriodOpen(true); }}
          style={({ pressed }) => (pressed || !months.length) && styles.pressed}>
          <Panel style={styles.selector}>
            <ControlIcon name="calendar" color={colors.muted} size={28} />
            <Text style={[typography.body, styles.copy, { color: colors.text }]}>{month && months.length ? formatMonth(month) : 'Statement month'}</Text>
            <ControlIcon name="chevron-down" color={colors.muted} size={18} />
          </Panel>
        </Pressable>
        <LoadBoundary state={state} loadingLabel="Loading derived categories" failureTitle="Couldn’t load categories"
          empty={items.length === 0} emptyTitle="No categories in this period"
          emptyMessage="Categories appear after transactions are imported for this period."
          onRetry={refresh}>
          <View style={styles.rows}>
            {items.map((item) => (
              <GroupingCategoryRow key={item.name} label={item.name} amount={formatMoney(item.amount)}
                description={item.transactionCount + (item.transactionCount === 1 ? ' transaction' : ' transactions')}
                onPress={() => { if (month) navigation.navigate('CategoryBreakdown', { category: item.name, month }); }} />
            ))}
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
  selector: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  hint: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.xs },
  copy: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.78 },
});
