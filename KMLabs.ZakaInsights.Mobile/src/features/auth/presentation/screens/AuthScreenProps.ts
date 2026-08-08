import { AuthViewModel } from '../../models/AuthViewModel';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';
import { ThemeMode } from '../../../../theme/ThemeMode';

export interface AuthScreenProps {
  colors: AppColors;
  styles: AuthStyles;
  viewModel: AuthViewModel;
  themeMode: ThemeMode;
  toggleTheme: () => void;
}
