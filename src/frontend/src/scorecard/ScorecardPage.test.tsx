import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it, vi } from 'vitest';
import { healthHandlers } from '../test/handlers';
import { server } from '../test/setup';
import { ScorecardPage } from './ScorecardPage';

function renderPage() {
  const client = new QueryClient();
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={['/']}>
        <ScorecardPage />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

describe('ScorecardPage', () => {
  it('S-1 başarılı durum: kabuk, dört boş kahraman kartı, boş grafik ve iki bileşen "Çalışıyor"', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2026-12-12T05:40:00Z')); // 08:40 in Europe/Istanbul (UTC+3)
    renderPage();

    const status = await screen.findByRole('region', { name: 'SİSTEM DURUMU' });
    expect(await within(status).findAllByText('Çalışıyor')).toHaveLength(2);
    expect(within(status).getByText('Sunucu (API)')).toBeInTheDocument();
    expect(within(status).getByText('Veritabanı')).toBeInTheDocument();
    // SS:dd, browser local time — the test runs in Europe/Istanbul, so this also proves TZ took effect.
    expect(within(status).getByText('Son kontrol: 08:40')).toBeInTheDocument();

    const heroes = screen.getByRole('region', { name: 'Kahraman sayılar' });
    for (const label of [
      'HEDEF → GERÇEKLEŞEN',
      'AÇIK TEKLİF HATTI',
      'BU AY GELİR − GİDER',
      'GECİKEN TAHSİLAT',
    ]) {
      expect(within(heroes).getByText(label)).toBeInTheDocument();
    }
    expect(within(heroes).getAllByText('Henüz veri yok')).toHaveLength(4);

    const chart = screen.getByRole('region', { name: 'Grafik alanı' });
    expect(within(chart).getByText('Henüz gösterilecek veri yok')).toBeInTheDocument();

    expect(screen.getByRole('link', { name: 'Karne' })).toHaveAttribute('aria-current', 'page');
    expect(screen.getByRole('heading', { level: 1, name: 'Karne' })).toBeInTheDocument();
    expect(screen.getByText('Oturum açma yakında')).toBeInTheDocument();
  });

  it('S-2 yükleniyor: yanıt gelene kadar kahraman kartları ve grafik yer tutucu gösterir', async () => {
    server.use(healthHandlers.loading);
    renderPage();

    expect(await screen.findByRole('status')).toHaveTextContent('Kontrol ediliyor…');
    const heroes = screen.getByRole('region', { name: 'Kahraman sayılar' });
    expect(heroes).toHaveAttribute('aria-busy', 'true');
    expect(within(heroes).queryByText('Henüz veri yok')).not.toBeInTheDocument();
    const chart = screen.getByRole('region', { name: 'Grafik alanı' });
    expect(chart).toHaveAttribute('aria-busy', 'true');
    expect(within(chart).queryByText('Henüz gösterilecek veri yok')).not.toBeInTheDocument();
  });
});
