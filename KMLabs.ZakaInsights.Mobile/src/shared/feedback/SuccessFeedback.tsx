import { useContext, useEffect, useRef } from 'react';
import { SuccessToastContext } from './SuccessToastScope';

/** Report an existing successful action without taking up space in screen content. */
export function SuccessFeedback({ title, message, onShown, onExpire }: {
  title: string; message?: string; onShown?: () => void; onExpire?: () => void;
}) {
  const show = useContext(SuccessToastContext);
  const handlers = useRef({ onShown, onExpire });
  handlers.current = { onShown, onExpire };
  const delivered = useRef<string | null>(null);
  useEffect(() => {
    const key = JSON.stringify([title, message]);
    if (!show || delivered.current === key) return;
    delivered.current = key;
    show({ title, detail: message, onExpire: handlers.current.onExpire });
    handlers.current.onShown?.();
  }, [show, title, message]);
  return null;
}
