import { Circle, Path, Svg } from 'react-native-svg';

export type BottomTabIconName = 'home' | 'transactions' | 'budgets' | 'chat' | 'more';

interface BottomTabIconProps {
  color: string;
  name: BottomTabIconName;
  size: number;
}

const paths: Record<Exclude<BottomTabIconName, 'more'>, string> = {
  home: 'M3.5 10.8 12 3.7l8.5 7.1M5.7 9.8v9.3h12.6V9.8M9.4 19.1v-5.2h5.2v5.2',
  transactions: 'M4 8h15m-4-4 4 4-4 4M20 16H5m4-4-4 4 4 4',
  budgets: 'M11 3.5a8.5 8.5 0 1 0 9.5 9.5H11V3.5ZM14 3.5V10h6.5A8.5 8.5 0 0 0 14 3.5Z',
  chat: 'M4 5h16v11H9l-5 4V5zM8 9h8m-8 3h6',
};

export function BottomTabIcon({ color, name, size }: BottomTabIconProps) {
  return (
    <Svg accessible={false} height={size} viewBox="0 0 24 24" width={size}>
      {name === 'more' ? (
        <>
          <Circle cx="5.2" cy="12" fill={color} r="1.4" />
          <Circle cx="12" cy="12" fill={color} r="1.4" />
          <Circle cx="18.8" cy="12" fill={color} r="1.4" />
        </>
      ) : (
        <Path d={paths[name]} fill="none" stroke={color} strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.8} />
      )}
    </Svg>
  );
}