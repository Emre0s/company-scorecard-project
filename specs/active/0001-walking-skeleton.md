# Spec 0001 — Walking skeleton: karne kabuğu, sistem durumu, kiracı filtresi iskeleti

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
Ekip ilk iş özelliğini yazmadan önce uçtan uca çalışan en küçük iskeleti istiyor: sunucu, veritabanı ve
tarayıcıdaki karne kabuğu birbirine bağlı çalışsın ve `scripts/check` gerçek derleme, test ve lint
adımlarını koşsun. Kullanıcı tarayıcıda brief'teki bilgi mimarisine uygun karne kabuğunu (yan menü, üst
çubuk, boş Karne sayfası) ve sistemin (sunucu ve veritabanı) çalışıp çalışmadığını görür. Kiracı
izolasyonunun iskeleti de bu spec'te kurulur: kiracı verisi yalnız etkin kurum bağlamında okunur ve
yazılır; bağlam bu spec'te testlerde kontrollü olarak verilir. Başarı: iki profil yeşil, mimari kurallar
ve kiracı filtresi bilinçli bozmayla kırmızıya dönen testlerle korunuyor. Bu spec'te iş kuralı, gerçek
veri, karne sayıları, kullanıcı girişi ve oturum **yoktur** (oturum ve kimlik doğrulama sonraki spec).

## Requirements
1. **Sistem durumu sorgusu:** Sistem, kendi durumunu oturum gerektirmeden bildirir: sunucu ve veritabanı
   için ayrı ayrı "çalışıyor" ya da "ulaşılamıyor" ve bir genel durum. Yanıt yalnız bu durumları içerir;
   sürüm, sunucu adı, bağlantı bilgisi ya da hata ayrıntısı içermez. Bu, `docs/security.md` "default deny"
   kuralının tek, adı konmuş istisnasıdır.
2. **Varsayılan ret:** Sistem durumu sorgusu dışındaki her sunucu ucu, oturumu olmayan isteği reddeder.
3. **Kiracı filtresi iskeleti (`tenant-isolation`):**
   - Kiracıya ait veri her zaman yalnız etkin kurum bağlamında okunur; başka kurumun kaydı hiçbir okumada dönmez.
   - Yazılan her kiracı kaydı etkin kurumla işaretlenir; başka kurum adına kayıt yazılamaz.
   - Etkin kurum bağlamı yokken kiracı verisine erişim reddedilir (fail-closed); sessizce boş sonuç dönmez.
   - Etkin kurum yalnız sunucunun kendi kurduğu bağlamdan gelir; istekle gelen bir kurum bilgisi bağlamı değiştiremez.
     Bu spec'te bağlam testlerde kontrollü olarak kurulur; oturumdan kurulması sonraki spec'tedir.
4. **Mimari kurallar:** `docs/architecture.md` FD-1…FD-5 otomatik testlerle denetlenir; bir kuralın
   ihlali `scripts/check`'i kırmızı yapar.
5. **Doğrulama sözleşmesi:** `scripts/check.conf` adımları etkinleşir; hızlı profil entegrasyon dışı bütün
   testleri, tam profil bütün testleri koşar ve her test tam olarak bir profilde çalışır
   (`docs/testing.md`, Two speeds rule 4).
6. **Karne kabuğu:** Tarayıcıda açılış ekranı Karne'dir: yan menü, üst çubuk, dört kahraman kartı
   (Hedef → Gerçekleşen, Açık teklif hattı, Bu ay gelir − gider, Geciken tahsilat) "Henüz veri yok"
   boş durumunda, boş grafik alanı ve sistem durumu kartı.
   - Diğer menü öğeleri (Teklif Hattı, İşler ve Gelir, Giderler, Hedefler, Ayarlar) görünür, "yakında" etiketiyle
     devre dışıdır; seçilemez ve hiçbir yere gitmez.
   - Üst çubukta kullanıcı rozeti yerine "Oturum açma yakında" etiketi gösterilir.
7. **Sistem durumu kartının davranışı:** Kart durumu yalnız sayfa açılışında ve "Yeniden dene" ile sorgular;
   periyodik yoklama yoktur. Veritabanı 2 saniye içinde yanıt vermezse "ulaşılamıyor" sayılır. "Son kontrol"
   saati `SS:dd` biçiminde, tarayıcının yerel saatiyle gösterilir (kurum saat dilimi sonraki spec'lerde).
8. **Dar ekran:** 768 px'in altında yan menü bir menü düğmesine dönüşür; düğme menüyü açar ve kapatır.

## User experience
- **Flow:** Kullanıcı uygulamanın adresini açar → Karne kabuğu yüklenir → sistem durumu kartı "Kontrol
  ediliyor…" gösterir → sunucu ve veritabanı durumu görünür. Bir bileşen ulaşılamıyorsa kullanıcı açıklamayı
  okur ve "Yeniden dene" ile tekrar sorgular. Dar ekranda menü düğmesiyle menüyü açar.
- **States:**
  - S-1 **Başarılı:** iki bileşen "Çalışıyor", son kontrol saati; kahraman kartları ve grafik "Henüz veri yok".
  - S-2 **Yükleniyor:** kahraman kartları ve grafik iskelet yer tutucu; sistem durumu "Kontrol ediliyor…".
  - S-3a **Hata — veritabanı:** sunucu "Çalışıyor", veritabanı "Ulaşılamıyor"; açıklama, son kontrol, izleme
    kimliği, "Yeniden dene".
  - S-3b **Hata — sunucuya ulaşılamıyor:** "Sunucuya ulaşılamıyor" uyarısı ve "Yeniden dene".
  - S-4 **Dar ekran (< 768 px):** üstte menü düğmesi ve logo; kartlar tek sütun.
  - Boş durum: S-1'in kahraman kartları ve grafiği (bu spec'te veri yok).
  - Yetki yok: bu spec'te yok (oturum yok).
- **Design reference:** Claude Artifact mockup "Şirket Karnesi — 0001 Walking skeleton mockup",
  https://claude.ai/artifact/9HE7rXxK7K5iMHvRVvtnKN — **sürüm `1797067101-e438`** (artboard'lar: S-1 Main,
  S-2 Loading, S-3 Error (S-3a + S-3b), S-4 Mobile). Görsel dil `docs/brief/sirket-karnesi-domain-brief.pdf`
  Ekran 1'den. Mockup değişirse spec değişir (R-08).
- **Accessibility:** Sayfa dili Türkçe; menü klavyeyle gezilebilir, odak görünür; durumlar yalnız renkle değil
  metin ve simgeyle ("Çalışıyor" / "Ulaşılamıyor") ayrılır; metin kontrastı ≥ 4.5:1; hata mesajı ekran
  okuyucuya duyurulur; dokunma hedefleri ≥ 44 px; menü düğmesinin erişilebilir adı ve açık/kapalı durumu var.

## Constraints & out of scope
- Sensitive area: tenant-isolation
- Kontrollü kiracı bağlamı yalnız testlerde kurulur; üretimde oturum olmadığından kiracı verisine erişen bir ekran yoktur.
- Yığın, katmanlar ve araçlar `docs/architecture.md`, `docs/conventions.md`, `docs/testing.md`'deki kararlara uyar.
- Bu spec `docs/conventions.md`'ye **mockup kuralını** ekler: her UI spec'i brief'in görsel diline uygun bir
  Claude Artifact mockup'ına, onaylanan sürüm kimliğiyle bağlanır; artifact herkese açık paylaşılmadan önce
  insan onayı alınır.
- **Out of scope:** kullanıcı girişi, oturum, roller (sonraki spec); kahraman sayıların hesaplanması; herhangi
  bir iş varlığı (müşteri, teklif, iş…); Excel içe aktarımı; e-posta; deploy ve barındırma (B-7); e2e testi.
- Split: proposed 0001 walking skeleton + 0002 kiracı bağlamı ve filtresi; kept as one — Emre Söylemez,
  2026-12-12, eğitim kapsamı korunuyor.

## Acceptance criteria
- [ ] AC-1 — Sunucu ve veritabanı erişilebilirken sistem durumu sorgusu oturumsuz yanıt verir: sunucu "çalışıyor", veritabanı "çalışıyor", genel durum "çalışıyor"; yanıtta sürüm, sunucu adı, bağlantı bilgisi ya da hata ayrıntısı yoktur.
- [ ] AC-2 — Veritabanı erişilemezken ya da 2 saniye içinde yanıt vermezken sistem durumu sorgusu veritabanını "ulaşılamıyor", genel durumu "ulaşılamıyor" bildirir ve hizmetin kullanılamadığını belirten bir yanıt durumuyla döner; bağlantı hatasının ayrıntısı yanıtta yoktur.
- [ ] AC-3 — Sistem durumu sorgusu dışındaki her sunucu ucu oturumsuz isteği reddeder (401); yeni eklenen bir uç bu denetime kendiliğinden girer.
- [ ] AC-4 — Kontrollü olarak A kurumu bağlamı kurulduğunda kiracı verisi okumaları yalnız A'nın kayıtlarını döndürür; B kurumunun kayıtları hiçbir okumada dönmez.
- [ ] AC-5 — A kurumu bağlamında yazılan bir kiracı kaydı A ile işaretlenir; isteğin taşıdığı başka bir kurum bilgisi kaydın kurumunu değiştirmez.
- [ ] AC-6 — Etkin kurum bağlamı yokken kiracı verisine erişim reddedilir; ne boş sonuç ne de herhangi bir kurumun kaydı döner.
- [ ] AC-7 — FD-1…FD-5'in her biri için bir mimari testi vardır ve kurala bilinçli aykırı bir değişiklik o testi kırmızıya çevirir.
- [ ] AC-8 — Hızlı profil entegrasyon testlerini koşmaz, tam profil koşar; her test tam olarak bir profilde çalışır (etiket seçicisi, liste değil).
- [ ] AC-9 — S-1: Karne kabuğu açılışta yan menüyü (Karne etkin), üst çubuğu, dört kahraman kartını "Henüz veri yok" ile, boş grafik alanını ve sistem durumunda iki bileşeni "Çalışıyor" ile ve `SS:dd` biçiminde son kontrol saatiyle gösterir; diğer menü öğeleri "yakında" etiketiyle devre dışıdır ve üst çubukta "Oturum açma yakında" yazar.
- [ ] AC-10 — S-2: Sistem durumu yanıtı gelene kadar kart "Kontrol ediliyor…" ve yer tutucular gösterir.
- [ ] AC-11 — S-3a/S-3b: Veritabanı ulaşılamıyorsa veritabanı satırı "Ulaşılamıyor", açıklama ve izleme kimliği gösterilir; sunucuya hiç ulaşılamıyorsa "Sunucuya ulaşılamıyor" gösterilir; ikisinde de "Yeniden dene" durumu yeniden sorgular.
- [ ] AC-12 — S-4: 768 px'in altında yan menü yerine menü düğmesi görünür; düğme klavye ve dokunmayla menüyü açar/kapatır ve açık/kapalı durumunu erişilebilir olarak bildirir.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 (onaydan sonra değişmedi) |
| Fix rounds | 2 (fix-1: review round 1; fix-2: verify L-1) |
| Review findings: real / noise / deferred | 5 / 2 / 3 (real: H-1, M-1, L-2, I-2, verify L-1 · noise: round-1 I-1, verify I-1 · deferred: B-9, B-10, B-11) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 (henüz üretimde değil) |
