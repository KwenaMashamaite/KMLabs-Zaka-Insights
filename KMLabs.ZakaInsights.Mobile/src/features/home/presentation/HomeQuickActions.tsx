import { QuickActions } from 'kmlabs.components.reactnative';
import { AppArtwork, type AppArtworkName } from '../../../shared/components/AppArtwork';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { type HomeQuickAction, homeQuickActions } from '../navigation/homeQuickActions';

const artworkByAction: Record<HomeQuickAction, AppArtworkName> = {
  'import-statement': 'uploads', 'view-budgets': 'budgets', 'view-transactions': 'transactions',
  'view-savings': 'savings', 'view-accounts': 'accounts',
};

export function HomeQuickActions({ onAction }: { onAction: (action: HomeQuickAction) => void }) {
  const recordInteraction = useSessionInteraction();
  return <QuickActions title="Quick actions" items={homeQuickActions.map((action) => ({
    key: action.id,
    label: action.label,
    onPress: () => { recordInteraction(); onAction(action.id); },
    renderIcon: (_color, size) => <AppArtwork name={artworkByAction[action.id]} size={size + 4} />,
  }))} />;
}
