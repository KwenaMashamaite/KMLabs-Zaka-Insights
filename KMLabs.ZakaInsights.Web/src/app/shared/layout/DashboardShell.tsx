import AccountBalanceRounded from "@mui/icons-material/AccountBalanceRounded";
import DescriptionRounded from "@mui/icons-material/DescriptionRounded";
import ExpandMoreRounded from "@mui/icons-material/ExpandMoreRounded";
import InfoRounded from "@mui/icons-material/InfoRounded";
import LogoutRounded from "@mui/icons-material/LogoutRounded";
import PersonRounded from "@mui/icons-material/PersonRounded";
import SettingsRounded from "@mui/icons-material/SettingsRounded";
import UploadFileRounded from "@mui/icons-material/UploadFileRounded";
import { type ReactNode, useState } from "react";
import { NavLink, useLocation, useNavigate } from "react-router-dom";

import { useAuth } from "../../features/auth/AuthContext";
import { SessionMonitor } from "../../features/auth/SessionMonitor";

const primaryLinks = [
  ["/chat", "Chat"],
  ["/overview", "Overview"],
  ["/transactions", "Transactions"],
  ["/budgets", "Budgets"],
  ["/salary", "Salary"],
  ["/savings", "Savings"],
  ["/loans", "Loans"],
  ["/reports", "Reports"],
] as const;

const moreLinks = [
  ["/documents", "Documents", DescriptionRounded],
  ["/accounts", "Accounts", AccountBalanceRounded],
  ["/uploads", "Uploads", UploadFileRounded],
  ["/about", "About", InfoRounded],
] as const;

export function DashboardShell({ children }: { readonly children: ReactNode }) {
  const { session, signOut } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [isProfileMenuOpen, setIsProfileMenuOpen] = useState(false);
  const [isMoreMenuOpen, setIsMoreMenuOpen] = useState(false);
  const initials =
    `${session?.profile.name?.[0] ?? ""}${session?.profile.surname?.[0] ?? ""}` ||
    "A";

  const go = (path: string) => {
    setIsProfileMenuOpen(false);
    setIsMoreMenuOpen(false);
    navigate(path);
  };
  const moreIsActive = moreLinks.some(([path]) => location.pathname === path);

  return (
    <main
      className="app-stage"
      onClick={() => {
        setIsProfileMenuOpen(false);
        setIsMoreMenuOpen(false);
      }}
    >
      <section className="app-window">
        <header className="window-header">
          <NavLink
            className="brand-lockup"
            to="/overview"
            aria-label="ZakaInsights overview"
          >
            <span className="brand-symbol" aria-hidden="true">
              <svg viewBox="0 0 48 48">
                <path className="logo-frame" d="M9 8h30v32H9z" />
                <path className="logo-z" d="M17 16h15L17 32h16" />
                <path className="logo-line" d="M16 35l7-7 5 4 7-10" />
              </svg>
            </span>
            <span>ZakaInsights</span>
          </NavLink>

          <nav className="top-tabs" aria-label="Primary navigation">
            {primaryLinks.map(([path, label]) => (
              <NavLink key={path} to={path} className="mud-nav-link">
                {label}
              </NavLink>
            ))}
            <div className="top-tabs-more" onClick={(event) => event.stopPropagation()}>
              <button
                className={`top-tabs-more-trigger${moreIsActive ? " active" : ""}`}
                type="button"
                aria-haspopup="menu"
                aria-expanded={isMoreMenuOpen}
                onClick={() => setIsMoreMenuOpen((open) => !open)}
              >
                More <ExpandMoreRounded fontSize="small" />
              </button>
              {isMoreMenuOpen && (
                <div className="top-tabs-more-panel" role="menu">
                  {moreLinks.map(([path, label, Icon]) => (
                    <NavLink
                      key={path}
                      to={path}
                      className="top-tabs-more-link"
                      role="menuitem"
                      onClick={() => setIsMoreMenuOpen(false)}
                    >
                      <Icon fontSize="small" /> {label}
                    </NavLink>
                  ))}
                </div>
              )}
            </div>
          </nav>

          <div className="header-account">
            <div className="profile-menu" onClick={(event) => event.stopPropagation()}>
              <button
                className="profile-trigger account-trigger"
                type="button"
                onClick={() => setIsProfileMenuOpen((open) => !open)}
                aria-label="Account menu"
                aria-expanded={isProfileMenuOpen}
              >
                <span className="profile-avatar">{initials.toUpperCase()}</span>
                <span className="profile-name">
                  {session?.profile.name} {session?.profile.surname}
                </span>
                <ExpandMoreRounded fontSize="small" />
              </button>
              {isProfileMenuOpen && (
                <div className="profile-panel">
                  <button className="profile-panel-link" type="button" onClick={() => go("/profile")}>
                    <PersonRounded fontSize="small" /> Profile
                  </button>
                  <button className="profile-panel-link" type="button" onClick={() => go("/settings")}>
                    <SettingsRounded fontSize="small" /> Settings
                  </button>
                  <button
                    className="profile-menu-button"
                    type="button"
                    onClick={() => signOut().then(() => navigate("/login"))}
                  >
                    <LogoutRounded fontSize="small" /> Sign out
                  </button>
                </div>
              )}
            </div>
          </div>
        </header>

        <section className="window-content">{children}</section>
      </section>
      <SessionMonitor />
    </main>
  );
}
