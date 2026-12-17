import { Image } from 'react-native';
import { resolveBudgetIcon } from '../../viewmodels/budgetIconCatalog';

/** Illustrative only: the surrounding budget title or picker row supplies the accessible label. */
export function BudgetItemIcon({ icon, size = 40 }: { icon?: string | null; size?: number }) {
  return <Image
    accessible={false}
    accessibilityElementsHidden
    importantForAccessibility="no"
    source={resolveBudgetIcon(icon).source}
    resizeMode="contain"
    style={{ width: size, height: size, flexShrink: 0 }}
  />;
}
