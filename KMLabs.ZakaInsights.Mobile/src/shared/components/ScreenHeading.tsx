import { ScreenHeading as SharedHeading, type ScreenHeadingProps } from 'kmlabs.components.reactnative';
import { useAppTheme } from '../../theme/AppThemeProvider';
export type { ScreenHeadingProps };

export function ScreenHeading(props: ScreenHeadingProps) {
  const { colors } = useAppTheme();
  return <SharedHeading {...props} subtitleColor={colors.informationText} />;
}
