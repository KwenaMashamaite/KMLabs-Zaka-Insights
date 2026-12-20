import { ActionButton as SharedActionButton } from 'kmlabs.components.reactnative';
import type { ComponentProps, ReactNode } from 'react';
import { useSessionInteraction } from '../interaction/SessionActivity';
import { ControlIcon, type ControlIconName } from './ControlIcon';

type Props = Pick<ComponentProps<typeof SharedActionButton>, 'label' | 'accessibilityLabel' | 'onPress' | 'variant' | 'disabled' | 'style'> & {
  busy?: boolean;
  icon?: ControlIconName;
  trailingIcon?: ControlIconName;
  trailingContent?: (color: string) => ReactNode;
};

export function ActionButton({ busy, icon, trailingIcon, trailingContent, onPress, ...props }: Props) {
  const recordInteraction = useSessionInteraction();
  return <SharedActionButton {...props} appearance="compact" dismissKeyboard={false} loading={busy}
    onPress={() => { recordInteraction(); onPress(); }}
    leading={icon ? (color) => <ControlIcon name={icon} color={color} /> : undefined}
    trailing={trailingContent ?? (trailingIcon ? (color) => <ControlIcon name={trailingIcon} color={color} size={16} /> : undefined)} />;
}
