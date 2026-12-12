// GET /health (spec 0001, Req 1). The body holds statuses only; the trace id comes in the X-Trace-Id header.
export type ComponentStatus = 'ok' | 'unavailable';

export interface Health {
  api: ComponentStatus;
  database: ComponentStatus;
  traceId: string | null;
  checkedAt: Date;
}

/** The server could not be reached at all (S-3b): network error, or no health answer from our API. */
export class ServerUnreachableError extends Error {
  constructor() {
    super('server unreachable');
    this.name = 'ServerUnreachableError';
  }
}

export const healthQueryKey = ['health'] as const;

export async function fetchHealth(signal?: AbortSignal): Promise<Health> {
  let response: Response;
  try {
    response = await fetch('/health', { signal, headers: { Accept: 'application/json' } });
  } catch (error) {
    if (signal?.aborted) throw error;
    throw new ServerUnreachableError();
  }

  if (response.status !== 200 && response.status !== 503) throw new ServerUnreachableError();

  const body: unknown = await response.json().catch(() => null);
  const components = isHealthBody(body) ? body.components : null;
  if (components === null) throw new ServerUnreachableError();

  return {
    api: components.api,
    database: components.database,
    traceId: response.headers.get('X-Trace-Id'),
    checkedAt: new Date(),
  };
}

function isStatus(value: unknown): value is ComponentStatus {
  return value === 'ok' || value === 'unavailable';
}

function isHealthBody(
  body: unknown,
): body is { components: { api: ComponentStatus; database: ComponentStatus } } {
  if (typeof body !== 'object' || body === null || !('components' in body)) return false;
  const components = (body as { components: unknown }).components;
  if (typeof components !== 'object' || components === null) return false;
  const { api, database } = components as Record<string, unknown>;
  return isStatus(api) && isStatus(database);
}
