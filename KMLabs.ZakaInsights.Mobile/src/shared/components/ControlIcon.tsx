import { View } from 'react-native';
import { Path, Svg } from 'react-native-svg';

export type ControlIconName = 'search' | 'filter' | 'chevron-down' | 'check' | 'close' | 'split' | 'history' | 'edit' | 'undo' | 'category' | 'info' | 'alert' | 'error-circle' | 'refresh' | 'inbox' | 'mail' | 'lock' | 'upload' | 'budgets' | 'chevron-right' | 'wallet' | 'chart' | 'receipt' | 'bank' | 'plus' | 'paperclip' | 'arrow-up' | 'stop' | 'chat' | 'microphone' | 'calendar' | 'wifi-off' | 'cloud-off';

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
  'wifi-off': 'M3 3l18 18M2 8a16 16 0 0 1 3-2m3-1a16 16 0 0 1 14 3M5 12a11 11 0 0 1 3-2m5 0a11 11 0 0 1 6 2M8 16a6 6 0 0 1 5-1m-1 5h.1',
  'cloud-off': 'M3 3l18 18M7 8a5 5 0 0 0-1 10h12M10 5a6 6 0 0 1 7 5h1a4 4 0 0 1 3 6',
  plus: 'M12 5v14M5 12h14',
  paperclip: 'm8 13 6-6a2 2 0 0 1 3 3l-8 8a4 4 0 0 1-6-6l9-9a5 5 0 0 1 7 7l-8 8',
  'arrow-up': 'M12 19V5m-6 6 6-6 6 6',
  stop: 'M7 7h10v10H7z',
  microphone: 'M9 5a3 3 0 0 1 6 0v6a3 3 0 0 1-6 0V5ZM6 10v1a6 6 0 0 0 12 0v-1M12 17v4m-3 0h6',
  chat: 'M4 5h16v11h-9l-5 4v-4H4z',
  info: 'M12 3.5a8.5 8.5 0 1 0 0 17 8.5 8.5 0 0 0 0-17ZM12 10.5v5M12 7.5h.1',
  'error-circle': 'M12 3.5a8.5 8.5 0 1 0 0 17 8.5 8.5 0 0 0 0-17ZM9.5 9.5l5 5m0-5-5 5',
  alert: 'M12 3.5 21 19H3zM12 9v4.5M12 16.5h.1',
  refresh: 'M20 7v5h-5M4 17v-5h5M5.5 9a7 7 0 0 1 12-3L20 9M4 15l2.5 3a7 7 0 0 0 12-3',
  inbox: 'M4 13l3-8h10l3 8v6H4zM4 13h5l1 3h4l1-3h5',
  mail: 'M3 6h18v12H3zM3 7l9 7 9-7',
  bank: 'M3 9 12 4l9 5H3zM5 19h14M4 21h16M7 11v6m5-6v6m5-6v6',
  wallet: 'M4 7h15v12H4zM4 7V5h13v2M15 12h6v4h-6z',
  chart: 'M4 20h16M7 16v-5m5 5V5m5 11V8',
  receipt: 'M6 3h12v18l-3-2-3 2-3-2-3 2zM9 8h6m-6 4h6',
  upload: 'M12 16V4m-5 5 5-5 5 5M4 15v5h16v-5',
  budgets: 'M11 3.5a8.5 8.5 0 1 0 9.5 9.5H11V3.5ZM14 3.5V10h6.5A8.5 8.5 0 0 0 14 3.5Z',
  'chevron-right': 'm9 6 6 6-6 6',
  lock: 'M6 10h12v11H6zM8 10V7a4 4 0 0 1 8 0v3M12 14v3',
  split: 'M6 3v6c0 3 3 4 6 4s6 2 6 5v3M14 7l4-4 4 4M18 3v5c0 3-3 5-6 5S6 15 6 18v3',
  calendar: 'M4 5h16v15H4zM4 9h16M8 3v4m8-4v4M8 13h2m4 0h2m-8 3h2m4 0h2',
  history: 'M3 12a9 9 0 1 0 3-6.7L3 8m0-5v5h5m4-1v5l3 2',
  edit: 'm4 20 4-1 12-12-4-4L4 15zM13 6l4 4',
  undo: 'M9 7 4 12l5 5M4 12h10a6 6 0 0 1 6 6',
  category: 'M3 5h9l9 9-7 7-11-11zM8 8h.1',
  filter: 'M4 6h16l-6 7v5l-4 2v-7z',
  search: 'M10.5 17a6.5 6.5 0 1 0 0-13 6.5 6.5 0 0 0 0 13Zm4.7-1.8L20 20',
  'chevron-down': 'm6 9 6 6 6-6',
  check: 'm5 12 4 4L19 6',
  close: 'm6 6 12 12M18 6 6 18',
};
