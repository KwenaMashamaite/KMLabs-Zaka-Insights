import { CssBaseline, ThemeProvider, createTheme } from "@mui/material";
import {
  createContext,
  type ReactNode,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";

type ThemeMode = "dark" | "light";

interface ThemeContextValue {
  readonly mode: ThemeMode;
  readonly setMode: (mode: ThemeMode) => void;
}

const ModeContext = createContext<ThemeContextValue>({
  mode: "light",
  setMode: () => undefined,
});

export function AppThemeProvider({
  children,
}: {
  readonly children: ReactNode;
}) {
  const [mode, setModeState] = useState<ThemeMode>(() =>
    window.localStorage.getItem("zakainsights-theme") === "dark"
      ? "dark"
      : "light",
  );

  useEffect(() => {
    document.documentElement.dataset.theme = mode;
    document.documentElement.classList.toggle("dark-mode", mode === "dark");
    document.body.classList.toggle("dark-mode", mode === "dark");
  }, [mode]);

  const setMode = (next: ThemeMode) => {
    window.localStorage.setItem("zakainsights-theme", next);
    setModeState(next);
  };

  const theme = useMemo(
    () =>
      createTheme({
        palette: {
          mode,
          primary: { main: mode === "dark" ? "#f7f7f7" : "#111111" },
          secondary: { main: "#7c9cff" },
          background: {
            default: mode === "dark" ? "#0b0d10" : "#f1f3f6",
            paper: mode === "dark" ? "#15181d" : "#ffffff",
          },
          text: {
            primary: mode === "dark" ? "#f7f7f7" : "#111111",
            secondary: mode === "dark" ? "#aeb5c0" : "#5b6471",
          },
        },
        shape: { borderRadius: 8 },
        typography: {
          fontFamily:
            'Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif',
        },
        components: {
          MuiButton: {
            styleOverrides: {
              root: { textTransform: "none", fontWeight: 700 },
            },
          },
          MuiDialog: { styleOverrides: { paper: { backgroundImage: "none" } } },
        },
      }),
    [mode],
  );

  return (
    <ModeContext.Provider value={{ mode, setMode }}>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        {children}
      </ThemeProvider>
    </ModeContext.Provider>
  );
}

export function useThemeMode() {
  return useContext(ModeContext);
}
