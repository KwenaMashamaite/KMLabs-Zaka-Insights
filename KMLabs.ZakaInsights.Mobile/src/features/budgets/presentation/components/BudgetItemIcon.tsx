import { TransactionCategoryArtwork } from '../../../transactions/presentation/components/TransactionCategoryBadge';
import { resolveBudgetItemIcon } from '../../viewmodels/budgetItemIconCatalog';

/** Illustrative only: the surrounding budget title or picker row supplies the accessible label. */
export function BudgetItemIcon({ icon, size = 40 }: { icon?: string | null; size?: number }) {
  const option = resolveBudgetItemIcon(icon);
  return <TransactionCategoryArtwork category={option.label} icon={option.key} size={size} />;
}
