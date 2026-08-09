import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { TransactionFilterState, TransactionRecord } from './TransactionApiTypes';

export type TransactionStackParamList = {
  Ledger: { filter?: TransactionFilterState } | undefined;
  Filters: { filter: TransactionFilterState };
  Actions: { transaction: TransactionRecord };
  ChangeCategory: { transaction: TransactionRecord };
  EditDescription: { transaction: TransactionRecord };
  Split: { transaction: TransactionRecord };
  OverrideHistory: { transaction: TransactionRecord };
  DerivedCategories: undefined;
  CategoryBreakdown: { category: string; month: string };
  TransactionCategories: undefined;
  FutureOverrides: undefined;
};

export type TransactionScreenProps<RouteName extends keyof TransactionStackParamList> = NativeStackScreenProps<
  TransactionStackParamList,
  RouteName
>;
