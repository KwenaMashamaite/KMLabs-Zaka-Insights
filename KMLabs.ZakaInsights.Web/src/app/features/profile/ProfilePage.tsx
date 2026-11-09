import { Alert, Button, TextField } from "@mui/material";
import { type FormEvent, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";

import type { AuthProfile } from "../../api/apiClient";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { LoadingView } from "../../shared/LoadingView";
import { useApiData } from "../../shared/useApiData";
import { useAuth } from "../auth/AuthContext";
import { authApi } from "../auth/authApi";

export function ProfilePage() {
  const state = useApiData(() => authApi.profile());
  const { session, setSession, signOut } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({ name: "", surname: "" });
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  useEffect(() => {
    if (state.data)
      setForm({ name: state.data.name, surname: state.data.surname });
  }, [state.data]);
  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setMessage("");
    setError("");
    try {
      const profile = await authApi.updateProfile(form.name, form.surname);
      if (session) setSession({ ...session, profile });
      setMessage("Profile updated successfully.");
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : "Your profile could not be updated.",
      );
    } finally {
      setBusy(false);
    }
  };
  const deleteAccount = async () => {
    if (
      !window.confirm(
        "Delete your ZakaInsights account and all imported data permanently?",
      )
    )
      return;
    setBusy(true);
    try {
      await authApi.deleteAccount();
      navigate("/login?accountDeleted=true");
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : "Your account could not be deleted.",
      );
      setBusy(false);
    }
  };
  if (state.loading) return <LoadingView label="Loading profile…" />;
  if (state.error || !state.data)
    return <ErrorNotice message={state.error || "Profile unavailable."} />;
  return (
    <section className="auth-page">
      <div className="auth-copy"><p className="section-kicker">Profile</p><h1>Manage your account.</h1><p>Keep your profile details current for your ZakaInsights workspace.</p></div>
      <section className="auth-card">
        <form className="auth-form" onSubmit={submit}>
          {message && <Alert severity="success">{message}</Alert>}
          {error && <Alert severity="error">{error}</Alert>}
          <div className="auth-two-column"><TextField
            label="Name"
            value={form.name}
            onChange={(event) => setForm({ ...form, name: event.target.value })}
            required
          />
          <TextField
            label="Surname"
            value={form.surname}
            onChange={(event) =>
              setForm({ ...form, surname: event.target.value })
            }
            required
          /></div>
          <TextField label="Email" value={state.data.email} slotProps={{ input: { readOnly: true } }} />
          <Button className="auth-submit" type="submit" variant="contained" disabled={busy}>
            {busy ? "Saving…" : "Save profile"}
          </Button>
        </form>
        <form className="auth-form auth-logout-form" onSubmit={(event) => { event.preventDefault(); void signOut().then(() => navigate("/login")); }}><button className="auth-secondary-button" type="submit">Sign out</button></form>
        <div className="auth-danger-zone"><div><h2>Delete account</h2><p>This permanently removes your profile, statements, transactions, and insights data.</p></div><button className="auth-danger-button" type="button" disabled={busy} onClick={deleteAccount}>Delete account</button></div>
      </section>
    </section>
  );
}
