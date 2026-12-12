import { useId } from 'react';
import { ServerUnreachableError, type ComponentStatus, type Health } from '../shared/api/health';
import { tr } from '../shared/i18n/tr';

const timeFormat = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });

export interface SystemStatusCardProps {
  health: Health | undefined;
  error: unknown;
  checking: boolean;
  onRetry: () => void;
}

function StatusBadge({ status, label }: { status: ComponentStatus; label?: string }) {
  const ok = status === 'ok';
  const text = ok ? tr.system.ok : tr.system.unavailable;
  return (
    <span className={ok ? 'badge badge-ok' : 'badge badge-down'}>
      <svg
        width="12"
        height="12"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="3"
        aria-hidden="true"
      >
        {ok ? <path d="M5 12l5 5L20 7" /> : <path d="M6 6l12 12M18 6L6 18" />}
      </svg>
      {label ? `${label}: ${text}` : text}
    </span>
  );
}

function RetryButton({ onRetry }: { onRetry: () => void }) {
  return (
    <button type="button" className="primary-button" onClick={onRetry}>
      {tr.system.retry}
    </button>
  );
}

/** System status (spec 0001, Req 7): asked on page load and on "Yeniden dene" only — no polling. */
export function SystemStatusCard({ health, error, checking, onRetry }: SystemStatusCardProps) {
  const titleId = useId();

  if (checking) {
    return (
      <section aria-labelledby={titleId} aria-busy="true" className="card status-card">
        <div id={titleId} className="card-label">
          {tr.system.title}
        </div>
        <div role="status" className="checking">
          <svg
            width="18"
            height="18"
            viewBox="0 0 24 24"
            fill="none"
            stroke="#2563EB"
            strokeWidth="2.5"
            aria-hidden="true"
          >
            <path d="M21 12a9 9 0 1 1-6.2-8.6" />
          </svg>
          {tr.system.checking}
        </div>
        <div className="skeleton" style={{ width: '80%' }} />
        <div className="skeleton" style={{ width: '65%' }} />
      </section>
    );
  }

  if (error instanceof ServerUnreachableError || !health) {
    return (
      <section aria-labelledby={titleId} className="card status-card status-card-down">
        <div id={titleId} className="card-label">
          {tr.system.title}
        </div>
        <p role="alert" className="alert-text">
          <strong>{tr.system.serverDownStrong}</strong> {tr.system.serverDownText}
        </p>
        <div className="status-actions">
          <StatusBadge status="unavailable" label={tr.system.api} />
          <RetryButton onRetry={onRetry} />
        </div>
      </section>
    );
  }

  const databaseDown = health.database !== 'ok';
  const lastCheck = tr.system.lastCheck(timeFormat.format(health.checkedAt));
  return (
    <section
      aria-labelledby={titleId}
      className={databaseDown ? 'card status-card status-card-down' : 'card status-card'}
    >
      <div id={titleId} className="card-label">
        {tr.system.title}
      </div>
      <div className="status-row">
        <span>{tr.system.api}</span>
        <StatusBadge status={health.api} />
      </div>
      <div className="status-row">
        <span>{tr.system.database}</span>
        <StatusBadge status={health.database} />
      </div>
      {databaseDown ? (
        <>
          <p role="alert" className="alert-text">
            {tr.system.databaseDown}
          </p>
          <div className="muted">
            {lastCheck}
            {health.traceId ? ` · ${tr.system.traceId(health.traceId)}` : ''}
          </div>
          <RetryButton onRetry={onRetry} />
        </>
      ) : (
        <div className="muted">{lastCheck}</div>
      )}
    </section>
  );
}
