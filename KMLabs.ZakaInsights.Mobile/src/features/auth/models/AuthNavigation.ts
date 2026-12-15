import { NativeStackNavigationProp } from '@react-navigation/native-stack';

export type IntroDestination = 'Welcome' | 'Login';

export type AuthStackParamList = {
  Intro: { destination: IntroDestination };
  Welcome: undefined;
  Login: undefined;
  Register: undefined;
  VerifyEmail: { email: string };
  VerifySignIn: {
    email: string;
    maskedEmail: string;
    otpChallengeId: string;
    otpCodeLength: number;
    otpExpiresAt: string | null;
  };
  ForgotPassword: undefined;
  ResetCodeSent: { email: string };
  ResetPassword: { email: string };
};

export type AuthStackNavigation = NativeStackNavigationProp<AuthStackParamList>;
