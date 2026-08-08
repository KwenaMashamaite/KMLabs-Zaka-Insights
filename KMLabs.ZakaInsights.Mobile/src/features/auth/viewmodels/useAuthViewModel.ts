import { useCallback, useEffect, useRef, useState } from 'react';
import { AuthScreen } from '../models/AuthScreen';
import { AuthSession } from '../models/AuthSession';
import { AuthTokenResponse } from '../models/AuthApiTypes';
import { AuthViewModel } from '../models/AuthViewModel';
import { AuthApiError, authApiClient } from '../services/AuthApiClient';
import { authTokenStore } from '../services/AuthTokenStore';

const defaultOtpCodeLength = 6;

function normalizeEmail(value: string): string {
  return value.trim().toLowerCase();
}

function maskEmail(email: string): string {
  const [localPart, domain] = email.split('@');

  if (!localPart || !domain) {
    return 'your email address';
  }

  const visiblePart = localPart.slice(0, Math.min(2, localPart.length));
  return `${visiblePart}${'*'.repeat(Math.max(1, localPart.length - visiblePart.length))}@${domain}`;
}

function isValidEmail(email: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
}

function isValidPassword(password: string): boolean {
  return password.length >= 8 && /[A-Za-z]/.test(password) && /\d/.test(password);
}

function toSession(token: AuthTokenResponse): AuthSession {
  return {
    accessToken: token.accessToken,
    expiresAt: token.expiresAt,
    profile: token.profile,
  };
}

function isSessionValid(session: AuthSession): boolean {
  const expiry = Date.parse(session.expiresAt);
  return Boolean(session.accessToken) && Number.isFinite(expiry) && expiry > Date.now();
}

export function useAuthViewModel(): AuthViewModel {
  const [screen, setScreen] = useState<AuthScreen>('splash');
  const [session, setSession] = useState<AuthSession | null>(null);
  const [isBusy, setIsBusy] = useState(false);
  const [email, setEmailState] = useState('');
  const [password, setPasswordState] = useState('');
  const [confirmPassword, setConfirmPasswordState] = useState('');
  const [name, setNameState] = useState('');
  const [surname, setSurnameState] = useState('');
  const [emailOtp, setEmailOtpState] = useState('');
  const [signInOtp, setSignInOtpState] = useState('');
  const [resetCode, setResetCodeState] = useState('');
  const [maskedEmail, setMaskedEmail] = useState('your email address');
  const [otpChallengeId, setOtpChallengeId] = useState<string | null>(null);
  const [otpExpiresAt, setOtpExpiresAt] = useState<string | null>(null);
  const [otpCodeLength, setOtpCodeLength] = useState(defaultOtpCodeLength);
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [isConfirmPasswordVisible, setIsConfirmPasswordVisible] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string>();
  const [noticeMessage, setNoticeMessage] = useState<string>();
  const activeRequest = useRef<AbortController | null>(null);

  const clearMessages = useCallback(() => {
    setErrorMessage(undefined);
    setNoticeMessage(undefined);
  }, []);

  const showError = useCallback((error: unknown) => {
    if (error instanceof Error && error.name === 'AbortError') {
      return;
    }

    if (error instanceof AuthApiError) {
      setErrorMessage(error.message);
      return;
    }

    setErrorMessage('Something went wrong. Please try again.');
  }, []);

  const runRequest = useCallback(
    async (request: (signal: AbortSignal) => Promise<void>): Promise<void> => {
      activeRequest.current?.abort();
      const controller = new AbortController();
      activeRequest.current = controller;
      setIsBusy(true);
      clearMessages();

      try {
        await request(controller.signal);
      } catch (error) {
        showError(error);
      } finally {
        if (activeRequest.current === controller) {
          activeRequest.current = null;
          setIsBusy(false);
        }
      }
    },
    [clearMessages, showError],
  );

  const saveTokenAndOpenHome = useCallback(async (token: AuthTokenResponse): Promise<void> => {
    const nextSession = toSession(token);
    await authTokenStore.write(nextSession);
    setSession(nextSession);
    setPasswordState('');
    setConfirmPasswordState('');
    setOtpChallengeId(null);
    setSignInOtpState('');
  }, []);

  useEffect(() => {
    let isMounted = true;
    const timer = setTimeout(async () => {
      const storedSession = await authTokenStore.read();

      if (!isMounted) {
        return;
      }

      if (storedSession && isSessionValid(storedSession)) {
        setSession(storedSession);
        return;
      }

      if (storedSession) {
        await authTokenStore.clear();
      }

      setScreen('welcome');
    }, 700);

    return () => {
      isMounted = false;
      clearTimeout(timer);
      activeRequest.current?.abort();
    };
  }, []);

  const goTo = useCallback(
    (nextScreen: AuthScreen) => {
      clearMessages();
      setScreen(nextScreen);
    },
    [clearMessages],
  );

  const goBack = useCallback(() => {
    clearMessages();

    const previousScreen: Partial<Record<AuthScreen, AuthScreen>> = {
      login: 'welcome',
      register: 'welcome',
      emailOtp: 'register',
      signInOtp: 'login',
      forgotPassword: 'login',
      resetCodeSent: 'forgotPassword',
      resetPassword: 'resetCodeSent',
    };

    const previous = previousScreen[screen];
    if (previous) {
      setScreen(previous);
    }
  }, [clearMessages, screen]);

  const submitLogin = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    if (!isValidEmail(normalizedEmail)) {
      setErrorMessage('Enter a valid email address.');
      return;
    }

    if (!password) {
      setErrorMessage('Enter your password to continue.');
      return;
    }

    await runRequest(async (signal) => {
      const result = await authApiClient.login({ email: normalizedEmail, password }, signal);
      setMaskedEmail(result.maskedEmail || maskEmail(normalizedEmail));
      setOtpCodeLength(result.otpCodeLength || defaultOtpCodeLength);
      setOtpExpiresAt(result.otpExpiresAt ?? null);

      if (result.requiresOtp) {
        if (!result.otpChallengeId) {
          throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
        }

        setOtpChallengeId(result.otpChallengeId);
        setSignInOtpState('');
        setScreen('signInOtp');
        return;
      }

      if (!result.token) {
        throw new AuthApiError('Sign-in did not return a valid session.', 200);
      }

      await saveTokenAndOpenHome(result.token);
    });
  }, [email, password, runRequest, saveTokenAndOpenHome]);

  const signInWithGoogle = useCallback(async (idToken: string) => {
    if (!idToken) {
      setErrorMessage('Google did not return an identity token. Please try again.');
      return;
    }

    await runRequest(async (signal) => {
      const result = await authApiClient.googleLogin({ idToken }, signal);
      setMaskedEmail(result.maskedEmail || 'your verified Google account');
      setOtpCodeLength(result.otpCodeLength || defaultOtpCodeLength);
      setOtpExpiresAt(result.otpExpiresAt ?? null);

      if (result.requiresOtp) {
        if (!result.otpChallengeId) {
          throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
        }

        setOtpChallengeId(result.otpChallengeId);
        setSignInOtpState('');
        setScreen('signInOtp');
        return;
      }

      if (!result.token) {
        throw new AuthApiError('Google sign-in did not return a valid session.', 200);
      }

      await saveTokenAndOpenHome(result.token);
    });
  }, [runRequest, saveTokenAndOpenHome]);

  const registerWithGoogle = useCallback(async (idToken: string) => {
    if (!idToken) {
      setErrorMessage('Google did not return an identity token. Please try again.');
      return;
    }

    await runRequest(async (signal) => {
      const result = await authApiClient.googleRegister({ idToken }, signal);
      setMaskedEmail(result.maskedEmail || 'your verified Google account');
      setOtpCodeLength(result.otpCodeLength || defaultOtpCodeLength);
      setOtpExpiresAt(result.otpExpiresAt ?? null);

      if (result.requiresOtp) {
        if (!result.otpChallengeId) {
          throw new AuthApiError('The sign-in challenge was not created. Please try again.', 200);
        }

        setOtpChallengeId(result.otpChallengeId);
        setSignInOtpState('');
        setScreen('signInOtp');
        return;
      }

      if (!result.token) {
        throw new AuthApiError('Google registration did not return a valid session.', 200);
      }

      await saveTokenAndOpenHome(result.token);
    });
  }, [runRequest, saveTokenAndOpenHome]);

  const submitRegistration = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    if (!name.trim() || !surname.trim()) {
      setErrorMessage('Enter your name and surname.');
      return;
    }

    if (!isValidEmail(normalizedEmail)) {
      setErrorMessage('Enter a valid email address.');
      return;
    }

    if (!isValidPassword(password)) {
      setErrorMessage('Use at least 8 characters with letters and numbers.');
      return;
    }

    if (password !== confirmPassword) {
      setErrorMessage('Your passwords do not match.');
      return;
    }

    await runRequest(async (signal) => {
      await authApiClient.register(
        { name: name.trim(), surname: surname.trim(), email: normalizedEmail, password },
        signal,
      );
      setEmailState(normalizedEmail);
      setEmailOtpState('');
      setScreen('emailOtp');
    });
  }, [confirmPassword, email, name, password, runRequest, surname]);

  const verifyEmail = useCallback(async () => {
    if (emailOtp.length !== defaultOtpCodeLength) {
      setErrorMessage(`Enter the ${defaultOtpCodeLength}-digit code from your email.`);
      return;
    }

    await runRequest(async (signal) => {
      const token = await authApiClient.verifyEmail(
        { email: normalizeEmail(email), code: emailOtp },
        signal,
      );
      await saveTokenAndOpenHome(token);
    });
  }, [email, emailOtp, runRequest, saveTokenAndOpenHome]);

  const verifySignIn = useCallback(async () => {
    if (!otpChallengeId) {
      setErrorMessage('This sign-in challenge has expired. Please sign in again.');
      return;
    }

    if (signInOtp.length !== otpCodeLength) {
      setErrorMessage(`Enter the ${otpCodeLength}-digit code from your email.`);
      return;
    }

    await runRequest(async (signal) => {
      const token = await authApiClient.verifySignInOtp(
        { otpChallengeId, code: signInOtp },
        signal,
      );
      await saveTokenAndOpenHome(token);
    });
  }, [otpChallengeId, otpCodeLength, runRequest, saveTokenAndOpenHome, signInOtp]);

  const resendSignInOtp = useCallback(async () => {
    if (!otpChallengeId) {
      setErrorMessage('This sign-in challenge has expired. Please sign in again.');
      return;
    }

    await runRequest(async (signal) => {
      const result = await authApiClient.resendSignInOtp({ otpChallengeId }, signal);
      setOtpChallengeId(result.otpChallengeId ?? otpChallengeId);
      setOtpExpiresAt(result.otpExpiresAt ?? null);
      setOtpCodeLength(result.otpCodeLength || defaultOtpCodeLength);
      setSignInOtpState('');
      setNoticeMessage('A new verification code was sent.');
    });
  }, [otpChallengeId, runRequest]);

  const requestPasswordReset = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    if (!isValidEmail(normalizedEmail)) {
      setErrorMessage('Enter the email address for your account.');
      return;
    }

    await runRequest(async (signal) => {
      await authApiClient.requestPasswordReset({ email: normalizedEmail }, signal);
      setEmailState(normalizedEmail);
      setResetCodeState('');
      setScreen('resetCodeSent');
    });
  }, [email, runRequest]);

  const resendResetCode = useCallback(async () => {
    const normalizedEmail = normalizeEmail(email);

    await runRequest(async (signal) => {
      await authApiClient.requestPasswordReset({ email: normalizedEmail }, signal);
      setNoticeMessage('A new reset code was sent to your email.');
    });
  }, [email, runRequest]);

  const updatePassword = useCallback(async () => {
    if (resetCode.length !== defaultOtpCodeLength) {
      setErrorMessage(`Enter the ${defaultOtpCodeLength}-digit reset code.`);
      return;
    }

    if (!isValidPassword(password)) {
      setErrorMessage('Use at least 8 characters with letters and numbers.');
      return;
    }

    if (password !== confirmPassword) {
      setErrorMessage('Your passwords do not match.');
      return;
    }

    await runRequest(async (signal) => {
      await authApiClient.resetPassword(
        { email: normalizeEmail(email), code: resetCode, password },
        signal,
      );
      setPasswordState('');
      setConfirmPasswordState('');
      setResetCodeState('');
      setNoticeMessage('Password updated. Sign in with your new password.');
      setScreen('login');
    });
  }, [confirmPassword, email, password, resetCode, runRequest]);

  return {
    screen,
    isAuthenticated: session !== null,
    session,
    isBusy,
    email,
    password,
    confirmPassword,
    name,
    surname,
    emailOtp,
    signInOtp,
    resetCode,
    maskedEmail,
    otpExpiresAt,
    otpCodeLength,
    isPasswordVisible,
    isConfirmPasswordVisible,
    errorMessage,
    noticeMessage,
    setEmail: (value) => {
      setEmailState(value);
      clearMessages();
    },
    setPassword: (value) => {
      setPasswordState(value);
      clearMessages();
    },
    setConfirmPassword: (value) => {
      setConfirmPasswordState(value);
      clearMessages();
    },
    setName: (value) => {
      setNameState(value);
      clearMessages();
    },
    setSurname: (value) => {
      setSurnameState(value);
      clearMessages();
    },
    setEmailOtp: (value) => {
      setEmailOtpState(value.replace(/\D/g, '').slice(0, defaultOtpCodeLength));
      clearMessages();
    },
    setSignInOtp: (value) => {
      setSignInOtpState(value.replace(/\D/g, '').slice(0, otpCodeLength));
      clearMessages();
    },
    setResetCode: (value) => {
      setResetCodeState(value.replace(/\D/g, '').slice(0, defaultOtpCodeLength));
      clearMessages();
    },
    togglePasswordVisibility: () => setIsPasswordVisible((visible) => !visible),
    toggleConfirmPasswordVisibility: () => setIsConfirmPasswordVisible((visible) => !visible),
    goBack,
    goToWelcome: () => goTo('welcome'),
    goToLogin: () => goTo('login'),
    goToRegister: () => goTo('register'),
    goToForgotPassword: () => goTo('forgotPassword'),
    submitLogin,
    submitRegistration,
    verifyEmail,
    verifySignIn,
    resendSignInOtp,
    requestPasswordReset,
    openResetPassword: () => goTo('resetPassword'),
    resendResetCode,
    updatePassword,
    signInWithGoogle,
    registerWithGoogle,
    continueWithGoogle: () => {
      clearMessages();
      setNoticeMessage('Google sign-in needs a configured Google identity provider before it can be used.');
    },
  };
}
