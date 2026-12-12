# Architecture

> Bootstrap 2026-12-12 ile dolduruldu. Agents read this file before planning; vague answers here become vague code.

## System overview
<!-- 3–6 sentences: what the system is, its architectural style (monolith / modular monolith /
services / etc.), and the one-line reason for that choice (link the ADR). -->
Şirket Karnesi tek deploy edilen bir **modüler monolittir**: ASP.NET Core 10 Minimal API backend, aynı alan
adından sunulan React 19 SPA ve PostgreSQL 18. Kod alan modüllerine bölünür; iş kuralları EF Core'dan ve
ASP.NET'ten bağımsız saf bir Domain projesindedir. Gerekçe: kurum başına ≤10 kullanıcı ölçeğinde servisler
yalnız yük getirir; saf Domain zincir kurallarını veritabanısız, milisaniyede test ettirir.
Depo tek depodur (monorepo):

```
src/backend/Scorecard.Domain/     saf C#: durum geçişleri, dağıtım, BR-7, GECİKTİ, hedef roll-up
src/backend/Scorecard.Api/        endpoint'ler, uygulama servisleri, EF Core DbContext, migration'lar
src/frontend/                     React + Vite SPA (ekran klasörleri: scorecard, pipeline, jobs, expenses, targets, shared)
tests/Scorecard.Domain.Tests/     birim testleri
tests/Scorecard.Api.Tests/        entegrasyon testleri (Testcontainers PostgreSQL) + mimari testleri
```

## Modules / components and ownership
<!-- One row per module: single responsibility + the data it owns (conceptual, not table-level). -->
Her modül iki projede de aynı klasör adıyla bulunur (`Scorecard.Domain/<Modül>`, `Scorecard.Api/<Modül>`).

| Module | Single responsibility | Owns |
|---|---|---|
| `Tenancy` | Kurum, kullanıcı, rol; oturumdaki kurum bağlamı | Organization, User |
| `Customers` | Hafif müşteri kartı | Customer |
| `Quotes` | Teklif yaşam döngüsü ve revizyon zinciri | Quote, QuoteRevision |
| `Jobs` | İş, dağıtım şablonları, gelir planı, tahsilat | Job, RevenueLine |
| `Expenses` | Gider girişi, tekrar kuralları, gider önerileri | Expense |
| `Targets` | Aylık hedefler, roll-up, değişiklik tarihçesi | Target (+ tarihçe) |
| `Scorecard` | Karne görünümü ve haftalık karne e-postası — **salt okur** | — (hiçbir veri) |
| `Import` | Excel'den müşteri, açık teklif, gider aktarımı | — (yalnız aktarım raporu) |
| `Audit` | Olay kaydı | EventLog |

## Communication rules
<!-- When is a direct call allowed, when an event/message, when is it forbidden? -->
- Modüller arası etkileşim, hedef modülün **public uygulama servisi** çağrılarak, aynı süreç ve aynı
  veritabanı transaction'ı içinde yapılır (ör. `Quotes` KAZANILDI → `Jobs` servisi İşi açar). v1'de mesaj
  kuyruğu ya da asenkron olay yoktur.
- `Audit` her modülden doğrudan çağrılır (EventLog'a ekleme); `Audit` başka modülü çağırmaz.
- Önyüz yalnız HTTP API'yi çağırır (TanStack Query); sunucu verisi önyüzde tekrar hesaplanmaz.

## Forbidden dependencies (make them testable)
<!-- Concrete prohibitions an architecture test could assert, e.g.
"Module A never accesses Module B's internal types or storage — only its public interface." -->
Mimari testleri (`tests/Scorecard.Api.Tests/Architecture`: NetArchTest tip bağımlılıkları, Mono.Cecil IL taraması çağrıları) bunları zorlar:

1. **FD-1:** `Scorecard.Domain`, `Scorecard.Api`'ye, `Microsoft.EntityFrameworkCore*`'a ve `Microsoft.AspNetCore*`'a
   bağımlı olamaz.
2. **FD-2:** Bir modül başka bir modülün tablolarına/entity'lerine doğrudan yazamaz; yalnız o modülün public
   uygulama servisini çağırır. **Test edilebilir biçimi:** bir modülün entity'leri, DbSet erişimi ve yazma
   kodu `Scorecard.Domain.<Modül>.Internal` / `Scorecard.Api.<Modül>.Internal` ad alanında durur; başka bir
   modülün ad alanındaki hiçbir tip bunlara bağımlı olamaz (public servis `Internal` dışında).
3. **FD-3:** `Scorecard` modülü hiçbir veriyi değiştiremez (yazma servisi çağırmaz, `SaveChanges` çağırmaz);
   aylık toplam tablosu tutulmaz.
4. **FD-4:** `Import` tabloya doğrudan yazamaz; ekranların kullandığı aynı uygulama komutlarını çağırır (BR-1…BR-20
   içe aktarımda da geçerlidir).
5. **FD-5:** Kiracı filtresi atlanamaz: her sorgu EF Core global query filter ile `org_id`'ye göre süzülür;
   `IgnoreQueryFilters()` yasaktır; ham SQL (`FromSql`, `SqlQuery`) yalnız `Scorecard` modülünde ve `org_id`
   parametresiyle kullanılır.
6. **FD-6:** Önyüz iş kuralı hesaplamaz (GECİKTİ, toplamlar, kazanma oranı, dağıtım sunucudan gelir) ve
   tutarla aritmetik yapmaz.

## Deliberately out of scope
<!-- Conscious non-goals for the current version. -->
- Mikroservisler, mesaj kuyruğu, olay kaynaklı (event-sourced) model.
- Açık API (v2), muhasebe entegrasyonu (v2), SSO (v2), on-prem kurulum.
- Çoklu para birimi (v3), senaryo/projeksiyon motoru (v3).
- Ayrı raporlama veritabanı ya da önbelleklenmiş karne tabloları (FD-3).
