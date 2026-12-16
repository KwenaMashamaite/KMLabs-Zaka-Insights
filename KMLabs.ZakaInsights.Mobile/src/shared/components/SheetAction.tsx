import { useSessionInteraction } from '../interaction/SessionActivity';
import type { ReactElement } from 'react';
import { type StyleProp, type ViewStyle } from 'react-native';
import { SheetAction as SharedSheetAction } from 'kmlabs.components.reactnative';
import { ControlIcon, type ControlIconName } from './ControlIcon';

interface SheetActionContent {
  label: string;
  hint?: string;
  value?: { label: string; color: string };
  style?: StyleProp<ViewStyle>;
  onPress: () => void;
}

type SheetActionProps = SheetActionContent & (
  | { icon: ControlIconName; leading?: never }
  | { icon?: never; leading: ReactElement }
);

export function SheetAction({ icon, onPress, ...props }: SheetActionProps) {
  const recordInteraction = useSessionInteraction();
  return <SharedSheetAction {...props} onPress={() => { recordInteraction(); onPress(); }}
    renderIcon={icon ? (color) => <ControlIcon name={icon} color={color} /> : undefined} />;
}
