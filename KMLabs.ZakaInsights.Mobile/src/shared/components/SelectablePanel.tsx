import { type ComponentProps } from 'react';
import { SelectablePanel as SharedPanel } from 'kmlabs.components.reactnative';

export function SelectablePanel(props: ComponentProps<typeof SharedPanel>) {
  return <SharedPanel {...props} surfaceStyle="flat" />;
}
