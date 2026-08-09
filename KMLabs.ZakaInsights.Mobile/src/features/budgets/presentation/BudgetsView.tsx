import { AuthSession } from '../../auth/models/AuthSession';
import { BudgetNavigator } from './BudgetNavigator';

interface BudgetsViewProps {
  session: AuthSession;
}

export function BudgetsView({ session }: BudgetsViewProps) {
  return <BudgetNavigator session={session} />;
}
