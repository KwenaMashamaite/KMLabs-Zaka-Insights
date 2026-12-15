export type SignOutPhase = 'closed' | 'confirm' | 'busy' | 'error';

export class SignOutConfirmationController {
  private phase: SignOutPhase = 'closed';
  private listeners = new Set<() => void>();
  private flight: Promise<void> | null = null;

  private readonly signOut: () => Promise<void>;

  public constructor(signOut: () => Promise<void>) {
    this.signOut = signOut;
  }

  public getSnapshot = (): SignOutPhase => this.phase;

  public subscribe = (listener: () => void): (() => void) => {
    this.listeners.add(listener);
    return () => { this.listeners.delete(listener); };
  };

  public request = (): void => {
    if (this.phase === 'closed') {
      this.publish('confirm');
    }
  };

  public cancel = (): void => {
    if (this.phase !== 'busy') {
      this.publish('closed');
    }
  };

  public confirm = (): Promise<void> => {
    if (this.flight) {
      return this.flight;
    }

    if (this.phase !== 'confirm' && this.phase !== 'error') {
      return Promise.resolve();
    }

    const flight = Promise.resolve()
      .then(() => this.signOut())
      .then(
        () => { this.flight = null; this.publish('closed'); },
        () => { this.flight = null; this.publish('error'); },
      );

    this.flight = flight;
    this.publish('busy');
    return flight;
  };

  private publish(phase: SignOutPhase): void {
    this.phase = phase;
    this.listeners.forEach((listener) => listener());
  }
}