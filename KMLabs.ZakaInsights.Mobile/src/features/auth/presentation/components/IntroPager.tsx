import { IntroductionPageControls } from 'kmlabs.components.reactnative';
import type { AppColors } from '../../../../theme/appTheme';
import { introSlides } from '../../models/introSlides';

export function IntroPager({ colors, page, disabled, onPageChange }: {
  colors: AppColors;
  page: number;
  disabled: boolean;
  onPageChange: (page: number) => void;
}) {
  return <IntroductionPageControls count={introSlides.length} page={page} disabled={disabled}
    inactiveColor={colors.offset} onChange={onPageChange} />;
}
