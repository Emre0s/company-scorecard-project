import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http } from 'msw';
import { MemoryRouter } from 'react-router';
import { describe, expect, it } from 'vitest';
import { healthHandlers, TRACE_ID } from '../test/handlers';
import { server } from '../test/setup';
import { ScorecardPage } from './ScorecardPage';

function renderPage() {
  return render(
    <QueryClientProvider client={new QueryClient()}>
      <MemoryRouter>
        <ScorecardPage />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

/** Counts GET /health calls while passing them on to the current handlers. */
function countHealthRequests() {
  const counter = { calls: 0 };
  server.events.on('request:start', ({ request }) => {
    if (new URL(request.url).pathname === '/health') counter.calls += 1;
  });
  return counter;
}

const statusCard = () => screen.getByRole('region', { name: 'SİSTEM DURUMU' });

describe('SystemStatusCard', () => {
  it('S-2 kontrol ediliyor: yanıt gelene kadar "Kontrol ediliyor…" gösterir', async () => {
    server.use(healthHandlers.loading);
    renderPage();

    const status = await screen.findByRole('status');
    expect(status).toHaveTextContent('Kontrol ediliyor…');
    expect(statusCard()).toHaveAttribute('aria-busy', 'true');
    expect(screen.queryByText('Çalışıyor')).not.toBeInTheDocument();
  });

  it('S-3a veritabanı ulaşılamıyor: satır, açıklama, son kontrol ve izleme kimliği', async () => {
    server.use(healthHandlers['db-down']);
    renderPage();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Veritabanına şu an ulaşılamıyor. Birkaç dakika sonra yeniden deneyin.');
    const card = statusCard();
    const databaseRow = within(card).getByText('Veritabanı').parentElement!;
    expect(within(databaseRow).getByText('Ulaşılamıyor')).toBeInTheDocument();
    const apiRow = within(card).getByText('Sunucu (API)').parentElement!;
    expect(within(apiRow).getByText('Çalışıyor')).toBeInTheDocument();
    expect(within(card).getByText(new RegExp(`İzleme kimliği: ${TRACE_ID}`))).toBeInTheDocument();
    expect(within(card).getByText(/Son kontrol: \d{2}:\d{2}/)).toBeInTheDocument();
    expect(within(card).getByRole('button', { name: 'Yeniden dene' })).toBeInTheDocument();
  });

  it('S-3b sunucuya ulaşılamıyor: uyarı ve "Yeniden dene"', async () => {
    server.use(healthHandlers.offline);
    renderPage();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(
      'Sunucuya ulaşılamıyor. İnternet bağlantınızı kontrol edip yeniden deneyin.',
    );
    expect(within(statusCard()).getByText('Sunucu (API): Ulaşılamıyor')).toBeInTheDocument();
    expect(within(statusCard()).getByRole('button', { name: 'Yeniden dene' })).toBeInTheDocument();
  });

  it('yeniden dene yeniden sorgular: S-3b ve S-3a ikisinde de', async () => {
    const user = userEvent.setup();
    const requests = countHealthRequests();
    server.use(healthHandlers.offline);
    renderPage();
    await screen.findByText('Sunucu (API): Ulaşılamıyor');
    expect(requests.calls).toBe(1);

    server.use(healthHandlers['db-down']);
    await user.click(screen.getByRole('button', { name: 'Yeniden dene' }));
    await screen.findByText(/İzleme kimliği/);
    expect(requests.calls).toBe(2);

    server.use(healthHandlers.ok);
    await user.click(screen.getByRole('button', { name: 'Yeniden dene' }));
    expect(await within(statusCard()).findAllByText('Çalışıyor')).toHaveLength(2);
    expect(requests.calls).toBe(3);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('periyodik yoklama yok: pencereye odaklanmak yeniden sorgulamaz', async () => {
    const requests = countHealthRequests();
    renderPage();
    await within(await screen.findByRole('region', { name: 'SİSTEM DURUMU' })).findAllByText('Çalışıyor');

    fireEvent.focus(window);
    window.dispatchEvent(new Event('online'));
    fireEvent(document, new Event('visibilitychange'));

    expect(requests.calls).toBe(1);
  });

  it('beklenmeyen yanıt sunucuya ulaşılamıyor sayılır', async () => {
    server.use(http.get('/health', () => new Response('<html>proxy error</html>', { status: 502 })));
    renderPage();

    expect(await screen.findByRole('alert')).toHaveTextContent('Sunucuya ulaşılamıyor.');
  });
});
