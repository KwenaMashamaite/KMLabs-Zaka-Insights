import { ScrollableTabs, UnderlineTabs } from 'kmlabs.components.reactnative';
import { useState, type ReactNode } from 'react';
import { useWindowDimensions, View } from 'react-native';
import { AppArtwork } from './AppArtwork';
import { primaryPanelArtwork } from './primaryPanelArtwork';
import { panelTabsVariant } from './panelTabsVariant';

interface PanelTabsProps<T extends string> {
  label: string;
  level?: 'primary' | 'nested';
  options: readonly { label: string; value: T; disabled?: boolean; renderIcon?: (color: string, size: number) => ReactNode }[];
  value: T;
  onChange: (value: T) => void;
}

/** Selects the KMLabs navigation treatment without changing the screen's options or state. */
export function PanelTabs<T extends string>({ label, level = 'primary', options, value, onChange }: PanelTabsProps<T>) {
  const { fontScale } = useWindowDimensions();
  const [width, setWidth] = useState(0);
  const adorned = options.map(({ renderIcon, ...option }) => ({
    ...option, icon: level === 'primary' ? primaryPanelArtwork(label, option.value) : undefined,
    customIcon: level === 'primary' ? renderIcon : undefined,
  }));
  const variant = panelTabsVariant(level, width, fontScale, adorned.map(({ label, icon, customIcon }) => ({
    label, icon: customIcon ? 'custom' : icon,
  })));
  const rendered = adorned.map(({ icon, customIcon, ...option }) => customIcon
    ? { ...option, renderIcon: customIcon }
    : icon ? { ...option, renderIcon: (_color: string, size: number) => <AppArtwork name={icon} size={size} /> }
      : option);

  return (
    <View accessibilityLabel={label} accessibilityRole={variant === 'fixed' ? undefined : 'tablist'}
      onLayout={({ nativeEvent }) => setWidth(nativeEvent.layout.width)}>
      {variant === 'fixed'
        ? <UnderlineTabs appearance="unfilled" options={rendered} value={value} onChange={onChange} />
        : <ScrollableTabs appearance={variant === 'compact' ? 'default' : 'unfilled'} compact={variant === 'compact'}
          options={rendered} value={value} onChange={onChange} />}
    </View>
  );
}
