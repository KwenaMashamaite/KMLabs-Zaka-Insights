import { useSyncExternalStore } from 'react';
import { AppState, Appearance, Platform, TurboModuleRegistry } from 'react-native';
import type { TurboModule } from 'react-native';
import { createDeviceAppearanceStore } from './deviceAppearanceStore';

interface NativeAppearance extends TurboModule {
  getColorScheme(): unknown;
}

const android = Platform.OS === 'android';
const nativeAppearance = android ? TurboModuleRegistry.get<NativeAppearance>('Appearance') : null;
const deviceAppearance = createDeviceAppearanceStore({
  readCached: Appearance.getColorScheme,
  readCurrent: nativeAppearance ? () => nativeAppearance.getColorScheme() : undefined,
  onAppearanceChange: (notify) => Appearance.addChangeListener(notify),
  onForeground: android ? (notify) => AppState.addEventListener('change', (state) => {
    if (state === 'active') notify();
  }) : undefined,
  onWindowFocus: android ? (notify) => AppState.addEventListener('focus', notify) : undefined,
});

const getServerSnapshot = () => null;

export function useDeviceColorScheme() {
  return useSyncExternalStore(deviceAppearance.subscribe, deviceAppearance.getSnapshot, getServerSnapshot);
}
