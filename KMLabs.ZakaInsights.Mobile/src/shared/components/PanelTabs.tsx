import { ScrollableTabs, UnderlineTabs } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { useWindowDimensions, View } from 'react-native';
import { panelTabsVariant } from './panelTabsVariant';

interface PanelTabsProps<T extends string> {
  label: string;
  level?: 'primary' | 'nested';
  options: readonly { label: string; value: T; disabled?: boolean }[];
  value: T;
  onChange: (value: T) => void;
}

/** Selects the KMLabs navigation treatment without changing the screen's options or state. */
export function PanelTabs<T extends string>({ label, level = 'primary', options, value, onChange }: PanelTabsProps<T>) {
  const { fontScale } = useWindowDimensions();
  const [width, setWidth] = useState(0);
  const variant = panelTabsVariant(level, width, fontScale, options);

  return (
    <View accessibilityLabel={label} accessibilityRole={variant === 'fixed' ? undefined : 'tablist'}
      onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)}>
      {variant === 'fixed'
        ? <UnderlineTabs appearance="unfilled" options={options} value={value} onChange={onChange} />
        : <ScrollableTabs appearance={variant === 'compact' ? 'default' : 'unfilled'} compact={variant === 'compact'}
          options={options} value={value} onChange={onChange} />}
    </View>
  );
}
