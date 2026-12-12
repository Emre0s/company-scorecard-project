# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Tahakkuk (hak ediş) esaslı gerçekleşme, kurum ayarı olarak — Source: bootstrap 2026-12-12 (domain brief §9) — Severity: n/a
  — Recommendation: pilot bir hizmet şirketi ihtiyacı gösterirse spec; `Target.metric` alanı (BR-18) yer açar — Deferred by: Emre Söylemez, 2026-12-12, v1 nakit esası; iki hesap yolu test yükünü ikiye katlar
- **B-2** — Geçmiş ay kapanış kilidi — Source: bootstrap 2026-12-12 (domain brief §9) — Severity: n/a
  — Recommendation: pilot geri bildirimine göre karar; v1 serbest + EventLog (BR-19) — Deferred by: Emre Söylemez, 2026-12-12, pilot belirleyecek
- **B-3** — Ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) — Source: bootstrap 2026-12-12 (domain brief §9) — Severity: n/a
  — Recommendation: v1 sonrası, `Target.metric` üzerinden ayrı spec — Deferred by: Emre Söylemez, 2026-12-12, v1 yalnız tahsil edilen gelir
- **B-4** — Fiyatlama modeli (kurum başı / kullanıcı başı) ve abonelik/ödeme — Source: bootstrap 2026-12-12 (domain brief §9) — Severity: n/a
  — Recommendation: satış kararı; karar verilince ödeme ayrı spec (hassas alan adayı) — Deferred by: Emre Söylemez, 2026-12-12, satış kararı, v1'de ödeme kodu yok
- **B-5** — KDV dahil (brüt) gösterim tercihi — Source: bootstrap 2026-12-12 (domain brief §9) — Severity: n/a
  — Recommendation: v2'de kurum ayarı olarak — Deferred by: Emre Söylemez, 2026-12-12, v1 yalnız KDV hariç (BR-12)
- **B-6** — KVKK: kurum silme ve veri dışa aktarma talebinin otomasyonu — Source: bootstrap 2026-12-12 — Severity: n/a
  — Recommendation: pilot canlıya geçmeden önce süreç; otomasyon `personal-data` hassas alanında spec — Deferred by: Emre Söylemez, 2026-12-12, v1'de elle karşılanır
- **B-7** — Barındırma bölgesi (Türkiye / AB) ve e-posta servisi seçimi — Source: bootstrap 2026-12-12 — Severity: n/a
  — Recommendation: haftalık karne e-postası spec'inden ve ilk deploy'dan önce ADR — Deferred by: Emre Söylemez, 2026-12-12, deploy kararı henüz yok
- **B-8** — Depoyu OneDrive dışına taşımak (ör. `C:\dev\company-scorecard-project`); OneDrive `node_modules`/`bin`/`obj` eşitlemesi derlemeyi yavaşlatır, dosya kilidi ve flaky test üretir — Source: bootstrap 2026-12-12 — Severity: n/a
  — Recommendation: walking skeleton BUILD'inden önce taşı; flaky test görülürse R-03'te önce bunu ele — Deferred by: Emre Söylemez, 2026-12-12, şimdilik ertelendi
- **B-9** — `ExecuteUpdate` ile `OrgId` başka kuruma taşınabilir; `SaveChanges` kiracı kuralı bu yolda çalışmaz — Source: spec 0001, review round 1 (`src/backend/Scorecard.Api/Persistence/ScorecardDbContext.cs:78-104`) — Severity: Low
  — Recommendation: ilk kiracı entity'sinin spec'i, `ExecuteUpdate`'te `OrgId` hedeflenmesini bir IL kuralıyla (`SetProperty` argümanı) ya da bir `IQueryExpressionInterceptor` ile yasaklasın — Deferred by: Emre Söylemez, 2026-12-12, bugünkü kodda yazma yolu yok; çözüm ilk iş entity'siyle tasarlanmalı
- **B-10** — Kiracılar arası stub silme/güncelleme denemesi `DbUpdateConcurrencyException` olarak döner; bir uç nokta bunu 409'a eşlerse başka kurumdaki anahtarın varlığı sızar (`docs/security.md:41` 404 ister) — Source: spec 0001, review round 2 (`src/backend/Scorecard.Api/Persistence/ScorecardDbContext.cs:13-15, 78`) — Severity: Info
  — Recommendation: ilk kiracı entity'sinin spec'i (B-9 ile birlikte), kiracı bağlamındaki `DbUpdateConcurrencyException`'ı 404'e eşlesin ve bunu bir testle göstersin — Deferred by: Emre Söylemez, 2026-12-12, bugün yazma uç noktası yok; eşleme ilk yazma uç noktasıyla tasarlanmalı
- **B-11** — Req 3/4 ("istekle gelen kurum bilgisi bağlamı değiştiremez") için kriter de test de yok; `TenantContext.Establish`'in yeniden kurulma koruması kaldırılınca bütün testler yeşil kalıyor — Source: spec 0001, verify (`src/backend/Scorecard.Api/Tenancy/TenantContext.cs:18-21`) — Severity: Low
  — Recommendation: bağlamı oturumdan kuran spec (oturum/auth), bağlamın istek içinde başka kuruma değiştirilemediğini bir kabul kriteri ve testle göstersin — Deferred by: Emre Söylemez, 2026-12-12, bugün hiçbir istek yolu `Establish`'e ulaşmıyor; test bağlamı kuran kodla yazılmalı
- **B-12** — ANEW betikleri (`scripts/status`, `scripts/gate`, `scripts/doctor`) başlık ve bulgu eşleştirmesinde `awk tolower` kullanır; `tr_TR` yerel ayarında "VERIFY"→"verıfy" olur, VERIFY turu okunmaz ve `gate triage` "neither a review round nor a VERIFY round" diye reddeder (Known traps `docs/conventions.md:82`'deki geçici çözüm bu makinede kurulu değildi) — Source: spec 0001, review round 3 triage kaydı — Severity: Low
  — Recommendation: betiklerdeki `awk` çağrıları yerel ayardan bağımsız olsun (`LC_ALL=C` ile çağırma ya da `[Vv][Ee][Rr][Ii][Ff][Yy]` gibi harf sınıfları) ve `selftest`'e `tr_TR.UTF-8` altında bir koşu eklensin; düzeltme ayrı bir değişiklikte ya da ANEW upstream'inde — Deferred by: Emre Söylemez, 2026-12-12, spec 0001'in kapsamı dışında; şimdilik `LC_ALL=C` ile çalıştırılıyor
- **B-13** — CI'daki `doctor` job'unda `actions/setup-node` yok; runner'ın varsayılan Node'u 26'nın altında olduğu için doctor `web-install` önkoşulunu karşılanmamış görür ve fast/full profilleri "not runnable" (R-13) diye uyarır; `check` job'u Node 26 kurduğu için yeşil — Source: spec 0001, PR #2 CI (`.github/workflows/` `doctor` job'u; `scripts/check.conf:17`) — Severity: Low
  — Recommendation: `doctor` job'una `check` job'undaki gibi `actions/setup-node@v4` + `node-version: 26` eklensin; uyarı sayısı 4'ten 1'e (ya da B-14 ile 0'a) inmeli — Deferred by: Emre Söylemez, 2026-12-12, spec 0001'in kapsamı dışında; `doctor --strict` geçiyor, yalnız uyarı
- **B-14** — `.claude/hooks/protect-shipped.sh` git'te çalıştırılabilir değil (mod `100644`); Linux/macOS'ta `specs/done/` koruma hook'u çalışmaz, doctor "hook not executable" uyarır — Source: spec 0001, PR #2 CI (`git ls-files -s .claude/hooks/protect-shipped.sh`) — Severity: Low
  — Recommendation: `git update-index --chmod=+x .claude/hooks/protect-shipped.sh` ile tek commit; diğer `.claude/hooks/*.sh` dosyaları da aynı açıdan kontrol edilsin — Deferred by: Emre Söylemez, 2026-12-12, spec 0001'in kapsamı dışında; Windows'ta yerelde etkisi yok
