import { useFocusEffect } from '@react-navigation/native';
import { useCallback, useMemo, useSyncExternalStore } from 'react';
import { useOnReconnect } from '../connectivity/ConnectivityProvider';
import { AppState } from 'react-native';
import { LoadController, LoadOperation } from './LoadController';

export function useLoadBoundary<T>(key: string, load: LoadOperation<T>) {
  const controller = useMemo(() => new LoadController(load), [key, load]);
  const snapshot = useSyncExternalStore(controller.subscribe, controller.getSnapshot, controller.getSnapshot);

  useOnReconnect(() => { void controller.reconnect(); });

  useFocusEffect(useCallback(() => {
    let backgrounded = AppState.currentState === 'background';
    if (!backgrounded) {
      void controller.activate();
    }

    const subscription = AppState.addEventListener('change', (state) => {
      if (state === 'background') {
        backgrounded = true;
        controller.deactivate();
      } else if (state === 'active' && backgrounded) {
        backgrounded = false;
        void controller.activate();
      }
    });

    return () => {
      subscription.remove();
      controller.deactivate();
    };
  }, [controller]));

  return { ...snapshot, refresh: controller.refresh, loadFresh: controller.loadFresh, updateData: controller.updateData };
}
