import { useFocusEffect } from '@react-navigation/native';
import { useCallback } from 'react';
import { BackHandler } from 'react-native';

/** Android Back consumes an in-screen step only while its route is focused. */
export function useFocusedBack(onBack?: () => void) {
  useFocusEffect(useCallback(() => {
    if (!onBack) return;
    const listener = BackHandler.addEventListener('hardwareBackPress', () => {
      onBack();
      return true;
    });
    return () => listener.remove();
  }, [onBack]));
}
