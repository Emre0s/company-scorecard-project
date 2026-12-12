# Security

> Bootstrap 2026-12-12 ile dolduruldu. Baseline rules agents must honor in every plan and review.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Yerelde `dotnet user-secrets`, sunucuda ortam değişkenleri; depoda yalnız `.env.example`
  (bağlantı dizesi, OAuth istemci sırları, e-posta servisi anahtarı burada adıyla listelenir, değersiz).

## Input & output
<!-- Validation strategy at boundaries; what is escaped/encoded; what never leaks in error messages. -->
- **Doğrulama:** her istek API sınırında .NET 10 yerleşik Minimal API doğrulamasıyla doğrulanır; iş kuralları
  ayrıca Domain'de (`Result<T>`). Önyüz doğrulaması yalnız kullanıcı kolaylığıdır, güvence değildir.
- **Kodlama:** React metni kaçışlar; `dangerouslySetInnerHTML` yasaktır (ESLint). Haftalık karne e-postasında her
  değer HTML-encode edilir. SQL yalnız parametreli (EF Core / parametreli ham SQL); string birleştirmeyle SQL yasak.
- **Excel içe aktarımı:** yalnız `.xlsx` (`.xlsm`, `.xls`, `.csv` reddedilir), en fazla 5 MB; formüller
  çalıştırılmaz, saklı değer okunur; hatalı satırlar raporlanır, hiçbir satır sessizce atlanmaz; dosya diske
  kalıcı yazılmaz.
- **Asla sızmaz** (hata mesajı, log, e-posta): stack trace, SQL, başka kurumun verisi; loglarda e-posta ve
  iletişim bilgisi yerine yalnız kimlikler (`personal-data`).
- **KVKK (`personal-data`):** yalnız gerekli kişisel veri toplanır. Kurum silme / veri dışa aktarma talebi v1'de
  elle karşılanır; otomasyonu ve barındırma bölgesi `specs/backlog.md`'de.

## AuthN / AuthZ
<!-- Who may call what; where authorization is enforced; default-deny statements. -->
Hassas alanlar: `auth`, `tenant-isolation` (`docs/domain.md`).
- **Kimlik doğrulama:** ASP.NET Core Identity (parola özeti varsayılan PBKDF2); Google ve Microsoft girişi
  OpenID Connect dış giriş olarak. Parola en az 12 karakter; e-posta doğrulaması zorunlu; 5 hatalı denemede
  geçici kilit; giriş ve parola sıfırlama uçlarında rate limiting.
- **Oturum:** SPA ile API aynı alan adından sunulur; oturum `HttpOnly`, `Secure`, `SameSite=Lax` çerezde.
  Durum değiştiren her istekte antiforgery (CSRF) doğrulaması. Token `localStorage`/`sessionStorage`'a yazılmaz.
- **Default deny:** fallback authorization policy kimliği doğrulanmamış her isteği reddeder (401); her endpoint
  izin verdiği rolleri açıkça bildirir. Roller: sahip · satış · finans · görüntüleyici; görüntüleyici hiçbir
  yazma endpoint'ine erişemez (403, BR-13).
- **Tek istisna — `GET /health`** (spec 0001): oturumsuz yanıt verir (`AllowAnonymous`); gövde yalnız
  `status` ve `components.{api,database}` = `ok|unavailable` içerir — sürüm, sunucu adı, bağlantı bilgisi, hata
  ayrıntısı yok; izleme kimliği gövdede değil `X-Trace-Id` başlığında. Başka bir anonim uç ADR ister;
  `EndpointAuthorizationTests` her uçta bunu denetler.
- **Kiracı:** `org_id` **yalnız** oturumdaki kullanıcıdan alınır; URL, gövde ya da başlıktaki `org_id` hiçbir zaman
  kullanılmaz. Her sorgu global query filter ile süzülür (FD-5). Başka kurumun kaydı **404** döner (varlığı sızmaz).

## Dependencies
<!-- Policy for adding new dependencies: who approves, what gets checked (license, maintenance, CVEs). -->
- Yeni bağımlılık planda gerekçesi, lisansı ve bakım durumuyla yazılır; plan onayıyla onaylanır. Hassas
  alandaki bir bağımlılık (kimlik, kriptografi) her zaman insan onayı ister.
- **İzinli lisanslar:** MIT, Apache-2.0, BSD-2/3-Clause, MPL-2.0. **Yasak:** GPL/AGPL/LGPL ve ticari lisansa geçmiş
  paket sürümleri (ör. FluentAssertions v8+, MediatR ve AutoMapper'ın ticari sürümleri).
- **Açık denetimi:** `dotnet list package --vulnerable --include-transitive` ve `npm audit --audit-level=high`,
  full profilde (ağ ister) ve CI'da; high/critical açık check'i kırmızı yapar.
- **Baştan onaylı (bootstrap 2026-12-12):** EF Core, Npgsql.EntityFrameworkCore.PostgreSQL, EFCore.NamingConventions,
  ClosedXML, Microsoft.Extensions.TimeProvider.Testing, xUnit v3, Testcontainers.PostgreSql, NetArchTest;
  React, React Router, TanStack Query, Recharts, Vite, TypeScript, Vitest, React Testing Library, jsdom, MSW,
  ESLint, Prettier; ekran görüntüsü için (check dışı) Playwright.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
