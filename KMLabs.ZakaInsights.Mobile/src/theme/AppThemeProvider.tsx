import { createContext, ReactNode, useContext, useMemo, useState } from 'react';
import { AppColors, getAppColors } from './appTheme';
import { ThemeMode } from './ThemeMode';

interface AppThemeContextValue {
  colors: AppColors;
  themeMode: ThemeMode;
  toggleTheme: () => void;
}

const AppThemeContext = createContext<AppThemeContextValue | null>(null);

interface AppThemeProviderProps {
  children: ReactNode;
}

export function AppThemeProvider({ children }: AppThemeProviderProps) {
  const [themeMode, setThemeMode] = useState<ThemeMode>('dark');
  const value = useMemo(
    () => ({
      colors: getAppColors(themeMode),
      themeMode,
      toggleTheme: () => setThemeMode((current) => (current === 'dark' ? 'light' : 'dark')),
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
