import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import './shared/styles/app.css';

async function start() {
  // Deterministic, stubbed states for screenshots only (docs/testing.md, Evidence for UI criteria).
  if (import.meta.env.VITE_TEST_MODE === '1') {
    const { startMockWorker } = await import('./mocks/browser');
    await startMockWorker();
  }

  createRoot(document.getElementById('root')!).render(
    <StrictMode>
      <App />
    </StrictMode>,
  );
}

void start();
