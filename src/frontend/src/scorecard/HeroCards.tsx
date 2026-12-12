import { tr } from '../shared/i18n/tr';

/** The four hero cards — empty in spec 0001 (no data yet); skeletons while the page loads (S-2). */
export function HeroCards({ loading }: { loading: boolean }) {
  return (
    <section aria-label={tr.scorecard.heroLabel} aria-busy={loading} className="hero-grid">
      {tr.scorecard.heroes.map((label, index) => (
        <div key={label} className={index === 0 ? 'hero-card hero-card-primary' : 'hero-card'}>
          {loading ? (
            <>
              <div className="skeleton" style={{ width: '60%' }} />
              <div className="skeleton skeleton-tall" style={{ width: '45%' }} />
              <div className="skeleton" style={{ width: '70%' }} />
            </>
          ) : (
            <>
              <div className="card-label">{label}</div>
              <div className="hero-value">{tr.scorecard.noValue}</div>
              <div className="hero-note">{tr.scorecard.noData}</div>
            </>
          )}
        </div>
      ))}
    </section>
  );
}
