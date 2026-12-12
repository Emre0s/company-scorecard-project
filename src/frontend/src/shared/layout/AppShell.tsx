import { useEffect, useId, useState, type ReactNode } from 'react';
import { NavLink } from 'react-router';
import { tr } from '../i18n/tr';
import { NARROW_QUERY, useMediaQuery } from './useMediaQuery';

function Brand() {
  return (
    <span className="brand">
      {tr.brand.first} <span className="brand-accent">{tr.brand.second}</span>
    </span>
  );
}

function Menu({ id }: { id?: string }) {
  return (
    <nav id={id} aria-label={tr.nav.label} className="side-nav">
      <div className="side-nav-brand">
        <Brand />
      </div>
      <NavLink to="/" end className="nav-item nav-item-active">
        <svg
          width="16"
          height="16"
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
          aria-hidden="true"
        >
          <rect x="3" y="3" width="7" height="7" />
          <rect x="14" y="3" width="7" height="7" />
          <rect x="3" y="14" width="7" height="7" />
          <rect x="14" y="14" width="7" height="7" />
        </svg>
        {tr.nav.scorecard}
      </NavLink>
      {tr.nav.upcoming.map((item) => (
        <span key={item} aria-disabled="true" className="nav-item nav-item-disabled">
          {item} <span className="nav-soon">{tr.nav.soon}</span>
        </span>
      ))}
      <div className="side-nav-footer">{tr.brand.footer}</div>
    </nav>
  );
}

export function AppShell({ title, children }: { title: string; children: ReactNode }) {
  const narrow = useMediaQuery(NARROW_QUERY);
  const [menuOpen, setMenuOpen] = useState(false);
  const menuId = useId();

  useEffect(() => {
    if (!menuOpen) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMenuOpen(false);
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [menuOpen]);

  if (narrow) {
    return (
      <div className="shell shell-narrow">
        <header className="mobile-bar">
          <button
            type="button"
            className="menu-button"
            aria-label={menuOpen ? tr.nav.close : tr.nav.open}
            aria-expanded={menuOpen}
            aria-controls={menuId}
            onClick={() => setMenuOpen((open) => !open)}
          >
            <svg
              width="22"
              height="22"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              aria-hidden="true"
            >
              {menuOpen ? <path d="M6 6l12 12M18 6L6 18" /> : <path d="M4 6h16M4 12h16M4 18h16" />}
            </svg>
          </button>
          <Brand />
          <span className="menu-button-spacer" />
        </header>
        {menuOpen && <Menu id={menuId} />}
        <main className="content">{children}</main>
      </div>
    );
  }

  return (
    <div className="shell">
      <Menu />
      <div className="shell-main">
        <header className="top-bar">
          <div className="top-bar-title">{title}</div>
          <div className="session-chip">{tr.topbar.signInSoon}</div>
        </header>
        <main className="content">{children}</main>
      </div>
    </div>
  );
}
