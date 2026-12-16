import { Path, Svg } from 'react-native-svg';
import { MoreMenuOptionId } from '../../models/MoreMenuOption';

interface MoreMenuIconProps {
  color: string;
  option: MoreMenuOptionId;
  size?: number;
}

const paths: Record<MoreMenuOptionId, string> = {
  savings: 'M5.5 10.1c.8-2.5 3.2-4.1 6.5-4.1 1 0 2 .1 2.9.5l3.4-2v3.8c1 .7 1.8 1.7 2.1 2.9H22v4h-2.1a7.7 7.7 0 0 1-3 2.5l-.6 2h-2.6l-.4-1.5a13 13 0 0 1-3.1-.2l-.7 1.7H7l-.5-3.1A6.9 6.9 0 0 1 5 14.6C2 14.4 1.5 12 3 10.8M9.5 8.8h4M17 10.9h.1',
  insights: 'M4 20h16M7 16v-5m5 5V5m5 11V8',
  documents: 'M7 3.8h7l3 3v13.4H7zM14 3.8v3h3M9.5 11h5M9.5 14.5h5',
  salary: 'M4 8.5h16v11H4zM7 8.5V6.8A2.8 2.8 0 0 1 9.8 4h4.4A2.8 2.8 0 0 1 17 6.8v1.7M8 12.5h8M8 16h5',
  accounts: 'M3.5 9.5h17M5 9.5v9.2h14V9.5M4.5 9.5 12 4l7.5 5.5M8 12.5v3.3M12 12.5v3.3M16 12.5v3.3',
  loans: 'M4 6h16v12H4zM4 10h16M7 15h4m3 0h3',
  uploads: 'M12 16V5m0 0L8 9m4-4 4 4M5 14v4a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-4',
  about: 'M12 3.5a8.5 8.5 0 1 0 0 17 8.5 8.5 0 0 0 0-17ZM12 10.8v5M12 7.6v.1',
  signout: 'M10 5H5v14h5M14 8l4 4-4 4M18 12H9',
  preferences: 'M4 7h16M4 12h16M4 17h16M8 5v4M15 10v4M10 15v4',
  profile: 'M12 4a4 4 0 1 0 0 8 4 4 0 0 0 0-8ZM4.5 20a7.5 7.5 0 0 1 15 0',
  reports: 'M6 3h12v18H6zM9 8h6M9 12h6M9 16h4',
  settings: 'M4 7h16M4 12h16M4 17h16M8 5v4M15 10v4M10 15v4',
};

export function MoreMenuIcon({ color, option, size = 20 }: MoreMenuIconProps) {
  return (
    <Svg accessible={false} height={size} viewBox="0 0 24 24" width={size}>
      <Path d={paths[option]} fill="none" stroke={color} strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.8} />
    </Svg>
  );
}
