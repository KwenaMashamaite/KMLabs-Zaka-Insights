import type { ReactNode } from "react";
import { Link } from "react-router-dom";

export function AuthLayout({
  eyebrow,
  title,
  detail,
  children,
}: {
  readonly eyebrow: string;
  readonly title: string;
  readonly detail: string;
  readonly children: ReactNode;
}) {
  return (
    <main className="app-stage">
      <section className="app-window">
        <header className="window-header">
          <Link className="brand-lockup" to="/">
            <span className="brand-symbol" aria-hidden="true">
              <svg viewBox="0 0 48 48">
                <path className="logo-frame" d="M9 8h30v32H9z" />
                <path className="logo-z" d="M17 16h15L17 32h16" />
                <path className="logo-line" d="M16 35l7-7 5 4 7-10" />
              </svg>
            </span>
            <span>ZakaInsights</span>
          </Link>
          <span aria-hidden="true" />
          <div className="header-account">
            <Link className="sign-in-link" to="/login">
              Sign in
            </Link>
          </div>
        </header>
        <section className="window-content">
          <section className="auth-page">
            <div className="auth-copy">
              <p className="section-kicker">{eyebrow}</p>
              <h1>{title}</h1>
              <p>{detail}</p>
            </div>
            <div className="auth-card">{children}</div>
          </section>
        </section>
      </section>
    </main>
  );
}
