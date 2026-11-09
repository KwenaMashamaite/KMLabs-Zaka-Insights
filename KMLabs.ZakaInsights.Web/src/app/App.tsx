import { useEffect } from "react";
import { Navigate, Route, Routes, useLocation } from "react-router-dom";

import { AboutPage } from "./features/about/AboutPage";
import { AccountsPage } from "./features/accounts/AccountsPage";
import {
  ForgotPasswordPage,
  LoginPage,
  ProtectedRoute,
  RegisterPage,
  ResetPasswordPage,
  VerifyEmailPage,
  VerifySignInPage,
} from "./features/auth/AuthPages";
import { BudgetsPage } from "./features/budgets/BudgetsPage";
import { ChatPage } from "./features/chat/ChatPage";
import { DocumentsPage } from "./features/documents/DocumentsPage";
import { LoansPage } from "./features/loans/LoansPage";
import { OverviewPage } from "./features/overview/OverviewPage";
import { ProfilePage } from "./features/profile/ProfilePage";
import { ReportsPage } from "./features/reports/ReportsPage";
import { SalaryPage } from "./features/salary/SalaryPage";
import { SavingsPage } from "./features/savings/SavingsPage";
import { SettingsPage } from "./features/settings/SettingsPage";
import { TransactionsPage } from "./features/transactions/TransactionsPage";
import { UploadsPage } from "./features/uploads/UploadsPage";
import { DashboardShell } from "./shared/layout/DashboardShell";

function Secure({ children }: { readonly children: React.ReactNode }) {
  return (
    <ProtectedRoute>
      <DashboardShell>{children}</DashboardShell>
    </ProtectedRoute>
  );
}

export function App() {
  return (
    <><PageTitle /><Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/verify-email" element={<VerifyEmailPage />} />
      <Route path="/verify-sign-in" element={<VerifySignInPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />
      <Route path="/" element={<Navigate to="/overview" replace />} />
      <Route
        path="/overview"
        element={
          <Secure>
            <OverviewPage />
          </Secure>
        }
      />
      <Route path="/insights" element={<Navigate to="/overview" replace />} />
      <Route
        path="/transactions"
        element={
          <Secure>
            <TransactionsPage />
          </Secure>
        }
      />
      <Route
        path="/budgets"
        element={
          <Secure>
            <BudgetsPage />
          </Secure>
        }
      />
      <Route
        path="/salary"
        element={
          <Secure>
            <SalaryPage />
          </Secure>
        }
      />
      <Route
        path="/savings"
        element={
          <Secure>
            <SavingsPage />
          </Secure>
        }
      />
      <Route
        path="/loans"
        element={
          <Secure>
            <LoansPage />
          </Secure>
        }
      />
      <Route
        path="/reports"
        element={
          <Secure>
            <ReportsPage />
          </Secure>
        }
      />
      <Route
        path="/chat"
        element={
          <Secure>
            <ChatPage />
          </Secure>
        }
      />
      <Route
        path="/documents"
        element={
          <Secure>
            <DocumentsPage />
          </Secure>
        }
      />
      <Route
        path="/accounts"
        element={
          <Secure>
            <AccountsPage />
          </Secure>
        }
      />
      <Route
        path="/uploads"
        element={
          <Secure>
            <UploadsPage />
          </Secure>
        }
      />
      <Route
        path="/settings"
        element={
          <Secure>
            <SettingsPage />
          </Secure>
        }
      />
      <Route
        path="/profile"
        element={
          <Secure>
            <ProfilePage />
          </Secure>
        }
      />
      <Route
        path="/about"
        element={
          <Secure>
            <AboutPage />
          </Secure>
        }
      />
      <Route
        path="*"
        element={
          <Secure>
            <div className="empty-state">
              <h1>Page not found</h1>
              <p>The page you requested does not exist.</p>
              <a className="primary-link" href="/overview">
                Return to overview
              </a>
            </div>
          </Secure>
        }
      />
    </Routes></>
  );
}

function PageTitle() {
  const { pathname } = useLocation();
  useEffect(() => {
    const titles: Record<string, string> = {
      "/login": "Login", "/register": "Register", "/verify-email": "Verify email",
      "/verify-sign-in": "Verify sign in", "/forgot-password": "Forgot password",
      "/reset-password": "Reset password", "/overview": "Overview", "/transactions": "Transactions",
      "/budgets": "Budgets", "/salary": "Salary", "/savings": "Savings", "/loans": "Loans",
      "/reports": "Reports", "/chat": "Chat", "/documents": "Documents", "/accounts": "Accounts",
      "/uploads": "Uploads", "/settings": "Settings", "/profile": "Profile", "/about": "About",
    };
    document.title = `ZakaInsights | ${titles[pathname] ?? "Page not found"}`;
  }, [pathname]);
  return null;
}
