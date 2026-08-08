import * as SecureStore from 'expo-secure-store';
import { AuthSession } from '../models/AuthSession';

const sessionKey = 'zaka-insights.auth.session';

export interface IAuthTokenStore {
  read(): Promise<AuthSession | null>;
  write(session: AuthSession): Promise<void>;
  clear(): Promise<void>;
}

export class AuthTokenStore implements IAuthTokenStore {
  public async read(): Promise<AuthSession | null> {
    const value = await SecureStore.getItemAsync(sessionKey);

    if (!value) {
      return null;
    }

    try {
      return JSON.parse(value) as AuthSession;
    } catch {
      await this.clear();
      return null;
    }
  }

  public async write(session: AuthSession): Promise<void> {
    await SecureStore.setItemAsync(sessionKey, JSON.stringify(session));
  }

  public async clear(): Promise<void> {
    await SecureStore.deleteItemAsync(sessionKey);
  }
}

export const authTokenStore = new AuthTokenStore();
