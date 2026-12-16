import { LabeledTextField } from 'kmlabs.components.reactnative';
import type { ComponentProps } from 'react';
import { useSessionInteraction } from '../interaction/SessionActivity';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { ControlIcon, type ControlIconName } from './ControlIcon';

type Props = Omit<ComponentProps<typeof LabeledTextField>, 'leading' | 'onInteraction'> & { leadingIcon?: ControlIconName };

export function TextField({ leadingIcon, ...props }: Props) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return <LabeledTextField {...props} onInteraction={recordInteraction}
    leading={leadingIcon ? <ControlIcon name={leadingIcon} color={colors.muted} /> : undefined} />;
}
