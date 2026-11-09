import react from "@vitejs/plugin-react";
import { loadEnv } from "vite";
import { defineConfig } from "vitest/config";

export default defineConfig(({ mode }) => {
  const environment = loadEnv(mode, ".", "");

  return {
    plugins: [react()],
    publicDir: "wwwroot",
    server: {
      host: "0.0.0.0",
      port: 5173,
      watch:
        environment.VITE_USE_POLLING === "true"
          ? { usePolling: true }
          : undefined,
      proxy: {
        "/api": {
          target: environment.VITE_API_PROXY_TARGET ?? "https://localhost:7188",
          changeOrigin: true,
          secure: false,
        },
      },
    },
    test: {
      environment: "jsdom",
      maxWorkers: 1,
      setupFiles: ["./src/test/setup.ts"],
      testTimeout: 15000,
    },
  };
});
