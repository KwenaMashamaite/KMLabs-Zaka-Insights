import type { NavigationAction, ParamListBase, Router, StackNavigationState } from '@react-navigation/native';


/** Each feature starts a new Back trail. A direct detail link still has its own feature underneath. */
export function workspaceStack<Params extends ParamListBase>(rootFor: (name: Extract<keyof Params, string>) => Extract<keyof Params, string>) {
  type StackState = StackNavigationState<Params>;
  return <Action extends NavigationAction>(router: Router<StackState, Action>): Partial<Router<StackState, Action>> => {
    const keepWorkspace = (state: StackState, options: Parameters<typeof router.getRehydratedState>[1]): StackState => {
      const active = state.routes[state.index];
      if (!active) return state;
      const root = rootFor(active.name as Extract<keyof Params, string>);
      let start = state.index;
      if (active.name !== root) {
        while (start > 0 && state.routes[start].name !== root && rootFor(state.routes[start - 1].name as Extract<keyof Params, string>) === root) start--;
      }
      const routes = state.routes.slice(start, state.index + 1);
      if (routes[0].name !== root) {
        const base = router.getRehydratedState({ routes: [{ name: root }] }, options).routes[0];
        return { ...state, index: routes.length, routes: [base, ...routes] };
      }
      return start === 0 && routes.length === state.routes.length ? state : { ...state, index: routes.length - 1, routes };
    };
    return {
      getRehydratedState: (state, options) => keepWorkspace(router.getRehydratedState(state, options), options),
      getStateForAction: (state, action, options) => {
        const next = router.getStateForAction(state, action, options);
        return next && keepWorkspace(router.getRehydratedState(next, options), options);
      },
    };
  };
}
