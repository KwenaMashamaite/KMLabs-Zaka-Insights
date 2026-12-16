import { formatChartTick as formatSharedTick } from 'kmlabs.components.reactnative/chartFormatting';

export const formatChartTick = (value: number, format: (value: number) => string) =>
  formatSharedTick(value, format, 'en-ZA');
