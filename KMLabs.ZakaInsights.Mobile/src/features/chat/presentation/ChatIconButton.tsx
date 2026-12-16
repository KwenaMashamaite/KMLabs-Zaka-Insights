import { IconButton } from 'kmlabs.components.reactnative';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import type { ControlIconName } from '../../../shared/components/ControlIcon';

export function ChatIconButton({ label, icon, onPress, disabled = false, primary = false }: {
  label: string; icon: ControlIconName; onPress: () => void; disabled?: boolean; primary?: boolean;
}) {
  return <IconButton appearance="compact" primary={primary} accessibilityLabel={label} disabled={disabled}
    onPress={onPress} renderIcon={(color, size) => <ControlIcon name={icon} color={color} size={size} />} />;
}
