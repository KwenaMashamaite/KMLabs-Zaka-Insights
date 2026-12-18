import { NavigationRouteContext } from '@react-navigation/native';
import { createContext, useCallback, useContext, useRef, useState, type Dispatch, type SetStateAction } from 'react';
import type { WorkspacePosition } from './WorkspacePosition';

export const WorkspacePositionContext = createContext<WorkspacePosition | undefined>(undefined);

/** Restores optional browse controls without retaining drafts, requests, or credentials. */
export function useWorkspacePosition<T>(field: string, initial: T | (() => T)): [T, Dispatch<SetStateAction<T>>] {
  const workspace = useContext(WorkspacePositionContext);
  const routeKey = useContext(NavigationRouteContext)?.key;
  const [value, setValue] = useState<T>(() => {
    const saved = workspace && routeKey ? workspace.read<T>(routeKey, field) : undefined;
    return saved ? saved.value : typeof initial === 'function' ? (initial as () => T)() : initial;
  });
  const current = useRef(value);
  const change = useCallback<Dispatch<SetStateAction<T>>>((action) => {
    const next = typeof action === 'function' ? (action as (previous: T) => T)(current.current) : action;
    current.current = next;
    if (workspace && routeKey) workspace.write(routeKey, field, next);
    setValue(() => next);
  }, [workspace, routeKey, field]);
  return [value, change];
}
