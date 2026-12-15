import { AuthSession } from '../../auth/models/AuthSession';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { HomeQuickAction } from '../navigation/homeQuickActions';
import { useHomeViewModel } from '../viewmodels/useHomeViewModel';
import { HomeBalancePanel, HomeCashFlowPanel, HomeRecentPanel } from './HomeFinancialPanels';
import { HomeQuickActions } from './HomeQuickActions';

interface HomeViewProps {
  session: AuthSession;
  onQuickAction: (action: HomeQuickAction) => void;
}

export function HomeView({ session, onQuickAction }: HomeViewProps) {
  const viewModel = useHomeViewModel(session);
  return (
    <Screen
      backdrop="home"
      edges={['top', 'right', 'left']}
      header={<ScreenHeader showBrand title={viewModel.displayName} eyebrow="Good to see you," />}
      refreshControl={viewModel.refreshControl}
    >
      <HomeBalancePanel state={viewModel.balance} onRetry={() => { void viewModel.balance.refresh(); }} />
      <HomeQuickActions onAction={onQuickAction} />
      <HomeCashFlowPanel state={viewModel.cashFlow} onRetry={() => { void viewModel.cashFlow.refresh(); }} />
      <HomeRecentPanel state={viewModel.recent} onRetry={() => { void viewModel.recent.refresh(); }} />
    </Screen>
  );
}
