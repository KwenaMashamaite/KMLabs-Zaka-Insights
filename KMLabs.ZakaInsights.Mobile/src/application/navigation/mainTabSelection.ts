export function getFocusedTabKey(state: { index: number; routes: readonly { key: string }[] }): string | undefined {
  return state.routes[state.index]?.key;
}