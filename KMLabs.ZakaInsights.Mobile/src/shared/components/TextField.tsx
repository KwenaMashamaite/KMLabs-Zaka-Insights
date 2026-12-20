import { LabeledTextField } from 'kmlabs.components.reactnative';
import type { ComponentProps, ReactNode } from 'react';
import { useSessionInteraction } from '../interaction/SessionActivity';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { ControlIcon, type ControlIconName } from './ControlIcon';

type Props = Omit<ComponentProps<typeof LabeledTextField>, 'leading' | 'onInteraction'> & { leadingIcon?: ControlIconName; leadingContent?: ReactNode };

export function TextField({ leadingIcon, leadingContent, ...props }: Props) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  return <LabeledTextField {...props} onInteraction={recordInteraction}
    leading={leadingContent ?? (leadingIcon ? <ControlIcon name={leadingIcon} color={colors.muted} /> : undefined)} />;
}
