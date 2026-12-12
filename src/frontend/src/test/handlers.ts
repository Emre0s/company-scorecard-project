import { delay, http, HttpResponse } from 'msw';

// Stubbed GET /health answers, one per state of spec 0001 (S-1, S-2, S-3a, S-3b).
// Shared by the component tests (Node) and the screenshot mode (browser worker).
export const TRACE_ID = '4f2a9c';

const answer = (database: 'ok' | 'unavailable') =>
  HttpResponse.json(
    { status: database, components: { api: 'ok', database } },
    { status: database === 'ok' ? 200 : 503, headers: { 'X-Trace-Id': TRACE_ID } },
  );

export const healthHandlers = {
  ok: http.get('/health', () => answer('ok')),
  'db-down': http.get('/health', () => answer('unavailable')),
  offline: http.get('/health', () => HttpResponse.error()),
  loading: http.get('/health', async () => {
    await delay('infinite');
    return answer('ok');
  }),
};

export type HealthState = keyof typeof healthHandlers;
