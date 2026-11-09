import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { authApi } from "./authApi";
import { useAuth } from "./AuthContext";

type Reason = "inactivity" | "token" | null;
const inactivityMilliseconds = 5 * 60 * 1000;
const warningSeconds = 60;

export function SessionMonitor() {
  const { session, setSession, signOut } = useAuth();
  const navigate = useNavigate();
  const [reason, setReason] = useState<Reason>(null);
  const [countdown, setCountdown] = useState(warningSeconds);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState("");
  const lastActivity = useRef(Date.now());

  useEffect(() => {
    if (!session) return;
    const activity = () => { if (!reason) lastActivity.current = Date.now(); };
    const events: Array<keyof WindowEventMap> = ["pointerdown", "keydown", "scroll", "touchstart"];
    events.forEach((event) => window.addEventListener(event, activity, { passive: true }));
    const timer = window.setInterval(() => {
      const expiresIn = Date.parse(session.expiresAt) - Date.now();
      if (!reason && expiresIn <= warningSeconds * 1000) {
        setReason("token");
        setCountdown(Math.max(0, Math.ceil(expiresIn / 1000)));
      } else if (!reason && Date.now() - lastActivity.current >= inactivityMilliseconds) {
        setReason("inactivity");
        setCountdown(warningSeconds);
      }
    }, 1000);
    return () => {
      window.clearInterval(timer);
      events.forEach((event) => window.removeEventListener(event, activity));
    };
  }, [reason, session]);

  useEffect(() => {
    if (!reason) return;
    const timer = window.setInterval(() => setCountdown((value) => Math.max(0, value - 1)), 1000);
    return () => window.clearInterval(timer);
  }, [reason]);

  useEffect(() => {
    if (!reason || countdown > 0) return;
    void signOut().finally(() => navigate(`/login?${reason === "inactivity" ? "inactivityTimeout" : "sessionExpired"}=true`, { replace: true }));
  }, [countdown, navigate, reason, signOut]);

  if (!reason) return null;
  const continueSession = async () => {
    setRefreshing(true); setError("");
    try { setSession(await authApi.refresh()); setReason(null); lastActivity.current = Date.now(); }
    catch { setError("Your session could not be refreshed. Sign in again to continue."); }
    finally { setRefreshing(false); }
  };
  const staySignedIn = () => { lastActivity.current = Date.now(); setReason(null); };
  const signOutNow = () => void signOut().finally(() => navigate("/login?inactivityTimeout=true", { replace: true }));

  return <div className="session-timeout-backdrop" role="presentation"><section className="session-timeout-dialog" role="alertdialog" aria-modal="true" aria-labelledby="session-timeout-title" aria-describedby="session-timeout-description" tabIndex={-1}><span className="session-timeout-kicker">Session</span><h2 id="session-timeout-title">{reason === "token" ? "Your session is about to expire" : "Are you still there?"}</h2><p id="session-timeout-description">{reason === "token" ? "Continue to keep working without signing in again." : "You have been inactive. Stay signed in to continue your work."}</p>{error && <p className="session-timeout-error" role="alert">{error}</p>}<div className="session-timeout-countdown" aria-live="assertive"><strong>{countdown}s</strong><span>until sign out</span></div><div className="session-timeout-actions">{reason === "token" ? <button type="button" className="session-timeout-primary" disabled={refreshing} onClick={continueSession}>{refreshing ? "Refreshing..." : "Continue"}</button> : <><button type="button" className="session-timeout-secondary" onClick={signOutNow}>Sign out</button><button type="button" className="session-timeout-primary" onClick={staySignedIn}>Stay signed in</button></>}</div></section></div>;
}
