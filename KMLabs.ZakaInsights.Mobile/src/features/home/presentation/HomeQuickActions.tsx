import { QuickActions } from 'kmlabs.components.reactnative';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { type HomeQuickAction, homeQuickActions } from '../navigation/homeQuickActions';

export function HomeQuickActions({ onAction }: { onAction: (action: HomeQuickAction) => void }) {
  const recordInteraction = useSessionInteraction();
  return <QuickActions title="Quick actions" items={homeQuickActions.map((action) => ({
    key: action.id,
    label: action.label,
    onPress: () => { recordInteraction(); onAction(action.id); },
    renderIcon: (color, size) => <ControlIcon name={action.icon} color={color} size={size} />,
  }))} />;
}
