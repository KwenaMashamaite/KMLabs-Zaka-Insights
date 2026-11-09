import { type FormEvent, useCallback, useState } from "react";
import {
  Link,
  Navigate,
  useLocation,
  useNavigate,
  useSearchParams,
} from "react-router-dom";

import { ApiError } from "../../api/apiClient";
import { AuthLayout } from "./AuthLayout";
import { useAuth } from "./AuthContext";
import { authApi, type OtpChallenge } from "./authApi";
import { GoogleSignInButton } from "./GoogleSignInButton";

const verificationEmailKey = "zakainsights-verification-email";
const otpChallengeKey = "zakainsights-otp-challenge";

function errorMessage(error: unknown) {
  return error instanceof ApiError
    ? error.message
    : "The request could not be completed. Please try again.";
}

export function ProtectedRoute({
  children,
}: {
  readonly children: React.ReactNode;
}) {
  const { isLoading, session } = useAuth();
  const location = useLocation();
  if (isLoading) {
    return <div className="route-loading">Restoring your secure session…</div>;
  }
  return session ? (
    children
  ) : (
    <Navigate
      to={`/login?returnUrl=${encodeURIComponent(location.pathname)}`}
      replace
    />
  );
}

export function LoginPage() {
  const { session, setSession } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [email, setEmail] = useState(params.get("email") ?? "");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const completeSignIn = useCallback((result: Awaited<ReturnType<typeof authApi.login>>) => {
    if (result.requiresOtp && result.otpChallengeId && result.otpExpiresAt) {
      const challenge: OtpChallenge = { challengeId: result.otpChallengeId, maskedEmail: result.maskedEmail, expiresAt: result.otpExpiresAt, codeLength: result.otpCodeLength };
      window.sessionStorage.setItem(otpChallengeKey, JSON.stringify(challenge));
      navigate(`/verify-sign-in?returnUrl=${encodeURIComponent(params.get("returnUrl") ?? "/overview")}`);
    } else if (result.token) {
      setSession(result.token);
      navigate(params.get("returnUrl") ?? "/overview");
    } else {
      setError("Sign-in could not be completed.");
    }
  }, [navigate, params, setSession]);

  if (session) {
    return <Navigate to="/overview" replace />;
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const result = await authApi.login(email, password);
      completeSignIn(result);
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };

  return (
    <AuthLayout
      eyebrow="Welcome back"
      title="Sign in to ZakaInsights."
      detail="Access your imports, insights, and account workspace."
    >
      {params.get("accountDeleted") === "true" && <div className="auth-alert auth-alert-success">Your account has been deleted.</div>}
      {params.get("passwordReset") === "true" && <div className="auth-alert auth-alert-success">Your password has been reset. Sign in with your new password.</div>}
      {params.get("sessionExpired") === "true" && <div className="auth-alert auth-alert-info">Your session expired for your security. Sign in again to continue where you left off.</div>}
      {params.get("inactivityTimeout") === "true" && <div className="auth-alert auth-alert-info">You were signed out after being inactive. Sign in again to continue.</div>}
      <form className="auth-form" onSubmit={submit}>
        {error && <div className="auth-alert auth-alert-error">{error}</div>}
        <label className="auth-field">
          <span>Email</span>
          <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} required autoComplete="email" />
        </label>
        <label className="auth-field">
          <span>Password</span>
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} required autoComplete="current-password" />
        </label>
        <button className="auth-submit" type="submit" disabled={busy}>
          {busy ? "Signing in…" : "Sign in"}
        </button>
      </form>
      <p className="auth-secondary auth-secondary-tight">
        <Link to="/forgot-password">Forgot password?</Link>
      </p>
      <GoogleSignInButton text="signin_with" onCredential={async (credential) => {
        setBusy(true); setError("");
        try { completeSignIn(await authApi.googleLogin(credential)); }
        catch (caught) { setError(errorMessage(caught)); }
        finally { setBusy(false); }
      }} />
      <p className="auth-secondary">
        New to ZakaInsights? <Link to="/register">Create an account</Link>.
      </p>
    </AuthLayout>
  );
}

export function RegisterPage() {
  const { setSession } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({
    name: "",
    surname: "",
    email: "",
    password: "",
    confirmPassword: "",
  });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const change =
    (field: keyof typeof form) =>
    (event: React.ChangeEvent<HTMLInputElement>) =>
      setForm({ ...form, [field]: event.target.value });
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (form.password !== form.confirmPassword) {
      setError("Passwords do not match.");
      return;
    }
    setBusy(true);
    setError("");
    try {
      await authApi.register(
        form.name,
        form.surname,
        form.email,
        form.password,
      );
      window.sessionStorage.setItem(verificationEmailKey, form.email);
      navigate("/verify-email");
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };
  return (
    <AuthLayout
      eyebrow="Create account"
      title="Start your money workspace."
      detail="Create your account so your statements and insights stay private to you."
    >
      <form className="auth-form" onSubmit={submit}>
        {error && (
          <div className="auth-alert auth-alert-error form-wide">{error}</div>
        )}
        <div className="auth-two-column">
          <label className="auth-field"><span>Name</span><input value={form.name} onChange={change("name")} autoComplete="given-name" required /></label>
          <label className="auth-field"><span>Surname</span><input value={form.surname} onChange={change("surname")} autoComplete="family-name" required /></label>
        </div>
        <label className="auth-field"><span>Email</span><input type="email" value={form.email} onChange={change("email")} autoComplete="email" required /></label>
        <label className="auth-field"><span>Password</span><input type="password" value={form.password} onChange={change("password")} autoComplete="new-password" minLength={8} required /></label>
        <label className="auth-field"><span>Confirm password</span><input type="password" value={form.confirmPassword} onChange={change("confirmPassword")} autoComplete="new-password" minLength={8} required /></label>
        <button className="auth-submit" type="submit" disabled={busy}>
          {busy ? "Creating account…" : "Create account"}
        </button>
      </form>
      <GoogleSignInButton text="signup_with" onCredential={async (credential) => {
        setBusy(true); setError("");
        try {
          const result = await authApi.googleRegister(credential);
          if (result.requiresOtp && result.otpChallengeId && result.otpExpiresAt) {
            const challenge: OtpChallenge = { challengeId: result.otpChallengeId, maskedEmail: result.maskedEmail, expiresAt: result.otpExpiresAt, codeLength: result.otpCodeLength };
            window.sessionStorage.setItem(otpChallengeKey, JSON.stringify(challenge));
            navigate("/verify-sign-in?returnUrl=%2Foverview");
          } else if (result.token) {
            setSession(result.token);
            navigate("/overview");
          }
        } catch (caught) { setError(errorMessage(caught)); }
        finally { setBusy(false); }
      }} />
      <p className="auth-secondary">
        Already have an account? <Link to="/login">Sign in</Link>.
      </p>
    </AuthLayout>
  );
}

export function VerifyEmailPage() {
  const { setSession } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [email, setEmail] = useState(
    params.get("email") ??
      window.sessionStorage.getItem(verificationEmailKey) ??
      "",
  );
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const token = await authApi.verifyEmail(email, code);
      setSession(token);
      window.sessionStorage.removeItem(verificationEmailKey);
      navigate("/overview");
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };
  return (
    <AuthLayout
      eyebrow="Email verification"
      title="Enter your code."
      detail="Use the verification code sent to your email address to finish signing in."
    >
      <form className="auth-form" onSubmit={submit}>
        {error && <div className="auth-alert auth-alert-error">{error}</div>}
        <label className="auth-field"><span>Email</span><input type="email" value={email} onChange={(event) => setEmail(event.target.value)} autoComplete="email" required /></label>
        <label className="auth-field"><span>Verification code</span><input value={code} onChange={(event) => setCode(event.target.value)} inputMode="numeric" autoComplete="one-time-code" maxLength={6} required /></label>
        <button className="auth-submit" type="submit" disabled={busy}>
          {busy ? "Verifying…" : "Verify email"}
        </button>
      </form>
      <p className="auth-secondary">Need a new code? Try signing in again and ZakaInsights will send one.</p>
    </AuthLayout>
  );
}

export function VerifySignInPage() {
  const { setSession } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const serialized = window.sessionStorage.getItem(otpChallengeKey);
  const [challenge, setChallenge] = useState<OtpChallenge | null>(() =>
    serialized ? (JSON.parse(serialized) as OtpChallenge) : null,
  );
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  if (!challenge) return <Navigate to="/login" replace />;
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const token = await authApi.verifyOtp(challenge.challengeId, code);
      setSession(token);
      window.sessionStorage.removeItem(otpChallengeKey);
      navigate(params.get("returnUrl") ?? "/overview");
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };
  const resend = async () => {
    setBusy(true);
    setError("");
    try {
      const result = await authApi.resendOtp(challenge.challengeId);
      if (result.otpChallengeId && result.otpExpiresAt) {
        const next = {
          challengeId: result.otpChallengeId,
          maskedEmail: result.maskedEmail,
          expiresAt: result.otpExpiresAt,
          codeLength: result.otpCodeLength,
        };
        setChallenge(next);
        window.sessionStorage.setItem(otpChallengeKey, JSON.stringify(next));
      }
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };
  return (
    <AuthLayout
      eyebrow="Identity check"
      title="Enter your sign-in code."
      detail="Use the one-time code sent to your registered email address."
    >
      <div className="auth-otp-context"><span>Code sent to</span><strong>{challenge.maskedEmail || "your registered email"}</strong></div>
      <form className="auth-form" onSubmit={submit}>
        {error && <div className="auth-alert auth-alert-error">{error}</div>}
        <label className="auth-field"><span>Sign-in code</span><input value={code} onChange={(event) => setCode(event.target.value)} inputMode="numeric" autoComplete="one-time-code" minLength={challenge.codeLength} maxLength={challenge.codeLength} required /></label>
        <button className="auth-submit" type="submit" disabled={busy}>{busy ? "Verifying…" : "Verify sign in"}</button>
        <button className="auth-submit" type="button" onClick={resend} disabled={busy}>{busy ? "Sending…" : "Resend code"}</button>
      </form>
    </AuthLayout>
  );
}

export function ForgotPasswordPage() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      await authApi.requestPasswordReset(email);
      navigate(
        `/reset-password?email=${encodeURIComponent(email)}&requested=true`,
      );
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };
  return (
    <AuthLayout
      eyebrow="Password reset"
      title="Reset your password."
      detail="Enter the email address for your account and we will send a one-time reset code."
    >
      <form className="auth-form" onSubmit={submit}>
        {error && <div className="auth-alert auth-alert-error">{error}</div>}
        <label className="auth-field"><span>Email</span><input type="email" value={email} onChange={(event) => setEmail(event.target.value)} autoComplete="email" required /></label>
        <button className="auth-submit" type="submit" disabled={busy}>
          {busy ? "Sending…" : "Send reset code"}
        </button>
      </form>
      <p className="auth-secondary">Remembered your password? <Link to="/login">Sign in</Link>.</p>
    </AuthLayout>
  );
}

export function ResetPasswordPage() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [form, setForm] = useState({
    email: params.get("email") ?? "",
    code: "",
    password: "",
    confirmPassword: "",
  });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const change =
    (field: keyof typeof form) =>
    (event: React.ChangeEvent<HTMLInputElement>) =>
      setForm({ ...form, [field]: event.target.value });
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (form.password !== form.confirmPassword) {
      setError("Passwords do not match.");
      return;
    }
    setBusy(true);
    setError("");
    try {
      await authApi.resetPassword(form.email, form.code, form.password);
      navigate("/login?passwordReset=true");
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setBusy(false);
    }
  };
  return (
    <AuthLayout
      eyebrow="Password reset"
      title="Enter your reset code."
      detail="Use the one-time code sent to your email address and choose a new password."
    >
      <form className="auth-form" onSubmit={submit}>
        {params.get("requested") === "true" && <div className="auth-alert auth-alert-info">Reset code sent. Check your email.</div>}
        {error && <div className="auth-alert auth-alert-error">{error}</div>}
        <label className="auth-field"><span>Email</span><input type="email" value={form.email} onChange={change("email")} autoComplete="email" required readOnly /></label>
        <label className="auth-field"><span>Reset code</span><input value={form.code} onChange={change("code")} inputMode="numeric" autoComplete="one-time-code" minLength={6} maxLength={6} pattern="[0-9]{6}" required /></label>
        <label className="auth-field"><span>New password</span><input type="password" value={form.password} onChange={change("password")} autoComplete="new-password" minLength={8} required /></label>
        <label className="auth-field"><span>Confirm password</span><input type="password" value={form.confirmPassword} onChange={change("confirmPassword")} autoComplete="new-password" minLength={8} required /></label>
        <button className="auth-submit" type="submit" disabled={busy}>
          {busy ? "Saving…" : "Reset password"}
        </button>
      </form>
      <p className="auth-secondary">Need a new code? <Link to={`/forgot-password?email=${encodeURIComponent(form.email)}`}>Request another code</Link>.</p>
    </AuthLayout>
  );
}
