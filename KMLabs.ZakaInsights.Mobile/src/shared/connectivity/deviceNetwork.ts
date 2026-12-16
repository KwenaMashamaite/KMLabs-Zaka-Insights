import * as Network from 'expo-network';

export function isOfflineState(state?: Network.NetworkState | null): boolean {
  // An unknown state is not evidence that a device is offline.
  return state?.type === Network.NetworkStateType.NONE || state?.isConnected === false ||
    state?.isInternetReachable === false;
}

export async function isDeviceOffline(): Promise<boolean> {
  try {
    return isOfflineState(await Network.getNetworkStateAsync());
  } catch {
    return false;
  }
}
