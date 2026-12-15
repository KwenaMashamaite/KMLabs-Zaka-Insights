import { NavigatorScreenParams } from '@react-navigation/native';
import { TransactionStackParamList } from '../../features/transactions/models/TransactionNavigation';
import { MoreStackParamList } from '../../features/more/navigation/MoreNavigation';

export type RootStackParamList = {
  Auth: undefined;
  Main: undefined;
};

export type MainTabParamList = {
  Home: undefined;
  Transactions: NavigatorScreenParams<TransactionStackParamList> | undefined;
  Budgets: undefined;
  Savings: undefined;
  More: NavigatorScreenParams<MoreStackParamList> | undefined;
};
