import { AuthSession } from '../../auth/models/AuthSession';
import { Screen } from '../../../shared/components/Screen';
import { HomeDashboardHeader } from './HomeDashboardHeader';
import { HomeQuickAction } from '../navigation/homeQuickActions';
import { useHomeViewModel } from '../viewmodels/useHomeViewModel';
import { HomeBalancePanel, HomeCashFlowPanel, HomeRecentPanel } from './HomeFinancialPanels';
import { HomeQuickActions } from './HomeQuickActions';

interface HomeViewProps {
  session: AuthSession;
  onProfile: () => void;
  onQuickAction: (action: HomeQuickAction) => void;
}

export function HomeView({ session, onQuickAction, onProfile }: HomeViewProps) {
  const viewModel = useHomeViewModel(session);
  return (
    <Screen
      backdrop="home"
      edges={['top', 'right', 'left']}
      header={<HomeDashboardHeader name={session.profile.name} surname={session.profile.surname} onProfile={onProfile} />}
      refreshControl={viewModel.refreshControl}
    >
      <HomeBalancePanel state={viewModel.balance} onRetry={() => { void viewModel.balance.refresh(); }} />
      <HomeQuickActions onAction={onQuickAction} />
      <HomeCashFlowPanel state={viewModel.cashFlow} onRetry={() => { void viewModel.cashFlow.refresh(); }} />
      <HomeRecentPanel state={viewModel.recent} onRetry={() => { void viewModel.recent.refresh(); }} />
    </Screen>
  );
}
