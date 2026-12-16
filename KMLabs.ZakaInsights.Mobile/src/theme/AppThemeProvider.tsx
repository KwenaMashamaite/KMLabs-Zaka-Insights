import * as SecureStore from 'expo-secure-store';
import { readThemePreference, resolveThemePreference } from './themePreference';
import type { ThemePreference } from './themePreference';
import { createContext, ReactNode, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { useDeviceColorScheme } from './useDeviceColorScheme';
import { AppColors, getAppColors } from './appTheme';
import { ThemeMode } from './ThemeMode';

interface AppThemeContextValue {
  colors: AppColors;
  themeMode: ThemeMode;
  preference: ThemePreference;
  setThemePreference: (value: ThemePreference) => Promise<void>;
}

const AppThemeContext = createContext<AppThemeContextValue | null>(null);

interface AppThemeProviderProps {
  children: ReactNode;
}

export function AppThemeProvider({ children }: AppThemeProviderProps) {
  const colorScheme = useDeviceColorScheme();
  const [preference, setPreference] = useState<ThemePreference>('system');
  const selected = useRef(false);
  const key = 'zakainsights.theme-preference';
  useEffect(() => {
    let active = true;
    void SecureStore.getItemAsync(key).then((stored) => {
      if (active && !selected.current) setPreference(readThemePreference(stored));
    }).catch(() => { /* Keep following the system when local storage is unavailable. */ });
    return () => { active = false; };
  }, []);
  const setThemePreference = useCallback(async (value: ThemePreference) => {
    selected.current = true;
    setPreference(value);
    await SecureStore.setItemAsync(key, value);
  }, []);
  const themeMode = resolveThemePreference(preference, colorScheme);
  const value = useMemo(
    () => ({
      colors: getAppColors(themeMode),
      themeMode,
      preference,
      setThemePreference,
    }),
    [themeMode, preference, setThemePreference],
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
