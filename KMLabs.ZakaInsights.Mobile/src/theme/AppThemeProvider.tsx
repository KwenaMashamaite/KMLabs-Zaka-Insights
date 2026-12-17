import * as SecureStore from 'expo-secure-store';
import { getAppColors as getSharedColors, useAppTheme as useSharedTheme, type AppColors as SharedColors, type ThemePreferencePersistence } from 'kmlabs.components.reactnative';
import { getAppColors } from './appTheme';
import { readThemePreference } from './themePreference';
import type { ThemeMode } from './ThemeMode';

const key = 'zakainsights.theme-preference';

export const themePersistence: ThemePreferencePersistence = {
  read: async () => readThemePreference(await SecureStore.getItemAsync(key)),
  save: (value) => SecureStore.setItemAsync(key, value),
};

export function colorsForMode(mode: ThemeMode): SharedColors {
  const colors = getAppColors(mode);
  return {
    ...getSharedColors(mode),
    ...colors,
    actionDeep: colors.action,
    accent: colors.informationText,
    link: colors.text,
    warning: colors.feedback.warning.foreground,
    purple: colors.informationText,
    purpleSurface: colors.informationSurface,
    cardSurface: colors.surface,
    selectedSurface: colors.solidSurfaceRaised,
    selectedBorder: colors.border,
    gradientStart: colors.solidSurfaceRaised,
    gradientEnd: colors.solidSurface,
    gradientText: colors.text,
    sheetSurface: colors.solidSurface,
    overlay: 'rgba(0, 0, 0, 0.56)',
    destructive: colors.errorSurface,
    destructiveText: colors.error,
    destructiveSurface: colors.errorSurface,
    successBorder: colors.feedback.success.border,
    successSurface: colors.feedback.success.surface,
  };
}

export function useAppTheme() {
  const { themeMode, themePreference: preference, setThemePreference } = useSharedTheme();
  return { colors: getAppColors(themeMode), themeMode, preference, setThemePreference };
}
