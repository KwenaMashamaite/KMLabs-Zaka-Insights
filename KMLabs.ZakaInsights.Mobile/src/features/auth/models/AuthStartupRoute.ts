import { AuthStackParamList } from './AuthNavigation';

export type AuthStartupRoute =
  | { name: 'Welcome' }
  | { name: 'Login' }
  | { name: 'VerifySignIn'; params: AuthStackParamList['VerifySignIn'] };
