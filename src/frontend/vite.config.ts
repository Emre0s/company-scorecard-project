import react from '@vitejs/plugin-react';
import { defineConfig, loadEnv } from 'vite';

// The API runs on http://localhost:5080 (src/backend/Scorecard.Api/Properties/launchSettings.json).
// VITE_TEST_MODE=1 serves stubbed, deterministic states for screenshots (?state=ok|loading|db-down|offline);
// only then is public/ (the MSW worker) served or copied — a production build never contains it.
export default defineConfig(({ mode }) => {
  const testMode = loadEnv(mode, process.cwd(), 'VITE_').VITE_TEST_MODE === '1';
  return {
    plugins: [react()],
    publicDir: testMode ? 'public' : false,
    server: {
      proxy: { '/health': 'http://localhost:5080' },
    },
    test: {
      environment: 'jsdom',
      setupFiles: ['./src/test/setup.ts'],
      env: { TZ: 'Europe/Istanbul' },
      pool: 'threads',
      watch: false,
    },
  };
});
