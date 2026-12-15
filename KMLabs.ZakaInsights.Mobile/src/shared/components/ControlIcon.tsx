import { View } from 'react-native';
import { Path, Svg } from 'react-native-svg';

export type ControlIconName = 'search' | 'chevron-down' | 'check' | 'close';

interface ControlIconProps {
  name: ControlIconName;
  color: string;
  size?: number;
}

export function ControlIcon({ name, color, size = 20 }: ControlIconProps) {
  return (
    <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      <Svg height={size} width={size} viewBox="0 0 24 24">
        <Path
          d={paths[name]}
          fill="none"
          stroke={color}
          strokeLinecap="round"
          strokeLinejoin="round"
          strokeWidth={1.8}
        />
      </Svg>
    </View>
  );
}

const paths: Record<ControlIconName, string> = {
  search: 'M10.5 17a6.5 6.5 0 1 0 0-13 6.5 6.5 0 0 0 0 13Zm4.7-1.8L20 20',
  'chevron-down': 'm6 9 6 6 6-6',
  check: 'm5 12 4 4L19 6',
  close: 'm6 6 12 12M18 6 6 18',
};
