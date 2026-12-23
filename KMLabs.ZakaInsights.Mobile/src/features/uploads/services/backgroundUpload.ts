import { requireOptionalNativeModule } from 'expo';
import { Platform } from 'react-native';
import { withUploadLease, type UploadLease } from './uploadLease';

const native = Platform.OS === 'android' ? requireOptionalNativeModule<UploadLease>('ZakaBackgroundUpload') : null;

/** Only the user's active import holds the service; sign-out/unmount still aborts the existing request. */
export function runWithBackgroundUpload<T>(signal: AbortSignal, operation: (signal: AbortSignal) => Promise<T>) {
  if (Platform.OS === 'android' && !native) {
    // Expo Go/older native binaries cannot host the service. Do not silently promise background work.
    return Promise.reject(new Error('Background uploads require the installed app. Update ZakaInsights and try again.'));
  }
  return withUploadLease(native, signal, operation);
}
