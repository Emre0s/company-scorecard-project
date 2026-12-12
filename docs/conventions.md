# Conventions

> Bootstrap 2026-12-12 ile dolduruldu. Only rules that are real: every rule here should be
> either enforced by tooling (preferred) or checked in review. Aspirations don't belong here.

## Language
<!-- Set at bootstrap (step 0) and mirrored in AGENTS.md. Changing it later is allowed — edit both
     places; existing documents are not translated retroactively. -->
- Chat language (interviews, sessions): Turkish (`tr`)
- Document language (docs/, specs, plans, ADRs, review and verify reports): Turkish (`tr`)
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: English (alan adları `docs/domain.md` sözlüğündeki
  İngilizce karşılıklar: `Quote`, `Job`, `RevenueLine`, …). Kullanıcıya görünen metinler Türkçe ve tek bir
  kaynak dosyada (`src/frontend/src/shared/i18n/tr.ts`; backend e-posta metinleri için tek `.resx`).
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions
<!-- Pin what matters. -->
- .NET 10 (LTS), C# 14 — `global.json` ile SDK 10.0.x sabitlenir. ASP.NET Core 10 Minimal API (endpoint grupları).
- EF Core 10 + Npgsql (EF Core sağlayıcısı) + EFCore.NamingConventions; migration'lar kodda.
- PostgreSQL 18.
- Node 26 (LTS), npm; React 19, TypeScript 5 (`strict: true`), Vite; TanStack Query, React Router, Recharts.
- Excel: ClosedXML.

## Naming
<!-- Files, types, tests, branches — whatever the team must keep consistent. -->
- C#: .NET standardı (PascalCase tip/üye, `_camelCase` alan), dosya = tip adı; `.editorconfig` + `dotnet format`.
- TypeScript: camelCase değişken/fonksiyon; React bileşen dosyaları PascalCase (`ScorecardPage.tsx`); ESLint + Prettier.
- Veritabanı: snake_case (EFCore.NamingConventions), tablo adları çoğul (`revenue_lines`).
- Testler: `Method_Condition_ExpectedResult` (C#); Vitest'te `describe('<Bileşen>')` + davranış cümlesi.
- Hata kodları: `<modül>.<durum>` küçük harf, snake_case (`quote.already_closed`).
- Dallar ve commit'ler: `docs/git.md`.

## Error handling
<!-- The one blessed pattern. What never leaks to users. -->
- Alan kuralı ihlali istisna değildir: Domain metotları `Result<T>` döner, hata `DomainError(code)` ile
  (`quote.already_closed`). İstisna yalnız beklenmeyen durumlar içindir.
- API hataları RFC 9457 `ProblemDetails` olarak döner: 400 doğrulama · 403 yetki yok · 404 bulunamadı
  (başka kurumun kaydı dahil) · 409 durum çakışması · 422 iş kuralı ihlali; gövdede `code` alanı.
- Önyüz Türkçe mesajı `code`'dan üretir (i18n kaynak dosyası); sunucu metnini göstermez.
- Beklenmeyen hata: kullanıcı genel mesaj + izleme kimliği (trace id) görür; ayrıntı yalnız logda.
- Kullanıcıya **asla** sızmaz: stack trace, SQL, iç kimlikler dışında başka kurumun hiçbir verisi, kişisel veri.

## Data rules
<!-- e.g. money/percentages use decimal types; timestamps are UTC; IDs are ... -->
1. **Tutar:** C# `decimal`, PostgreSQL `numeric(18,2)`; `double`/`float` tutar için yasak. JSON'da tutar
   **string**'dir (`"125000.00"`, `InvariantCulture`). Önyüz tutarla hesap yapmaz, yalnız biçimlendirir.
2. **Yuvarlama:** bölmede kuruşa `MidpointRounding.AwayFromZero`; artan kuruş son taksite eklenir
   (1.000 / 3 → 333,33 + 333,33 + 333,34) — BR-7 korunur.
3. **Dönem:** `Period` değer nesnesi, `YYYY-MM`; her katmanda `"YYYY-MM"` string olarak taşınır, `DateTime`/`Date` değildir.
4. **Zaman:** anlık zaman UTC (`timestamptz`, `DateTimeOffset`); saatsiz tarih `DateOnly` (`date`). "Ay bitti mi"
   (BR-8) kurumun saat diliminde (`Organization.TimeZone`, varsayılan `Europe/Istanbul`) hesaplanır. Saat her
   yerde `TimeProvider` üzerinden okunur; `DateTime.Now`/`UtcNow` doğrudan kullanılmaz.
5. **Kimlik:** iç kimlikler UUIDv7 (`Guid.CreateVersion7()`). Gösterim kimlikleri `TKF-YYYY-NNN` (kurum + yıl
   başına) ve `İŞ-NNN` (kurum başına) sıralı ve boşluksuzdur; benzersizliği veritabanı kısıtı korur.
6. **Kiracı:** her kiracı verisi tablosunda `org_id NOT NULL`; `org_id` yalnız oturumdan gelir (`docs/security.md`).
7. **Salt ekleme:** `quote_revisions` ve `event_log` için uygulama yalnız `INSERT` yapar.

## UI and design
- **Mockup kuralı (spec 0001):** her UI spec'i brief'in görsel diline (`docs/brief/`) uygun bir Claude Artifact
  mockup'ına, onaylanan **sürüm kimliğiyle** bağlanır (spec'in "Design reference" satırı); mockup değişirse spec
  değişir (R-08). Artifact herkese açık paylaşılmadan önce insan onayı alınır.
- Renk ve ölçü token'ları mockup'tan `src/frontend/src/shared/styles/app.css` içindeki CSS değişkenlerine alınır.

## Known traps
<!-- Starts empty. One line per trap of this stack that a builder can know up front:
     "<trap> — <what to do instead> — from <spec/finding>". A line is added when triage marks a
     finding real and the reviewer says a build-time rule would have caught it; the human
     approves it at triage as Amendment A-n and the Developer writes it in the fix round.
     Builders read this section before the first plan step.
     A trap that tooling can catch moves to "Enforced by tooling" instead. -->
- Türkçe İ/ı: `tr-TR` kültüründe `"title".ToUpper()` → `"TİTLE"` — kod, kimlik ve anahtarlarda `ToUpperInvariant()` / `StringComparison.Ordinal`; kültürlü dönüşüm yalnız gösterimde — from bootstrap 2026-12-12
- `tr-TR` sayı biçimi (`1.250.000,50`: bin ayracı nokta, ondalık virgül) — Excel ve form ayrıştırmasında kültürü açıkça ver; JSON'u her zaman `InvariantCulture` ile yaz — from bootstrap 2026-12-12
- Npgsql `timestamptz`'ye UTC olmayan `DateTime` yazınca istisna atar — `DateTimeOffset` ya da `Kind=Utc` kullan, `DateTime.Now` asla — from bootstrap 2026-12-12
- EF Core kiracı filtresi `IgnoreQueryFilters()` ve ham SQL ile atlanır — ikisi de yasak (istisna: `Scorecard` ham SQL'i `org_id` parametresiyle); incelemede bu kalıplar aranır — from bootstrap 2026-12-12
- System.Text.Json `decimal`'i sayı yazar, JS'te ondalık hassasiyet kaybolur — tutarlar için string converter; önyüzde tutarı `Number`'a çevirip hesaplama — from bootstrap 2026-12-12
- `new Date("2026-12")` UTC gece yarısı ayrıştırılır, İstanbul'da ay kayabilir — `Period`'u `"YYYY-MM"` string taşı, `Date`'e çevirme — from bootstrap 2026-12-12
- Excel: tarihler OA double, sayılar metin, birleştirilmiş hücreler ve gizli satırlar gelebilir — ayrıştırıcıda her biri için test; formül değil saklı değer okunur — from bootstrap 2026-12-12
- Arda kalan süreçler: MSBuild düğümleri / VBCSCompiler, `vitest` izleme modu, Testcontainers Ryuk — `-nodeReuse:false --disable-build-servers`, her zaman `vitest run`; residue testi `check.conf` her değiştiğinde — from bootstrap 2026-12-12
- ANEW betikleri (`scripts/gate`, `scripts/status`, `scripts/selftest`) `tr_TR` yerel ayarında `awk tolower` ile "VERIFY"→"verıfy", "Info"→"ınfo" yapar; VERIFY turları ve Info bulguları yanlış okunur — Git Bash'te `export LC_ALL=C.UTF-8` (`~/.bashrc`, kullanıcı ayarlar); `C.UTF-8` ile selftest 806/0 — from bootstrap 2026-12-12
- Depo OneDrive altında (`C:\Users\…\OneDrive\Desktop\…`): `node_modules`, `bin/`, `obj/` eşitlemesi derlemeyi yavaşlatır, dosya kilidi ve flaky test üretir — depoyu OneDrive dışına taşı (ertelendi: `specs/backlog.md` B-8) — from bootstrap 2026-12-12
- EF Core global query filter `SaveChanges`'ın UPDATE/DELETE WHERE'ine girmez — kiracı sütununu (`OrgId`) concurrency token yap; stub ile Remove/Attach başka kurumun satırını etkilemesin — from spec 0001, H-1
- Vitest `test.env.TZ` worker'ın saat dilimini değiştirmez — `vite.config.ts`'te ana süreçte `process.env.TZ` ata — from spec 0001, I-2
- tr-TR makinede `dotnet` CLI çıktısı yerelleşir — çıktı ayrıştıran adımlarda `DOTNET_CLI_UI_LANGUAGE=en` — from spec 0001, I-2

## Enforced by tooling
<!-- List what the compiler/linter/analyzers already enforce, so review doesn't re-litigate it.
Wire new rules into `scripts/check` whenever possible — prose is advice, tooling is law. -->
Spec 0001'den beri `scripts/check`'te etkin:
- C#: `Nullable=enable`, `TreatWarningsAsErrors=true`, .NET analizörleri (`AnalysisLevel=latest-recommended`,
  `EnforceCodeStyleInBuild`), `.editorconfig` adlandırma kuralları, `dotnet format --verify-no-changes`.
  Testlerde yalnız CA1707 kapalıdır (`Method_Condition_ExpectedResult` adları).
- TypeScript: `strict: true`, `tsc --noEmit`; ESLint (`react-hooks`, `no-restricted-syntax` ile
  `dangerouslySetInnerHTML` yasağı); Prettier `--check`.
- Mimari: `ArchitectureTests` FD-1…FD-5'i (`docs/architecture.md`) zorlar — NetArchTest tip bağımlılıklarını,
  Mono.Cecil IL taraması `IgnoreQueryFilters`/`FromSql*`/`SqlQuery*` ve yazma çağrılarını yakalar.
- Kiracı: `ScorecardDbContext` her `ITenantScoped` entity'ye konvansiyonla filtre koyar ve `SaveChanges`'ta
  kurumu damgalar; bağlam yokken erişim istisna atar (`TenantFilterTests`).
- Bağımlılık açıkları: `audit` ve `web-audit` (full profil).
