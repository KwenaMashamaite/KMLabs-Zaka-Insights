import { useCallback, useState } from 'react';

export interface MoreMenuViewModel {
  isOpen: boolean;
  close: () => void;
  open: () => void;
  toggle: () => void;
}

export function useMoreMenuViewModel(): MoreMenuViewModel {
  const [isOpen, setIsOpen] = useState(false);
  const close = useCallback(() => setIsOpen(false), []);
  const open = useCallback(() => setIsOpen(true), []);
  const toggle = useCallback(() => setIsOpen((current) => !current), []);

  return { close, isOpen, open, toggle };
}
