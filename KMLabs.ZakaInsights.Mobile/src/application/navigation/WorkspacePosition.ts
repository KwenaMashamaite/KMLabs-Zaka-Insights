type RouteTree = {
  readonly routes: readonly { readonly key?: string; readonly state?: RouteTree }[];
};

/** Only explicitly registered browse state; keyed by a route instance, not the screen name. */
export class WorkspacePosition {
  private readonly values = new Map<string, Map<string, unknown>>();

  public read<T>(routeKey: string, field: string): { value: T } | undefined {
    const route = this.values.get(routeKey);
    return route?.has(field) ? { value: route.get(field) as T } : undefined;
  }

  public write<T>(routeKey: string, field: string, value: T): void {
    const route = this.values.get(routeKey) ?? new Map<string, unknown>();
    route.set(field, value);
    this.values.set(routeKey, route);
  }

  public retainRoutes(state: RouteTree): void {
    const live = this.routeKeys(state);
    for (const key of this.values.keys()) {
      if (!live.has(key)) this.values.delete(key);
    }
  }

  public snapshot(state: RouteTree): WorkspacePosition {
    const next = new WorkspacePosition();
    for (const key of this.routeKeys(state)) {
      const route = this.values.get(key);
      if (route) next.values.set(key, new Map(route));
    }
    return next;
  }

  private routeKeys(state: RouteTree): Set<string> {
    const keys = new Set<string>();
    function visit(tree: RouteTree) {
      for (const route of tree.routes) {
        if (route.key) keys.add(route.key);
        if (route.state) visit(route.state);
      }
    }
    visit(state);
    return keys;
  }
}
