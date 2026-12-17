import type { AppError } from '../errors/AppError.ts';
import { toAppError } from '../errors/errors.ts';

export type LoadFailure = AppError;
export const classifyLoadFailure = toAppError;

/** Automatically retry reads blocked by a connection problem, only on a real reconnect. */
export function shouldRecoverRead<T>(state: LoadSnapshot<T>): boolean {
  return state.activity === 'idle' && (state.failure?.kind === 'offline' || state.failure?.kind === 'network');
}

export type LoadActivity = 'idle' | 'initial' | 'refresh' | 'revalidate';
export type LoadOperation<T> = (signal: AbortSignal, previous: T | undefined) => Promise<T>;

export interface LoadSnapshot<T> {
  data: T | undefined;
  failure: LoadFailure | null;
  activity: LoadActivity;
}

interface Flight {
  controller: AbortController;
  promise: Promise<void>;
}

export class LoadController<T> {
  private snapshot: LoadSnapshot<T> = { data: undefined, failure: null, activity: 'idle' };
  private listeners = new Set<() => void>();
  private flight: Flight | null = null;
  private active = false;
  private readonly load: LoadOperation<T>;

  public constructor(load: LoadOperation<T>) {
    this.load = load;
  }

  public getSnapshot = (): LoadSnapshot<T> => this.snapshot;

  public subscribe = (listener: () => void): (() => void) => {
    this.listeners.add(listener);
    return () => { this.listeners.delete(listener); };
  };

  public activate(): Promise<void> {
    if (this.active) {
      return this.flight?.promise ?? Promise.resolve();
    }

    this.active = true;
    return this.start('revalidate');
  }

  public deactivate(): void {
    this.active = false;
    const flight = this.flight;
    this.flight = null;
    flight?.controller.abort();

    if (this.snapshot.activity !== 'idle') {
      this.publish({ ...this.snapshot, activity: 'idle' });
    }
  }

  public updateData = (update: (data: T) => T): void => {
    if (this.snapshot.data !== undefined) {
      const flight = this.flight;
      this.flight = null;
      flight?.controller.abort();
      this.publish({ data: update(this.snapshot.data), failure: null, activity: 'idle' });
    }
  };

  public refresh = (): Promise<void> => {
    if (!this.active) {
      return Promise.resolve();
    }

    return this.start('refresh');
  };

  /** Load a different scope without retaining data or an in-flight read from the old one. */
  public loadFresh = (): Promise<void> => {
    const flight = this.flight;
    this.flight = null;
    flight?.controller.abort();
    if (!this.active) {
      this.publish({ data: undefined, failure: null, activity: 'idle' });
      return Promise.resolve();
    }
    return this.start('revalidate', true);
  };

  public reconnect = (): Promise<void> => {
    return this.active && shouldRecoverRead(this.snapshot) ? this.start('revalidate') : Promise.resolve();
  };

  private start(reason: 'refresh' | 'revalidate', freshScope = false): Promise<void> {
    if (this.flight) {
      if (reason === 'refresh' && this.snapshot.data !== undefined && this.snapshot.activity !== 'refresh') {
        this.publish({ ...this.snapshot, activity: 'refresh' });
      }

      return this.flight.promise;
    }

    const previous = freshScope ? undefined : this.snapshot.data;
    const flight: Flight = { controller: new AbortController(), promise: Promise.resolve() };
    this.flight = flight;
    flight.promise = Promise.resolve().then(async () => {
      if (flight.controller.signal.aborted) {
        return;
      }

      try {
        const data = await this.load(flight.controller.signal, previous);
        if (this.flight === flight) {
          this.flight = null;
          this.publish({ data, failure: null, activity: 'idle' });
        }
      } catch (error) {
        if (this.flight === flight) {
          this.flight = null;
          const failure = classifyLoadFailure(error);
          this.publish({ data: previous, failure: failure.kind === 'cancelled' ? this.snapshot.failure : failure, activity: 'idle' });
        }
      }
    });

    this.publish({
      data: previous,
      failure: freshScope ? null : this.snapshot.failure,
      activity: previous === undefined ? 'initial' : reason,
    });
    return flight.promise;
  }

  private publish(snapshot: LoadSnapshot<T>): void {
    this.snapshot = snapshot;
    this.listeners.forEach((listener) => listener());
  }
}
