import * as SecureStore from 'expo-secure-store';
import type { AuthSession } from '../models/AuthSession';
import type { SessionEndReason } from './sessionInactivity';

const sessionKey = 'zaka-insights.auth.session';

interface AuthStorageSnapshot {
  session: AuthSession | null;
  reason?: SessionEndReason;
}

export interface IAuthTokenStore {
  read(): Promise<AuthSession | null>;
  write(session: AuthSession): Promise<void>;
  clear(): Promise<void>;
  readSnapshot(): Promise<AuthStorageSnapshot>;
  end(reason: SessionEndReason): Promise<void>;
  lock(session: AuthSession): Promise<void>;
}

export class AuthTokenStore implements IAuthTokenStore {
  private pending = Promise.resolve();

  public async read(): Promise<AuthSession | null> {
    const snapshot = await this.readSnapshot();
    return snapshot.reason ? null : snapshot.session;
  }

  public readSnapshot(): Promise<AuthStorageSnapshot> {
    return this.inOrder(async () => {
      const value = await SecureStore.getItemAsync(sessionKey);
      if (!value) return { session: null };
      try {
        const saved = JSON.parse(value);
        if (saved?.ended === 'inactivity' || saved?.ended === 'sessionEnded') {
          return { session: null, reason: saved.ended };
        }
        if (saved?.locked === 'inactivity') return { session: saved.session ?? null, reason: 'inactivity' };
        return { session: saved as AuthSession };
      } catch {
        await SecureStore.deleteItemAsync(sessionKey);
        return { session: null };
      }
    });
  }

  /** Replaces credentials atomically with a non-secret sign-in explanation. */
  public end(reason: SessionEndReason): Promise<void> {
    return this.inOrder(() => SecureStore.setItemAsync(sessionKey, JSON.stringify({ ended: reason })));
  }

  public lock(session: AuthSession): Promise<void> {
    return this.inOrder(() => SecureStore.setItemAsync(sessionKey, JSON.stringify({ locked: 'inactivity', session })));
  }

  public write(session: AuthSession): Promise<void> {
    return this.inOrder(() => SecureStore.setItemAsync(sessionKey, JSON.stringify(session)));
  }

  public clear(): Promise<void> {
    return this.inOrder(() => SecureStore.deleteItemAsync(sessionKey));
  }

  private inOrder<T>(operation: () => Promise<T>): Promise<T> {
    const result = this.pending.then(operation);
    this.pending = result.then(() => undefined, () => undefined);
    return result;
  }
}
export const authTokenStore = new AuthTokenStore();
