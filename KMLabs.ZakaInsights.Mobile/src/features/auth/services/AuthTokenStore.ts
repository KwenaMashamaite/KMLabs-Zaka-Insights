import * as SecureStore from 'expo-secure-store';
import { AuthSession } from '../models/AuthSession';

const sessionKey = 'zaka-insights.auth.session';

export interface IAuthTokenStore {
  read(): Promise<AuthSession | null>;
  write(session: AuthSession): Promise<void>;
  clear(): Promise<void>;
}

export class AuthTokenStore implements IAuthTokenStore {
  private pending = Promise.resolve();

  public read(): Promise<AuthSession | null> {
    return this.inOrder(async () => {
      const value = await SecureStore.getItemAsync(sessionKey);
      if (!value) return null;
      try {
        return JSON.parse(value) as AuthSession;
      } catch {
        await SecureStore.deleteItemAsync(sessionKey);
        return null;
      }
    });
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
