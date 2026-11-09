import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";

import { App } from "./app/App";
import { AuthProvider } from "./app/features/auth/AuthContext";
import { AppThemeProvider } from "./app/theme/AppThemeProvider";
import "./styles.css";
import "./legacy.css";
import "./legacy-components.css";
import "./design-tokens.css";
import "./react-legacy-bridge.css";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <BrowserRouter>
      <AppThemeProvider>
        <AuthProvider>
          <App />
        </AuthProvider>
      </AppThemeProvider>
    </BrowserRouter>
  </StrictMode>,
);
