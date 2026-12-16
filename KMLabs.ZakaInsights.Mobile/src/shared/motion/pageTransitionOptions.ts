import type { NativeStackNavigationOptions } from '@react-navigation/native-stack';

const pageFade: NativeStackNavigationOptions = { headerShown: false, animation: 'fade' };
const noMotion: NativeStackNavigationOptions = { headerShown: false, animation: 'none' };

export function pageTransitionOptions(reducedMotion: boolean): NativeStackNavigationOptions {
  return reducedMotion ? noMotion : pageFade;
}
