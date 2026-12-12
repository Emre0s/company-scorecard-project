import { useQuery } from '@tanstack/react-query';
import { fetchHealth, healthQueryKey } from '../shared/api/health';
import { tr } from '../shared/i18n/tr';
import { AppShell } from '../shared/layout/AppShell';
import { HeroCards } from './HeroCards';
import { SystemStatusCard } from './SystemStatusCard';

function ChartArea({ loading }: { loading: boolean }) {
  return (
    <section aria-label={tr.scorecard.chartLabel} aria-busy={loading} className="card chart-card">
      {loading ? (
        <>
          <div className="skeleton" style={{ width: '40%' }} />
          <div className="skeleton-block" />
        </>
      ) : (
        <>
          <div className="card-label">{tr.scorecard.chartTitle}</div>
          <div className="chart-empty">
            <svg
              width="40"
              height="40"
              viewBox="0 0 24 24"
              fill="none"
              stroke="#94A3B8"
              strokeWidth="1.5"
              aria-hidden="true"
            >
              <path d="M4 20V10M10 20V4M16 20v-7M22 20H2" />
            </svg>
            <div className="chart-empty-title">{tr.scorecard.chartEmptyTitle}</div>
            <div>{tr.scorecard.chartEmptyText}</div>
          </div>
        </>
      )}
    </section>
  );
}

/** Karne — the landing screen (spec 0001, Req 6). No business data yet. */
export function ScorecardPage() {
  const health = useQuery({
    queryKey: healthQueryKey,
    queryFn: ({ signal }) => fetchHealth(signal),
    retry: false,
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });
  const loading = health.isPending;

  return (
    <AppShell title={tr.scorecard.title}>
      <div>
        <h1 className="page-title">{tr.scorecard.title}</h1>
        <p className="page-subtitle">{tr.scorecard.subtitle}</p>
      </div>
      <HeroCards loading={loading} />
      <div className="panel-row">
        <ChartArea loading={loading} />
        <SystemStatusCard
          health={health.data}
          error={health.error}
          checking={health.isFetching}
          onRetry={() => void health.refetch()}
        />
      </div>
    </AppShell>
  );
}
