import { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { StyleSheet, Text, View } from 'react-native';
import { MainTabParamList } from '../../../application/navigation/navigationTypes';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { budgetTransactionLedgerFilter } from '../viewmodels/budgetDetailSeries';
import { formatCurrency, formatDate } from '../viewmodels/budgetFormatting';
import { BudgetStackParamList } from './BudgetNavigation';

export function BudgetTransactionDetailView({ navigation, route }: NativeStackScreenProps<BudgetStackParamList, 'BudgetTransactionDetail'>) {
  const { colors } = useAppTheme();
  const { itemName, transaction } = route.params;
  const filter = budgetTransactionLedgerFilter(transaction);
  const tabs = navigation.getParent<BottomTabNavigationProp<MainTabParamList>>();
  const facts = [
    { label: transaction.isMoneyIn ? 'Money in' : 'Money out', value: formatCurrency(Math.abs(transaction.amount)) },
    { label: 'Date', value: formatDate(transaction.date) },
    { label: 'Provider', value: transaction.provider },
    { label: 'Category', value: transaction.category || 'Uncategorised' },
  ];

  return (
    <Screen header={<ScreenHeader title={transaction.description || 'Transaction'}
      description="Review the amount and account details for this budget transaction." eyebrow="Budgets" onBack={navigation.goBack}
      subtitle={`Budget transaction · ${itemName}`} />}>
      <View style={styles.stack}>
        {facts.map(({ label, value }) => <Panel key={label}>
          <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{value}</Text>
        </Panel>)}
        {filter && tabs ? (
          <ActionButton label="Find matching transactions" icon="search" variant="secondary"
            onPress={() => tabs.navigate('Transactions', { screen: 'Ledger', params: { filter } })} />
        ) : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.sm } });
