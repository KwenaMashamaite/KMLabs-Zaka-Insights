import { NavigatorScreenParams } from '@react-navigation/native';
import { MoreStackParamList } from '../../features/more/navigation/MoreNavigation';

export type RootStackParamList = {
  Auth: undefined;
  Main: undefined;
};

export type MainTabParamList = {
  Home: undefined;
  Transactions: undefined;
  Budgets: undefined;
  Savings: undefined;
  More: NavigatorScreenParams<MoreStackParamList> | undefined;
};
