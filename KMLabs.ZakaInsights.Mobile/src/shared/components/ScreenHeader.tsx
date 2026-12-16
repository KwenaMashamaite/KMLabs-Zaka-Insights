import { ScreenHeader as SharedHeader, type ScreenHeaderProps } from 'kmlabs.components.reactnative';
import { useAppTheme } from '../../theme/AppThemeProvider';

export function ScreenHeader({ showBrand = false, ...props }: Omit<ScreenHeaderProps, 'brand'> & { showBrand?: boolean }) {
  const { colors } = useAppTheme();
  return <SharedHeader {...props} brand={showBrand ? 'ZakaInsights' : undefined} subtitleColor={colors.informationText} />;
}
