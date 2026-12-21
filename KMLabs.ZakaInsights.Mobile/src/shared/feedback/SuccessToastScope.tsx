import { createContext, useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { View } from 'react-native';
import { SuccessToast, type SuccessToastMessage } from './SuccessToast';

export type { SuccessToastMessage } from './SuccessToast';

export const successToastDurationMs = 2000;
type SuccessEvent = SuccessToastMessage & { onExpire?: () => void };
export const SuccessToastContext = createContext<((event: SuccessEvent) => void) | null>(null);

/** Anchors transient action feedback to the bottom of this screen or sheet. */
export function SuccessToastScope({ children, render }: { children?: ReactNode; render?: (toast: ReactNode) => ReactNode }) {
  const [event, setEvent] = useState<SuccessEvent | null>(null);
  const active = useRef<SuccessEvent | null>(null);
  const show = useCallback((next: SuccessEvent) => {
    const previous = active.current;
    active.current = next;
    setEvent(next);
    previous?.onExpire?.();
  }, []);

  useEffect(() => {
    if (!event) return;
    const timeout = setTimeout(() => {
      if (active.current !== event) return;
      active.current = null;
      setEvent(null);
      event.onExpire?.();
    }, successToastDurationMs);
    return () => clearTimeout(timeout);
  }, [event]);

  const toast = event ? <SuccessToast message={event} /> : null;
  return <SuccessToastContext.Provider value={show}>
    {render ? render(toast) : <View style={{ flex: 1 }}>{children}{toast}</View>}
  </SuccessToastContext.Provider>;
}
