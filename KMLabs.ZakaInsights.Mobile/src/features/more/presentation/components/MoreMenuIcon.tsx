import { Circle, Path, Rect, Svg } from 'react-native-svg';
import { MoreMenuOptionId } from '../../models/MoreMenuOption';

interface MoreMenuIconProps {
  color: string;
  option: MoreMenuOptionId;
  size?: number;
}

export function MoreMenuIcon({ color, option, size = 21 }: MoreMenuIconProps) {
  const common = {
    fill: 'none',
    stroke: color,
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
    strokeWidth: 1.8,
  };

  return (
    <Svg height={size} viewBox="0 0 24 24" width={size}>
      {option === 'documents' ? (
        <>
          <Path d="M7 3.8h7l3 3v13.4H7z" {...common} />
          <Path d="M14 3.8v3h3M9.5 11h5M9.5 14.5h5" {...common} />
        </>
      ) : null}
      {option === 'salary' ? (
        <>
          <Path d="M4 8.5h16v11H4z" {...common} />
          <Path d="M7 8.5V6.8A2.8 2.8 0 0 1 9.8 4h4.4A2.8 2.8 0 0 1 17 6.8v1.7M8 12.5h8M8 16h5" {...common} />
        </>
      ) : null}
      {option === 'accounts' ? (
        <>
          <Path d="M3.5 9.5h17M5 9.5v9.2h14V9.5M4.5 9.5 12 4l7.5 5.5" {...common} />
          <Path d="M8 12.5v3.3M12 12.5v3.3M16 12.5v3.3" {...common} />
        </>
      ) : null}
      {option === 'uploads' ? (
        <>
          <Path d="M12 16V5m0 0L8 9m4-4 4 4" {...common} />
          <Path d="M5 14v4a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-4" {...common} />
        </>
      ) : null}
      {option === 'about' ? (
        <>
          <Circle cx="12" cy="12" r="8.5" {...common} />
          <Path d="M12 10.8v5M12 7.6v.1" {...common} />
        </>
      ) : null}
      {option === 'signout' ? (
        <>
          <Path d="M10 5H5v14h5M14 8l4 4-4 4M18 12H9" {...common} />
        </>
      ) : null}
    </Svg>
  );
}
