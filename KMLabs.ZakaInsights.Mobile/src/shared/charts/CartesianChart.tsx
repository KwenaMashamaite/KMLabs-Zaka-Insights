import { type ComponentProps } from 'react';
import { CartesianChart as SharedChart } from 'kmlabs.components.reactnative';
import { formatChartTick } from './chartFormatting';

export type { CartesianChartPoint } from 'kmlabs.components.reactnative';

export function CartesianChart(props: ComponentProps<typeof SharedChart>) {
  return <SharedChart {...props} formatTick={props.formatTick ?? ((value) => formatChartTick(value, props.formatValue))} />;
}
