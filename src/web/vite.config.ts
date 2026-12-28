import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  // Keeps the browser's host, because the API builds the Google return address from it.
  server: { proxy: { "/api": { target: "http://127.0.0.1:5080", changeOrigin: false } } },
  test: {
    environment: "jsdom",
    setupFiles: "./src/test/setup.ts",
    restoreMocks: true,
    unstubGlobals: true,
    coverage: { include: ["src/**/*.{ts,tsx}"], reporter: ["text-summary", "json-summary"] },
  },
});
