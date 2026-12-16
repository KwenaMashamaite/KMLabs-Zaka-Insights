import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';
import { ThemeMode } from '../../../../theme/ThemeMode';
import type { AuthSessionActivator } from '../../models/AuthApiTypes';

export interface AuthScreenProps {
  colors: AppColors;
  styles: AuthStyles;
  themeMode: ThemeMode;
}

export interface AuthenticatedScreenProps extends AuthScreenProps {
  onAuthenticated: AuthSessionActivator;
}
