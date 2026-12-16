import { type ComponentProps } from 'react';
import { Panel as SharedPanel } from 'kmlabs.components.reactnative';

export function Panel(props: ComponentProps<typeof SharedPanel>) {
  return <SharedPanel {...props} surfaceStyle="flat" />;
}
