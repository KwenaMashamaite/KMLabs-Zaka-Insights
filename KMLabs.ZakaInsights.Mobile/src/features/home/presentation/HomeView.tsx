import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { HomeQuickAction } from '../navigation/homeQuickActions';
import { HomeViewModel } from '../viewmodels/useHomeViewModel';
import { HomeActivityPanels, HomeBalancePanel } from './HomeFinancialPanels';
import { HomeQuickActions } from './HomeQuickActions';

interface HomeViewProps {
  viewModel: HomeViewModel;
  onQuickAction: (action: HomeQuickAction) => void;
}

export function HomeView({ viewModel, onQuickAction }: HomeViewProps) {
  return (
    <Screen
      backdrop="home"
      edges={['top', 'right', 'left']}
      header={<ScreenHeader showBrand title={viewModel.displayName} eyebrow="Good to see you," />}
    >
      <HomeBalancePanel />
      <HomeQuickActions onAction={onQuickAction} />
      <HomeActivityPanels />
    </Screen>
  );
}
