import { NavigatorScreenParams } from '@react-navigation/native';
import { TransactionStackParamList } from '../../features/transactions/models/TransactionNavigation';
import { MoreStackParamList } from '../../features/more/navigation/MoreNavigation';

import type { BudgetStackParamList } from '../../features/budgets/presentation/BudgetNavigation';

export type RootStackParamList = {
  Auth: undefined;
  Main: undefined;
};

export type MainTabParamList = {
  Home: undefined;
  Transactions: NavigatorScreenParams<TransactionStackParamList> | undefined;
  Budgets: NavigatorScreenParams<BudgetStackParamList> | undefined;
  Savings: undefined;
  More: NavigatorScreenParams<MoreStackParamList> | undefined;
};
