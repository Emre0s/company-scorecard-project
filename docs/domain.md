# Domain

> Bootstrap 2026-12-12 ile dolduruldu. Kaynak: `docs/brief/sirket-karnesi-domain-brief.pdf` (Alan Tanım Dokümanı v1.0)
> ve bootstrap mülakatı. Burada olmayan bir terim için ajan kendi anlamını uydurur — eksik terimi ekleyin.

## Product & goal
**Şirket Karnesi**, 5–100 kişilik KOBİ'ler için çok kiracılı SaaS yönetim karnesidir. Zincir:
teklif → iş → gelir planı → tahsilat → hedef. **Kurucu ilke:** hedef gerçekleşmesi elle girilmez, zincirden
akar; kullanıcıya çift veri girişi yaptıran her tasarım reddedilir.

- **CRM değildir:** müşteri iletişim geçmişi, aktivite/görev takibi, pazarlama yok.
- **Muhasebe programı değildir:** fatura, KDV, resmi defter yok; tutarlar KDV hariç yönetim rakamlarıdır.
- **Personalar:** Şirket Sahibi/GM (karne, hedefleri koyar) · Satış Sorumlusu (teklif hattı) ·
  Finans/Operasyon (gelir planı, tahsilat, gider) · Görüntüleyici (salt okunur).
- **v1 (MVP):** 5 ekran (Karne · Teklif Hattı · İş ve Gelir Planı · Giderler · Hedefler), zincirin tamamı,
  Excel'den içe aktarım (müşteri, açık teklif, gider — zorunlu), 4 rol, haftalık karne e-postası.
  Performans: kurum başına ≤10 kullanıcı, ≤2.000 teklif/yıl, karne < 2 sn. Mobilde yalnız karne
  ekranı responsive; giriş ekranları masaüstü.
- **v1 başarı ölçütü:** bir pilot şirket 4 hafta canlı kullanımda — tekliflerinin ≥%80'i sistemde; aylık
  kapanış ≤30 dk; GM karneyi haftada ≥2 kez açıyor; "hedefin neresindeyiz" Excel'siz cevaplanıyor.
- **Kapsam dışı (v1):** muhasebe entegrasyonu (Paraşüt/Logo — v2), çoklu para birimi (v3), teklif PDF
  üretimi (v2), bildirimler (v2), SSO (v2), API (v2), aktivite/görev takibi, projeksiyon/senaryo (v3),
  sektör şablonları (v3), tahakkuk esası, ay kilidi, abonelik/ödeme (`specs/backlog.md`).

## Ubiquitous language
<!-- One row per term. Same word = same meaning, everywhere: code, specs, conversation. -->

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| Kurum · `Organization` | Kiracı. Tek para birimi, mali yıl başlangıcı, saat dilimi (varsayılan `Europe/Istanbul`), gider kategorileri. | Tüm veri bir kuruma aittir. |
| Kullanıcı · `User` | Bir kurumun üyesi; rolü: sahip · satış · finans · görüntüleyici. | |
| Müşteri · `Customer` | Hafif kart: unvan, iletişim, etiketler. Teklif ve işlerin çapası. | CRM kaydı değil; iletişim geçmişi yok. |
| Teklif · `Quote` | `TKF-YYYY-NNN` kimlikli, sürümlü teklif. | İş değildir; kazanılınca İş'e dönüşür. |
| Revizyon · `QuoteRevision` | Teklifin bir sürümü (R0, R1, …): tutar, kapsam notu, tarih. Salt ekleme; son sürüm geçerlidir. | Ayrı teklif değildir. |
| İş (sözleşme) · `Job` | `İŞ-NNN` kimlikli sözleşme; kazanılan tekliften ya da doğrudan açılır. Durumlar: AKTİF → TAMAMLANDI \| İPTAL. | |
| Sözleşme tutarı | İşin toplam tutarı; teklifliyse son revizyonun tutarı. Süresiz aylık işte **aylık tutar**. | |
| Dağıtım şablonu · `AllocationTemplate` | Sözleşme tutarının aylara dağıtım kuralı: tek seferlik · N eşit taksit · aylık tekrarlı (bitişli/süresiz) · elle. | |
| Gelir planı satırı · `RevenueLine` | İşin bir döneme düşen planlı tutarı. Durumlar: BEKLİYOR → TAHSİL EDİLDİ; iş iptalinde İPTAL. | |
| Dönem · `Period` | Bir takvim ayı, `YYYY-MM`. | Tarih (`Date`) değildir. |
| Tahsilat · Collection | Bir satırın TAHSİL EDİLDİ işaretlenmesi (tarih + isteğe bağlı not). | Fatura değildir. |
| Geciken tahsilat · Overdue | Hesaplanan görünüm: BEKLİYOR + dönemi (kurum saat diliminde) bitmiş satır. | Bir durum **değildir**, saklanmaz. |
| Gider · `Expense` | Tarih, kategori (kurum tanımlı), tutar, açıklama, isteğe bağlı tekrar kuralı. | |
| Gider önerisi | Tekrarlı giderin o ay için ürettiği, onay bekleyen öneri. | Onaylanana kadar gider değildir. |
| Hedef · `Target` | Dönem (ay) × metrik × tutar, değişiklik tarihçeli. v1 metriği: tahsil edilen gelir. | |
| Gerçekleşme · Actual | Bir dönemde TAHSİL EDİLDİ satırların toplamı (nakit esası). | Elle girilmez. |
| Teklif hattı · Pipeline | Açık (kapanmamış) teklifler; durum ve yaş. | |
| Kazanma oranı · Win rate | Kazanılan / sonuçlanan teklifler; kayıp nedenleriyle birlikte raporlanır. | |
| Projeksiyon | İleriye dönük görünüm: planlı satırlar + tekrarlı giderler. Karne ileri 3 ayı gösterir. | Senaryo (v3) değildir. |
| Karne · Scorecard | Hesaplanan görünüm: hedef vs gerçekleşme, açık hat, gelir−gider, geciken tahsilat, projeksiyon. | Varlık değildir; tablosu tutulmaz. |
| Olay kaydı · `EventLog` | Salt ekleme kayıt: varlık, olay, aktör, zaman. | |

## Business rules
<!-- Numbered, testable statements. e.g. "BR-3: An order in status Delivered is immutable." -->
- **BR-1:** Hedef gerçekleşmesi elle girilmez; bir dönemin gerçekleşmesi o dönemde TAHSİL EDİLDİ işaretlenen
  satırların toplamıdır (v1 nakit esası; tahakkuk esası yok).
- **BR-2:** Teklif durumları TASLAK → GÖNDERİLDİ → (REVİZYONDA GÖNDERİLDİ) → KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ.
  KAZANILDI, KAYBEDİLDİ ve VAZGEÇİLDİ kapanış durumlarıdır; kapanan teklif yeniden açılmaz.
- **BR-3:** Revizyon aynı teklifin sürüm zinciridir (R0, R1, …); eski sürüm silinmez, değiştirilmez.
- **BR-4:** KAYBEDİLDİ için neden kodu zorunludur: fiyat · rakip · zamanlama · diğer.
- **BR-5:** KAZANILDI bir İş açar; sözleşme tutarı son revizyonun tutarıdır. Bir teklif en fazla bir İş açar.
- **BR-6:** Teklifsiz İş (doğrudan sözleşme) açılabilir.
- **BR-7:** AKTİF ve bitişi belli bir İşte İPTAL olmayan gelir planı satırlarının toplamı sözleşme tutarına
  eşittir — elle düzenlemede de; eşit değilse kayıt reddedilir. Süresiz aylık İşte her satır aylık tutara eşittir.
- **BR-8:** GECİKTİ bir durum değildir: BEKLİYOR satırın dönemi kurumun saat diliminde bitmişse satır
  gecikmiş görünür.
- **BR-9:** Çeyrek ve yıl hedefi ay hedeflerinin toplamıdır. Elle girilen çeyrek hedefi bu toplamdan farklıysa
  fark uyarıyla gösterilir.
- **BR-10:** Her hedef değişikliği tarihçeye yazılır: kim, ne zaman, eski değer.
- **BR-11:** Tekrarlı gider her ay öneri üretir; öneri tek tıkla onaylanınca gider olur. Tekrarlı giderler
  gelecek aylara projeksiyon üretir.
- **BR-12:** Tutarlar KDV hariç ve kurumun tek para birimindedir; giriş kuruşsuz varsayılan, gösterim bin ayraçlı.
- **BR-13:** Görüntüleyici hiçbir kaydı değiştiremez.
- **BR-14 (kısmi tahsilat):** Kısmi tahsilatta satır ikiye bölünür: tahsil edilen kısım TAHSİL EDİLDİ, kalan
  kısım aynı dönemde yeni bir BEKLİYOR satırıdır. Bölünme BR-7 toplamını değiştirmez.
- **BR-15 (iş iptali):** İş İPTAL edildiğinde BEKLİYOR satırları silinmez, İPTAL durumuna geçer; İPTAL satırlar
  hiçbir toplama (gerçekleşme, projeksiyon, geciken) girmez. TAHSİL EDİLDİ satırlar aynen kalır.
- **BR-16 (iş tamamlama):** İş yalnız elle ve yalnız tüm İPTAL olmayan satırları TAHSİL EDİLDİ ise TAMAMLANDI olur.
- **BR-17 (projeksiyon ufku):** Süresiz aylık İşin satırları bugünden itibaren 12 ay ileriye, kayarak üretilir;
  bitişli İşin satırları sözleşme sonuna kadar üretilir.
- **BR-18 (hedef metriği):** `Target` bir `metric` alanı taşır; v1'de tek değer: tahsil edilen gelir.
- **BR-19 (geçmiş ay):** Geçmiş aylar v1'de kilitlenmez; her düzeltme EventLog'a yazılır.
- **BR-20 (olay kaydı):** Teklif ve iş durum geçişleri, revizyonlar, tahsilat işaretleri ve hedef değişiklikleri
  EventLog'a yazılır.

## Key domain invariants
<!-- Things that must NEVER be violated, regardless of feature pressure. -->
- **Kiracı izolasyonu:** bir kurumun verisi başka bir kurumda hiçbir yoldan (ekran, API, e-posta, içe
  aktarım, log) görünmez.
- **Salt ekleme:** `QuoteRevision` ve `EventLog` kayıtları güncellenmez, silinmez.
- **Çift giriş yok:** gerçekleşme ve karne toplamları yalnız zincirden hesaplanır; aylık toplam tablosu
  tutulmaz, karne her istekte sorgudan üretilir.
- **Toplam eşitliği:** BR-7 kapsamındaki (AKTİF, bitişli) her İşte satır toplamı sözleşme tutarına eşittir.

## Sensitive areas
<!-- Where a mistake costs money, access or legal standing (e.g. payments, identity, personal
     data). A spec that touches one says so in Constraints (`Sensitive area: <name>`); there the
     clarify gate is asked in lite too, every gate stays the human's (no Approvals: auto),
     every fix round but a documents-only one is re-reviewed, and every criterion is proven red by one deliberate break
     (workflows/README.md, Modes). "None" is a valid answer. -->
Spec'ler bu adlarla anar: `Sensitive area: <ad>`.

| Ad | Kapsam | Neden |
|---|---|---|
| `auth` | Kimlik doğrulama (e-posta+parola, Google/Microsoft girişi, oturum, parola sıfırlama) ve rol yetkilendirmesi (BR-13). | Hata = yetkisiz erişim. |
| `tenant-isolation` | Her sorgunun, komutun, e-postanın ve içe aktarımın yalnız kendi kurumunun (`org_id`) verisini görmesi. | Kurumlar arası sızıntı ürünü bitirir. |
| `personal-data` | KVKK kapsamındaki kişisel veri: kullanıcı e-postaları, müşteri iletişim bilgileri, Excel'den aktarılan kişi verisi. | Yasal yaptırım. |

Tutar hesapları (karne, BR-7) ve Excel içe aktarımının kendisi hassas alan **değildir** (yönetim rakamları,
ödeme yok); tutar kriterleri yine de verify'da bilinçli bozmayla kanıtlanır (`prompts/verify.md`).
