import { Toggle as SharedToggle } from 'kmlabs.components.reactnative';
import type { ComponentProps } from 'react';
import { useReducedMotion } from '../motion/useReducedMotion';

type Props = Omit<ComponentProps<typeof SharedToggle>, 'appearance' | 'reducedMotion' | 'accessibilityLabel'> & {
  accessibilityLabel: string;
};

export function Toggle(props: Props) {
  const reducedMotion = useReducedMotion();
  return <SharedToggle {...props} appearance="flat" reducedMotion={reducedMotion} />;
}
