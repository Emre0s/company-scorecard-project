import { setupWorker } from 'msw/browser';
import { healthHandlers, type HealthState } from '../test/handlers';

/** Screenshot mode only (VITE_TEST_MODE=1): ?state=ok|loading|db-down|offline picks a stubbed, deterministic state. */
export async function startMockWorker() {
  const requested = new URLSearchParams(window.location.search).get('state') ?? 'ok';
  const state: HealthState = requested in healthHandlers ? (requested as HealthState) : 'ok';
  await setupWorker(healthHandlers[state]).start({ onUnhandledFrame: 'bypass', quiet: true });
}
