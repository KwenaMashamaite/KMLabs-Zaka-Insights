import Svg, { Path } from 'react-native-svg';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';
import { View } from 'react-native';

interface LogoMarkProps {
  colors: AppColors;
  styles: AuthStyles;
  large?: boolean;
}

export function LogoMark({ colors, styles, large = false }: LogoMarkProps) {
  const size = large ? 74 : 34;

  return (
    <View style={[styles.logoTile, large && styles.largeLogoTile]}>
      <Svg height={size} viewBox="0 0 48 48" width={size}>
        <Path d="M17 16h15L17 32h16" fill="none" stroke={colors.actionText} strokeLinecap="round" strokeLinejoin="round" strokeWidth={5} />
        <Path d="M16 35l7-7 5 4 7-10" fill="none" stroke={colors.actionText} strokeLinecap="round" strokeLinejoin="round" strokeWidth={3} />
      </Svg>
    </View>
  );
}
