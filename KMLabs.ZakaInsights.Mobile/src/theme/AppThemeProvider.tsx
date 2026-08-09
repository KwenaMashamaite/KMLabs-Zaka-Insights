import { createContext, ReactNode, useContext, useMemo } from 'react';
import { useColorScheme } from 'react-native';
import { AppColors, getAppColors } from './appTheme';
import { ThemeMode } from './ThemeMode';

interface AppThemeContextValue {
  colors: AppColors;
  themeMode: ThemeMode;
}

const AppThemeContext = createContext<AppThemeContextValue | null>(null);

interface AppThemeProviderProps {
  children: ReactNode;
}

export function AppThemeProvider({ children }: AppThemeProviderProps) {
  const colorScheme = useColorScheme();
  const themeMode: ThemeMode = colorScheme === 'light' ? 'light' : 'dark';
  const value = useMemo(
    () => ({
      colors: getAppColors(themeMode),
      themeMode,
    }),
    [themeMode],
  );

  return <AppThemeContext.Provider value={value}>{children}</AppThemeContext.Provider>;
}

export function useAppTheme(): AppThemeContextValue {
  const value = useContext(AppThemeContext);

  if (!value) {
    throw new Error('useAppTheme must be used inside AppThemeProvider.');
  }

  return value;
}
