import { TabActions, type NavigationAction } from '@react-navigation/native';
import { useCallback } from 'react';
import { useFocusedBack } from '../../shared/navigation/useFocusedBack';
import { backFromRecord, type RecordReturnTab } from './workspaceBack';

type RecordNavigation = {
  goBack: () => void;
  getState: () => { index: number };
  getParent: () => {
    getState: () => { routeNames: readonly string[] };
    dispatch: (action: NavigationAction) => void;
  } | undefined;
};

/** Preserve the real source workspace when Back closes an explicitly linked record. */
export function useRecordBack(navigation: RecordNavigation, returnTab?: RecordReturnTab, blocked = false) {
  const goBack = useCallback(() => {
    if (blocked) return;
    const parent = navigation.getParent();
    const returnTo = returnTab && parent?.getState().routeNames.includes(returnTab)
      ? (tab: RecordReturnTab) => parent.dispatch(TabActions.jumpTo(tab))
      : undefined;
    backFromRecord(returnTab, navigation.getState().index > 0, navigation.goBack, returnTo);
  }, [blocked, navigation, returnTab]);
  useFocusedBack(returnTab ? goBack : undefined);
  return goBack;
}
