import type { ImageSourcePropType } from 'react-native';
import type { ThemeMode } from './ThemeMode';

export const appBackdropAspectRatio = 940 / 1672;

// Bundle both files locally so switching themes does not need a network request.
export const appBackdrop: Record<ThemeMode, ImageSourcePropType> = {
  dark: require('../../assets/screen-backdrop-dark.png'),
  light: require('../../assets/screen-backdrop-light.webp'),
};
