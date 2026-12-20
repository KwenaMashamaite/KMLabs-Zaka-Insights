import type { RecordReturnTab } from '../../../application/navigation/workspaceBack';
import type { CustomTransactionCategory } from './CustomTransactionCategory';
import type { TransactionCategoryMatch } from './TransactionCategoryMatch';
import type { TransactionSplit } from './TransactionSplit';
import type { PersonalTransferRule } from './PersonalTransferRule';
import type { SystemTransferRule } from './SystemTransferRule';
import { NativeStackScreenProps } from '@react-navigation/native-stack';
import { TransactionFilterState, TransactionOverrideRule, TransactionRecord, TransactionSummary } from './TransactionApiTypes';

export type TransactionStackParamList = {
  Ledger: { filter?: TransactionFilterState } | undefined;
  Filters: { filter: TransactionFilterState };
  Summary: { filter: TransactionFilterState; summaries: TransactionSummary[]; searchActive: boolean };
  Details: { transaction: TransactionRecord; returnTab?: RecordReturnTab };
  ChangeCategory: { transaction: TransactionRecord; originRouteKey: string };
  TransactionNames: { originRouteKey: string };
  EditName: { transaction: TransactionRecord; originRouteKey: string };
  EditDescription: { transaction: TransactionRecord; originRouteKey: string };
  Split: { transaction: TransactionRecord; originRouteKey: string; split?: TransactionSplit };
  OverrideHistory: { transaction: TransactionRecord };
  DerivedCategories: { month?: string } | undefined;
  CategoryBreakdown: { category: string; month: string; customCategory?: CustomTransactionCategory; bankIcon?: string | null; matches?: TransactionCategoryMatch[] };
  TransferRuleForm: { rule?: PersonalTransferRule } | undefined;
  TransferRules: { deletedRuleId?: number; deletedRuleName?: string; savedRule?: boolean } | undefined;
  TransferRuleDetail: { kind: 'system'; rule: SystemTransferRule } | { kind: 'personal'; rule: PersonalTransferRule };
  TransactionCategories: { month?: string } | undefined;
  GroupingCategory: { categoryId: number; month: string };
  FutureOverrides: { month?: string; cancelledRule?: Pick<TransactionOverrideRule, 'provider' | 'id'> } | undefined;
  FutureOverrideDetail: { rule: TransactionOverrideRule; month?: string };
};

export type TransactionScreenProps<RouteName extends keyof TransactionStackParamList> = NativeStackScreenProps<
  TransactionStackParamList,
  RouteName
>;
