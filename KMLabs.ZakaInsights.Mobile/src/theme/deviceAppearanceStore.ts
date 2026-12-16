import type { ThemeMode } from './ThemeMode';

export type DeviceColorScheme = ThemeMode | null;

interface Subscription {
  remove(): void;
}

interface DeviceAppearance {
  readCached(): unknown;
  readCurrent?(): unknown;
  onAppearanceChange(notify: () => void): Subscription;
  onForeground?(notify: () => void): Subscription;
  onWindowFocus?(notify: () => void): Subscription;
}

function knownScheme(value: unknown): DeviceColorScheme {
  return value === 'light' || value === 'dark' ? value : null;
}

export function createDeviceAppearanceStore(device: DeviceAppearance) {
  function getSnapshot(): DeviceColorScheme {
    // React Native's public Appearance getter caches its last event. Query the
    // current Android configuration when available instead of trusting that cache
    // after Quick Settings loses focus or the app returns from the background.
    return knownScheme(device.readCurrent?.()) ?? knownScheme(device.readCached());
  }

  function subscribe(notify: () => void): () => void {
    const subscriptions = [
      device.onAppearanceChange(notify),
      device.onForeground?.(notify),
      device.onWindowFocus?.(notify),
    ];
    return () => subscriptions.forEach((subscription) => subscription?.remove());
  }

  return { getSnapshot, subscribe };
}
