import type { TransactionRecord } from '../models/TransactionApiTypes';
import { absoluteAmountFor } from './transactionFormatting';

export type TransactionAction = 'split' | 'splitLines' | 'editSplitLine' | 'description' | 'name' | 'category' | 'history' | 'details' | 'revertDescription' | 'revertCategory';
export type TransactionActionRoute = 'Split' | 'EditDescription' | 'EditName' | 'ChangeCategory' | 'OverrideHistory' | 'Details';

export function availableTransactionActions(transaction: TransactionRecord): TransactionAction[] {
  const actions: TransactionAction[] = [];
  if (transaction.isSplitParent) {
    actions.push('split', 'splitLines');
  } else {
    if (transaction.parentTransactionId != null) {
      actions.push('editSplitLine');
    } else if (absoluteAmountFor(transaction) >= 0.02) {
      actions.push('split');
    }
    actions.push('description', 'name', 'category');
    if (transaction.descriptionOverride?.trim()) {
      actions.push('revertDescription');
    }
    if (transaction.categoryOverride?.trim()) {
      actions.push('revertCategory');
    }
  }
  actions.push('history', 'details');
  return actions;
}

function actionRoute(action: TransactionAction): TransactionActionRoute | undefined {
  switch (action) {
    case 'split':
    case 'editSplitLine': return 'Split';
    case 'description': return 'EditDescription';
    case 'name': return 'EditName';
    case 'category': return 'ChangeCategory';
    case 'history': return 'OverrideHistory';
    case 'details': return 'Details';
    default: return undefined;
  }
}

export function transactionActionDestination(action: TransactionAction, transaction: TransactionRecord): { route: TransactionActionRoute; transaction: TransactionRecord } | undefined {
  const route = actionRoute(action);
  return route ? { route, transaction } : undefined;
}
