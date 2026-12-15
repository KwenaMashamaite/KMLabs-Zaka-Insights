import { AuthStackParamList } from './AuthNavigation';

export type AuthStartupRoute =
  | { name: 'Intro'; params: AuthStackParamList['Intro'] }
  | { name: 'Welcome' }
  | { name: 'Login' }
  | { name: 'VerifySignIn'; params: AuthStackParamList['VerifySignIn'] };
