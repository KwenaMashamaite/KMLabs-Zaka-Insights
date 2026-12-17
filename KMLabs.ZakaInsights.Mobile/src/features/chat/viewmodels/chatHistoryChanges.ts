/** Tracks an ambiguous deletion until a read confirms which previously saved chats remain. */
export class ChatHistoryChanges {
  private deleting = false;
  private pending: ReadonlySet<string> | null = null;
  private listeners = new Set<(removed: ReadonlySet<string>) => void>();

  subscribe = (listener: (removed: ReadonlySet<string>) => void) => {
    this.listeners.add(listener);
    return () => { this.listeners.delete(listener); };
  };

  begin(ids: Iterable<string>) {
    this.deleting = true;
    this.pending = new Set(ids);
  }

  finish() {
    this.deleting = false;
  }

  discard() {
    this.pending = null;
  }

  needsReconciliation(id?: string | null) {
    return id == null ? this.pending !== null : this.pending?.has(id) === true;
  }

  reconcile(ids: Iterable<string>) {
    if (this.deleting || !this.pending) return;
    const remaining = new Set(ids);
    const removed = new Set([...this.pending].filter((id) => !remaining.has(id)));
    this.discard();
    if (removed.size) for (const listener of this.listeners) listener(removed);
  }
}
