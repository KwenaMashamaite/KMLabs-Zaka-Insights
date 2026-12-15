import { ThemeMode } from './ThemeMode';

export interface AppColors {
  background: string;
  surface: string;
  surfaceRaised: string;
  text: string;
  muted: string;
  quiet: string;
  border: string;
  softBorder: string;
  action: string;
  actionText: string;
  offset: string;
  positive: string;
  trendFill: string;
  error: string;
  errorSurface: string;
  noticeSurface: string;
  tabSelectedSurface: string;
  tabSelectedIcon: string;
  informationSurface: string;
  informationText: string;
}

const darkColors: AppColors = {
  background: '#090909',
  surface: '#131313',
  surfaceRaised: '#1a1a1a',
  text: '#ffffff',
  muted: '#a9a9a5',
  quiet: '#777773',
  border: '#555552',
  softBorder: '#2f2f2d',
  action: '#ffffff',
  actionText: '#050505',
  offset: '#3d3d3b',
  positive: '#319b75',
  trendFill: 'rgba(255, 255, 255, 0.10)',
  error: '#ff8f8f',
  errorSurface: 'rgba(185, 54, 54, 0.18)',
  noticeSurface: 'rgba(49, 155, 117, 0.16)',
  tabSelectedSurface: '#382b22',
  tabSelectedIcon: '#e0c6a9',
  informationSurface: '#382b22',
  informationText: '#e0c6a9',
};

const lightColors: AppColors = {
  background: '#f6f7f8',
  surface: '#ffffff',
  surfaceRaised: '#eef0f2',
  text: '#111315',
  muted: '#5f6368',
  quiet: '#7b8188',
  border: '#9aa0a6',
  softBorder: '#d9dde2',
  action: '#111315',
  actionText: '#ffffff',
  offset: '#c7cbd1',
  positive: '#227a5b',
  trendFill: 'rgba(17, 19, 21, 0.08)',
  error: '#b3261e',
  errorSurface: 'rgba(179, 38, 30, 0.10)',
  noticeSurface: 'rgba(34, 122, 91, 0.12)',
  tabSelectedSurface: '#eee5da',
  tabSelectedIcon: '#594331',
  informationSurface: '#eee5da',
  informationText: '#594331',
};

export function getAppColors(themeMode: ThemeMode): AppColors {
  return themeMode === 'light' ? lightColors : darkColors;
}
