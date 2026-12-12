import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router';
import { describe, expect, it } from 'vitest';
import { setScreenWidth } from '../../test/setup';
import { AppShell } from './AppShell';

function Where() {
  return <div data-testid="where">{useLocation().pathname}</div>;
}

function renderShell() {
  return render(
    <MemoryRouter initialEntries={['/']}>
      <Routes>
        <Route
          path="*"
          element={
            <AppShell title="Karne">
              <Where />
            </AppShell>
          }
        />
      </Routes>
    </MemoryRouter>,
  );
}

const upcoming = ['Teklif Hattı', 'İşler ve Gelir', 'Giderler', 'Hedefler', 'Ayarlar'];

describe('AppShell', () => {
  it('devre dışı menü ve oturum etiketi: diğer öğeler "yakında", seçilemez, hiçbir yere gitmez', async () => {
    const user = userEvent.setup();
    renderShell();

    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    expect(within(nav).getByRole('link', { name: 'Karne' })).toHaveAttribute('aria-current', 'page');
    expect(within(nav).getAllByRole('link')).toHaveLength(1);
    for (const item of upcoming) {
      const entry = within(nav).getByText(item, { exact: false });
      expect(entry).toHaveAttribute('aria-disabled', 'true');
      expect(entry).toHaveTextContent('yakında');
      expect(entry).not.toHaveAttribute('tabindex');
      await user.click(entry);
      expect(screen.getByTestId('where')).toHaveTextContent('/');
    }
    expect(screen.getByText('Oturum açma yakında')).toBeInTheDocument();
  });

  it('menü klavyeyle gezilebilir: Tab ilk olarak Karne bağlantısına gelir', async () => {
    const user = userEvent.setup();
    renderShell();

    await user.tab();

    expect(screen.getByRole('link', { name: 'Karne' })).toHaveFocus();
  });

  it('S-4 dar ekranda menü düğmesi: yan menü yerine düğme; klavye ve dokunmayla açar/kapatır', async () => {
    setScreenWidth(390);
    const user = userEvent.setup();
    renderShell();

    const button = screen.getByRole('button', { name: 'Menüyü aç' });
    expect(button).toHaveAttribute('aria-expanded', 'false');
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).not.toBeInTheDocument();
    expect(screen.queryByText('Oturum açma yakında')).not.toBeInTheDocument();

    await user.click(button); // touch / pointer
    expect(button).toHaveAttribute('aria-expanded', 'true');
    expect(button).toHaveAccessibleName('Menüyü kapat');
    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    expect(button).toHaveAttribute('aria-controls', nav.id);

    await user.keyboard('{Enter}'); // keyboard, focus stays on the button
    expect(button).toHaveAttribute('aria-expanded', 'false');
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).not.toBeInTheDocument();

    await user.keyboard(' ');
    expect(button).toHaveAttribute('aria-expanded', 'true');
    await user.keyboard('{Escape}');
    expect(button).toHaveAttribute('aria-expanded', 'false');
  });
});
