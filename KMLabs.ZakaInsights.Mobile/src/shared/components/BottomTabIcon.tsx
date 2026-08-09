import { Circle, Line, Path, Rect, Svg } from 'react-native-svg';

export type BottomTabIconName = 'home' | 'transactions' | 'budgets' | 'savings' | 'more';

interface BottomTabIconProps {
  color: string;
  name: BottomTabIconName;
  size: number;
}

export function BottomTabIcon({ color, name, size }: BottomTabIconProps) {
  const strokeWidth = 1.8;
  const common = { fill: 'none', stroke: color, strokeLinecap: 'round' as const, strokeLinejoin: 'round' as const, strokeWidth };

  return <Svg height={size} viewBox="0 0 24 24" width={size}>
    {name === 'home' ? <><Path d="M3.5 10.8 12 3.7l8.5 7.1" {...common} /><Path d="M5.7 9.8v9.3h12.6V9.8M9.4 19.1v-5.2h5.2v5.2" {...common} /></> : null}
    {name === 'transactions' ? <><Rect height="16" rx="2" width="14" x="5" y="4" {...common} /><Line x1="8" x2="16" y1="9" y2="9" {...common} /><Line x1="8" x2="13" y1="13" y2="13" {...common} /><Line x1="8" x2="16" y1="17" y2="17" {...common} /></> : null}
    {name === 'budgets' ? <><Path d="M5 19V9.8M12 19V5M19 19v-7.2" {...common} /><Line x1="3.5" x2="20.5" y1="19" y2="19" {...common} /></> : null}
    {name === 'savings' ? <><Path d="M5.2 8.2h11.6a2.8 2.8 0 0 1 2.8 2.8v4.5a2.8 2.8 0 0 1-2.8 2.8H5.2a2.8 2.8 0 0 1-2.8-2.8V11a2.8 2.8 0 0 1 2.8-2.8Z" {...common} /><Path d="M16 8.2V6.9a2 2 0 0 0-2-2H7.4a2.6 2.6 0 0 0-2.6 2.6v.7" {...common} /><Circle cx="16.4" cy="13.3" fill={color} r="1" /></> : null}
    {name === 'more' ? <><Circle cx="5.2" cy="12" fill={color} r="1.2" /><Circle cx="12" cy="12" fill={color} r="1.2" /><Circle cx="18.8" cy="12" fill={color} r="1.2" /></> : null}
  </Svg>;
}
