# Mimari

**Modüler monolit.** Tek uygulama, tek veritabanı; içinde sınırları derleyici ve
veritabanı tarafından dayatılan modüller.

Kurulum modeli: **galeri başına ayrı kurulum + ayrı veritabanı** (white-label).
Kodda `TenantId` yoktur. Bir galerinin birden çok **şubesi** olabilir; şube kurulum
içindeki bir lokasyondur ve `BranchId` ile taşınır. Bu ikisi karıştırılmaz.

---

## 1. Modüller ve Sahiplik

Her modül: kendi PostgreSQL şeması, kendi `DbContext`'i, kendi migration zinciri,
kendi DB rolü. **"Sahip olduğu veri" = o veriyi yazma yetkisi yalnızca o modüldedir.**

Fiziksel yapı — modül başına iki proje:
- `Modules/X/X` — Domain + Application + Infrastructure + Endpoints. **Tamamı `internal`.**
- `Modules/X/X.Contracts` — tek public yüzey: DTO'lar, query/command arayüzleri,
  entegrasyon olayları. Başka bir modülün referans verebileceği **tek** proje budur.

### Ana veri modülleri (seyrek yazılır, çok okunur)

#### `Dealership` — Galeri Kimliği ve Şubeler
Galerinin kendisi ve fiziksel lokasyonları hakkındaki gerçeğin tek kaynağı.

Sahip olduğu:
- **Galeri profili** (tekil agregat): ticari unvan, logo, vergi/sicil bilgisi, sosyal hesaplar.
- **Şube** (1..N): görünen ad *(çevrilebilir)*, serbest metin adres *(çevrilebilir)*,
  koordinat, telefon (E.164), WhatsApp, e-posta, **saat dilimi**, çalışma saatleri,
  durum (aktif / geçici kapalı / kapatılmış), URL slug'ı, şube görselleri (`Media` referansı).

Sahip **olmadığı**: hangi aracın nerede olduğu (`VehicleCatalog`), hangi personelin
hangi şubede olduğu (`Identity`).

**Çalışma saatleri modeli** — ülkeye özgü sessiz hata kaynağı:
- Haftalık program: **gün → 0..N zaman aralığı.** Körfez'de çift mesai yaygındır
  (09:00–13:00 ve 16:00–21:00). Tek açılış/kapanış modeli yetmez.
- **Hafta sonu yapılandırmadan gelmez, programdan çıkar.** Kapalı gün = aralığı olmayan gün.
  Kuveyt'te Cuma–Cumartesi, Türkiye'de Pazar. Kodda hiçbir yerde sabit hafta sonu varsayımı yok.
- **Tarih aralıklı istisna**: Ramazan saatleri, bayram, geçici kapanış.
- Saat dilimi **şube bazında**. "Şu an açık mı?" sunucuda, `Dealership`'te, şubenin saat diliminde ve
  saat soyutlamasıyla hesaplanır; uç yalnız basar (`0027` D6).

**Coğrafi arama:** PostGIS yok. Koordinat `decimal` kolonlarda durur; "en yakın şube"
istemci tarafında hesaplanır. *Tetikleyici:* stok coğrafi olarak anlamlı biçimde yayılırsa.

#### `VehicleReference` — Araç Referans Verisi
Marka / model / kasa tipi / donanım paketi / motor-şanzıman sözlüğü.

Sahip olduğu: taksonomi ağacı (marka → model; kasa ve terimler), kanonik Latin ad +
locale başına görünen ad, eşanlamlılar, dış kaynaktan içe aktarma kayıtları.

Ayrı modül olmasının nedeni: üç tüketicisi var (`VehicleCatalog`, `Leads` takas formu,
vitrin filtreleri) ve yaşam döngüsü tamamen farklı — iş kuralı azdır; **panelden ve kurulum
verisiyle beslenir**. Marka ve modeli Yönetici panelden ekler, adlarını düzenler ve pasif
yapar (silinmez); kasa tipi ve terimler kurulum verisidir. *(spec `0021` D4, 2026-11-19.
Önceki metin: "iş kuralı yok, dışarıdan beslenir".)*

### Çekirdek modüller

#### `VehicleCatalog` — Araç Stoğu ve Vitrini
Bir aracın galeriye girişinden satışına kadarki durumu ve vitrine çıkış biçimi.

İçinde iki agregat: `Vehicle` (fiziksel araç ve nitelikleri) ve `Listing` (yayın hâli).
*Bölme tetikleyicisi:* araç **alım** süreci (alış fiyatı, masraf, kâr marjı, konsinye)
sisteme girdiği gün `Inventory` + `Listing` olarak ayrılır.

Sahip olduğu: araç kimliği (VIN/şase, plaka — **iç kullanım**), teknik nitelikler,
kilometre, `BranchId`, fiyat ve fiyat geçmişi, araç durumu / ekspertiz bilgisi,
yayın durumu (taslak / yayında / rezerve / satıldı / arşiv), vitrin sıralama ağırlığı,
medya varlık kimliklerinin **sıralı listesi**, vitrin okuma modeli (denormalize),
ve **`VehicleFormSettings`** (aşağıda).

Sahip **olmadığı**: görsel dosyalar, görüntülenme sayaçları, müşteri talepleri, şube bilgisi.

#### `Leads` — Talep Yönetimi
Ziyaretçi ilgisini yakalamak, danışmana yönlendirmek, sonuca kadar takip etmek.

Sahip olduğu: talep kaydı ve tipi (bilgi, geri arama, test sürüşü, takas, kredi görüşmesi,
fiyat teklifi), müşteri iletişim bilgisi, **talep anındaki araç anlık görüntüsü**
(model adı + fiyat kopyası), `BranchId`, `SubmittedLocale`, danışman ataması, durum akışı,
notlar, sonuç ve kayıp nedeni.

Sahip **olmadığı**: aracın güncel fiyatı; personelin kim olduğu (yalnızca `StaffId`).

### Destek modülleri

| Modül | Sorumluluk ve sahip olduğu veri |
|---|---|
| `Identity` | Personel hesabı, roller (Yönetici / Satış Danışmanı / İçerik Editörü), oturum & refresh token, davet akışı, `PreferredLocale`, opsiyonel `BranchId`. |
| `Media` | Varlık kaydı, orijinal + türevler, işleme durumu, filigran/EXIF politikası, locale başına `alt` metni, depolama yolu. **Medya sahipsizdir** — "hangi araca ait" bilgisi `VehicleCatalog`'dadır. |
| `Content` | Statik sayfalar, SSS, blog, ana sayfa kampanya alanları ve öne çıkan araç **slotu**. Locale başına yayın durumu ve slug. |
| `Notifications` | Şablonlar (anahtar × locale), gönderim kuyruğu ve geçmişi, kanal sağlayıcıları, tekrar deneme, **iletişim izni & abonelikten çıkma**. Sistemden dışarı giden her mesajın tek kapısı. |
| `Audit` | Kim, ne zaman, neyi değiştirdi. Entegrasyon olaylarına jenerik abone. **Çevrilmez** — kod saklar, gösterim uçta çevrilir. |
| `Engagement` | Araç görüntülenme, telefon/WhatsApp tıklama, favori. Yüksek frekanslı, kayba toleranslı. Pazarlama analitiği 3rd party. |

### Modül olmayan: `BuildingBlocks`
Paylaşılan çekirdek — **bilinçli olarak fakir**: `Result<T>`, `Error`, `Entity`,
`AggregateRoot`, `IIntegrationEvent`, outbox altyapısı, saat soyutlaması, sayfalama,
ve değer tipleri: `Money`, `Locale`, `LocalizedText`, `PhoneNumber`, `Vin`, `Plaka`.

**İş kuralı, domain tipi, modüle özgü enum veya entity buraya konmaz.**
Burası büyümeye başladıysa modül sınırları yanlış çizilmiştir.

### Bağımlılık haritası

```
BuildingBlocks   ← herkes (yalnızca primitive)

ANA VERİ
  Dealership          ◄──── VehicleCatalog, Identity, Notifications
  VehicleReference    ◄──── VehicleCatalog, Leads, Notifications

ÇEKİRDEK
  VehicleCatalog  ──►  Dealership, VehicleReference, Media
  Leads           ──►  VehicleCatalog, VehicleReference, Content, Identity

SENKRON OKUNAN DESTEK
  Content             ◄──── Leads   (yalnız OKUMA, tek atlama — 0019)

YAPRAK (hiçbir modül onlara senkron bağımlı değil)
  Notifications · Audit · Engagement
  Notifications   ──►  Leads, Dealership, VehicleCatalog, VehicleReference, Identity   (yalnız OKUMA, tek atlama)
```

`Content` **2026-11-19'da yapraktan çıktı** (spec `0019` / D8, Takım Yöneticisi (ajan)
kararı): talep kaydedilirken `Leads`, talebin dilinde o an yayındaki KVKK aydınlatma metni
sürümünü `Content.Contracts`'tan okur. § 2.A'nın üç koşulu sağlanır — salt okuma, aynı
istek, tek atlama: sürüm okumasını gerçekleyen dosya başka bir modülün sözleşmesine
uzanmaz (0019/AC-46). Döngü yok: `Content` `Leads`'e bağlı değil. Aynı düzeltmede iki
sapma da kapandı (D27): `Leads` `Dealership.Contracts`'a hiç referans vermiyordu ve
`Dealership`'in gelen listesinde `Notifications` eksikti. Harita artık `.csproj`
referanslarına karşı bir mimari testle korunur (0019/AC-55).

`Notifications` yaprak olmaya devam eder: ok **ondan dışarı** çıkar, ona doğru gelmez.
Okuduğu yüzeylerin hiçbiri kendisi başka bir modüle uzanmaz — zincir tek atlamadır ve
bunu bir mimari test koruyor (0009/AC-31, `0018`/AC-83). `0009`'un üç yüzeyine (`Leads`
talep bildirimi, `Dealership` şube iletişimi, `VehicleCatalog` ilan adresi) `0018` ile
üçü eklendi: `VehicleCatalog` **ilan özeti** (`IListingSummaryQueries` — model **kimliği**
döner, adı değil), `VehicleReference` **model adı** (`IVehicleModelQueries`) ve `Dealership`
**galerinin görünen adı** (`IGalleryDisplayNameQueries`). Model adını `VehicleCatalog`'un
çözmesi üç modüllü bir zincir kurardı (`Notifications`, `VehicleCatalog`, `VehicleReference` — Yasak 13); ad
bu yüzden `Notifications`'ın kendi tek atlamasıyla okunur (`0018` D11). Zincir testi
tüketilen arayüzleri artık koddan türetiyor — sabit bir ad listesi yeni yüzeyi görmüyordu. Gönderilecek mesajın kişisel verisi olayın
gövdesinden değil kaynaktan okunur: olay gövdesinde taşınan kişisel veri, silinme
talebinden sonra outbox'ta yaşamaya devam ederdi.

Olay akışı (outbox, tek yön):

```
VehicleCatalog → VehiclePublished / VehicleUnpublished / VehicleReserved /
                 VehicleReturnedToShowcase / VehicleSold / VehicleSaleReverted /
                 VehicleArchived / VehiclePriceChanged / VehicleRelocated
                   → Engagement, Audit, Content(slot geçersizleme),
                     Notifications (yalnız VehiclePublished — bülten adayı, 0018 D4)
Dealership     → BranchOpened / BranchDetailsChanged / BranchDeactivated
                   → VehicleCatalog, Audit
Media          → MediaAssetReady / MediaAssetFailed        → VehicleCatalog
Leads          → LeadCaptured / Assigned / StatusChanged   → Notifications, Audit
Identity       → StaffDeactivated                          → Leads (açık talepleri yeniden ata), Audit
```

Döngü yok. İki atlamalı senkron zincir yok.

`VehicleCatalog`'un satırı **2026-10-11'de düzeltildi** (spec `0012b` / D11, Takım
Yöneticisi onayı). Üç şey değişti ve üçü de ölçümle bulundu: (1) altı addan beşi `Vehicle`
öneki **yazılmadan** sayılıyordu, oysa § 2.B'nin örneği `VehiclePriceChanged` diyor — önek
kararsızdı ve "adlar buradakiyle birebir aynı" diyen bir DoD maddesi doğrulanamazdı;
(2) `VehicleCatalog`'un agregatı `ReturnedToShowcase` ve `Archived` domain olaylarını
**zaten yayıyordu** ve ikisinin burada adı yoktu — listeye eklendi; (3) sekizinin de
yayıncısı `0012b`'dir. `VehiclePriceChanged` ve `VehicleRelocated`'ın tetikleyicisi araç
**düzenleme** komutudur: ikisi de bugün değişiyor ve **A7** duyuruyu istiyor.

`VehicleSaleReverted` **2026-11-18'de eklendi** (spec `0023` / D8, D17, Takım Yöneticisi
(ajan) kararı). Yanlışlıkla satıldı işaretlenen ilanın satışını Yönetici geri aldığında
yayılır. Gövde diğerlerinin beş alanına ek olarak **dönülen durumu** (`Published` ·
`Reserved` · `Draft`) taşır — D30'un "durumu tip söyler" kuralından bilinçli ayrılık, çünkü
tek olayın üç sonucu var ve tip onları ayıramaz. Gerekçe ve geri alan personel gövdede
**yoktur** (kişisel veri; `VehicleCatalog`'un kendi kaydında durur). *Neden:* bugün
`VehicleSold`'u dinleyen yok, ama satışları sayacak bir tüketici geri almayı görmezse yanlış
sayar.

---

## 2. Modüller Arası İletişim

### A. Senkron doğrudan çağrı
`X.Contracts` arayüzü üzerinden, DI ile. **Üç koşulun hepsi** sağlanmalı:
1. Salt okuma (query) veya çağıranın işlemi için zorunlu bir doğrulama,
2. Sonuç aynı HTTP isteği içinde gerekiyor,
3. **Tek atlama.** `A → B → C` yasaktır.

**Koşul 2'nin istisnası — zamanlı iş ve kuyruk** (`0018` D20). Arka plan servisinin
okuması bir HTTP isteğine bağlı değildir ama aynı gerekçeyle meşrudur: sonuç o turun
kendisinde gerekiyor ve değişken veri kaynaktan okunur (gönderim anındaki fiyat, durum,
ad). Emsal `0009`'un `NotificationDispatcher`'ı (kuyruğu işlerken talep, şube ve ilan
adresi okuması); `0018`'in haftalık dönem işleyicisi ve bülten dağıtımı aynı istisnadan
yararlanır. Koşul 1 ve 3 aynen geçerlidir: salt okuma, tek atlama.

Örnekler: `Leads → VehicleCatalog` (araç var ve yayında mı, özet al),
`VehicleCatalog → Media` (görseller hazır mı, URL çöz),
`VehicleCatalog → VehicleReference` (marka/model/donanım geçerli mi),
`Identity → Dealership` (şube kimliği geçerli mi).

### B. Entegrasyon olayı
Yayıncı abonelerini bilmez. **Zorunlu olduğu durumlar:** yazma bitti ve başka modül(ler)
tepki vermeli; nihai tutarlılık kabul edilebilir; tüketici sayısı birden fazla olabilir;
tüketicinin başarısızlığı yayıncının işlemini iptal etmemeli.

**Domain event ≠ Integration event** — pazarlığa kapalı ayrım:
- **Domain event:** modülün *içinde* kalır, aynı transaction'da işlenir, iç tip taşıyabilir.
- **Integration event:** `X.Contracts` içinde `record`, geçmiş zaman adı (`VehiclePriceChanged`),
  **yalnızca primitive ve kendi DTO'ları**, sürüm uyumluluğu gözetilir.
  Modül sınırını yalnızca bu geçer.

### C. Teslimat — tek mekanizma: outbox
Yayıncı, olayı kendi şemasındaki `outbox` tablosuna **iş verisiyle aynı transaction'da**
yazar. Arka plan dağıtıcısı iletir.
- Garanti **en az bir kez** → her handler **idempotent** olmak zorundadır (olay kimliğine
  göre yinelenen işleme koruması).
- **Sıra garantisi yoktur.** Handler'lar sıraya bağımlı yazılmaz.
- V1'de broker yok; aynı süreç, veritabanı outbox'ı. Broker'a geçiş tek bir dağıtıcı sınıfını
  değiştirir.

### D. Transaction kuralı
> **Bir istek = bir modülde bir transaction.**

Bir HTTP isteği birden fazla modülün yazmasını kapsayamaz. İki modül de yazmalıysa:
biri yazar, olay yayar, diğeri tepki verir. Telafi gerekiyorsa telafi olayı yazılır.

### E. Anlık görüntü (snapshot) kuralı
Modül B, A'nın verisine bir **karar anında** ihtiyaç duyuyorsa ve bu veri sonradan da
o hâliyle anlamlıysa — **kopyala, sürekli sorma.**
Örnek: talep oluşurken araç 1.250.000 idi; araç sonra 1.180.000'e düşse bile talebin
"1.250.000'lik araç için geldi" bilgisi korunur. Bu veri tekrarı değil, **ayrı bir gerçeğin
kaydıdır.**

### F. Host (API) katmanının rolü
Modül kaydı, yapılandırma, kimlik doğrulama, hata haritalama, CORS, loglama.
Endpoint'ler modülün kendi içinde tanımlanır; host toplar.

**Kompozisyon istisnası:** birden fazla modülden okuyan ekranlar (ana sayfa, iletişim
sayfası) için host katmanında ince bir BFF endpoint'i yazılabilir — ancak yalnızca public
contract'ları **çağırıp birleştirebilir**; kendi iş kuralını yazamaz, veritabanına dokunamaz.

### G. Döngü tuzağı — referans çözüm
"Şube kapatılırken içinde araç varsa engelle" kuralı `Dealership → VehicleCatalog`
bağımlılığı doğurur ve döngü yaratır. Çözüm iki katmanlı:
1. **Host/admin seviyesinde ön kontrol** (UX): kapatma ekranı Catalog'un public query'siyle
   "bu şubede 14 araç var" uyarısını gösterir. Bu kompozisyondur, bağımlılık değil.
2. **`Dealership` `BranchDeactivated` yayar**; `VehicleCatalog` dinler ve o şubedeki araçları
   yayından kaldırıp "lokasyon ataması bekliyor" durumuna alır. Güvenlik ağı.

`Dealership` asla başka modüle senkron çağrı yapmaz.

---

## 3. Çok Dillilik — Kesişen Kısıt

Diller: **TR / AR / EN.** Varsayılan ve fallback dil kurulum yapılandırmasından gelir.

### Sahiplik kuralı
> **Çeviri, içeriğin sahibi olan modülde durur. Merkezi çeviri modülü veya merkezi
> `translations` tablosu yoktur.**

Her modül çevirilerini kendi şemasında, agregatının parçası olarak taşır
(EF Core *owned collection*): `catalog.vehicle_translations`, `content.page_translations`,
`reference.model_translations`.

Ayrı bir `Localization` **modülü yoktur**: etkin locale listesi dağıtım yapılandırmasıdır,
arayüz metinleri frontend deposundadır, kayıt çevirileri sahibindedir — geriye modülü hak
edecek veri kalmaz. *Yeniden değerlendirme tetikleyicisi:* galeri, dağıtım yapmadan arayüz
metinlerini kendi düzenlemek isterse.

### Katmanlar

| Katman | Sahibi | Saklama | Fallback |
|---|---|---|---|
| Arayüz metinleri | **frontend deposu** | `locales/{tr,ar,en}.json` (vitrin) + `locales/panel/{tr,ar,en}.json` (panel, ADR `0013`) | Varsayılan dil; CI'da eksik anahtar testi |
| Referans veri (marka, model, kasa, yakıt…) | `VehicleReference` | Locale başına satır + kanonik Latin ad | Çeviri **opsiyoneldir**; locale'de görünen ad yoksa kanonik Latin ada düşülür, ham anahtar gösterilmez (`0021` D24 — belge koddan geride kalmıştı) |
| Araç serbest metni | `VehicleCatalog` | Locale başına satır | **Sessiz fallback** |
| CMS içeriği | `Content` | Locale başına satır + **locale başına yayın durumu** | Yayınlanmamışsa o dilde menüden düşer |
| Bildirim şablonları | `Notifications` | (anahtar, locale) | Varsayılan dil + log uyarısı |
| Enum / durum adları | — | **Saklanmaz** | Kod saklanır, uçta çevrilir |
| Doğrulama / hata mesajları | — | **Saklanmaz** | API `errorCode` + parametre döner |

Yan etki: araç detay sayfasının ~%80'i referans veriden geldiği için galeri tek kelime
Arapça yazmasa bile sayfa Arapça görünür; yalnızca serbest metin fallback'e düşer.

### Locale çözümleme — üç ayrı kavram
1. **Ziyaretçi locale'i** — URL yol öneki: `/tr/…`, `/ar/…`, `/en/…`.
   Öneksiz `/` → varsayılan locale'e 301. Geçersiz önek → 404.
   **`Accept-Language`'a göre otomatik yönlendirme yapılmaz** (Google en-US ile tarar;
   yönlendirme Arapça sayfaların indekslenmemesine yol açar). İlk ziyarette kapatılabilir
   öneri çubuğu gösterilir.
2. **Personel locale'i** — `Identity`'de saklanır, ziyaretçi locale'inden bağımsız.
3. **Alıcı locale'i** — `Leads.SubmittedLocale`. Müşteriye giden e-posta bu dille,
   danışmana giden bildirim danışmanın diliyle gider.

### Para birimi
- **Kurulum başına tek para birimi**, `appsettings` içinde **değiştirilemez** dağıtım
  yapılandırması. Admin panelinden düzenlenemez.
- `Money` = tutar + ISO 4217 kodu + **minor unit üssü**.
- **KWD üç ondalıklıdır** (BHD, JOD, OMR de). `decimal(18,2)` ile saklamak Kuveyt'te
  sessiz veri kaybıdır. Şema `decimal(19,4)`.
- Arapça'da **Latin rakam varsayılan**, yapılandırılabilir.
- "Fiyat sorunuz" ayrı bir değerdir, `0` değil.

### Arama, sıralama, normalizasyon
- **Türkçe `i/İ/ı/I` tuzağı**: `lower()` / `ILIKE` Türkçe collation altında yanlış sonuç verir.
- **Arapça normalizasyon**: hemze varyantları (أ إ آ → ا), ta marbuta (ة → ه),
  elif maksura (ى → ي), hareke ve tatwil temizliği.
- **Kural:** her aranabilir metin için **yazma anında üretilen normalize arama kolonu**
  + locale'e uygun FTS konfigürasyonu (`turkish` / `arabic` / `english`) + `unaccent`.
  Sorgu da aynı normalizasyondan geçer.
- **Sıralama** locale collation'ı ile (`COLLATE "ar-KW-x-icu"`, `"tr-TR-x-icu"`).
- **Slug:** araç URL'i her dilde **aynı Latin slug** (`/ar/cars/toyota-camry-2022-a1b2c3`).
  CMS sayfalarında locale başına düzenlenebilir Latin slug.

### RTL
- Yön locale'in özelliğidir; `<html dir>` ve `lang` sunucudan basılır.
- CSS'te fiziksel yön özellikleri yasak → logical properties. Detay: `docs/frontend.md`.
- Arapça'da **altı çoğul biçimi** vardır; ICU MessageFormat zorunludur.

### SEO
- Her sayfa etkin her locale için `hreflang` + `x-default` yayar. Diller birbirinin
  kanoniği değildir; kanonik URL her zaman kendi locale'inin URL'idir. İçerik sayfası yalnız
  yayında olduğu dillerin alternatifini taşır (`0004` D10).
- Locale başına sitemap ve bir sitemap dizini; **istek anında**, vitrinin o anki hâlinden
  üretilir. Olaylarla beslenen bir depo yoktur: kaldırma olaylarının tüketicisi yoktu ve
  olayla beslenen depo ilk açılışta geçmişi alamazdı (`0004` D3, D4).
- JSON-LD locale'e göre üretilir: araç sayfalarında `Car` + `Offer` (kapalı alan listesi,
  `0004` D14), ana sayfada galeri düzeyinde `AutoDealer` ve vitrinde görünen şubeleri
  (`0004` D1, D15). Şube sayfası yok; `openingHoursSpecification`, `geo`, `sameAs`, `logo`
  ayrı kartlarda (`0004` X3, X4, X9).
- **Tam SSR yok.** Host `index.html`'i servis ederken rota bazlı `<title>`, meta,
  Open Graph ve JSON-LD enjekte eder.

---

## 4. Yapılandırılabilir Araç Alanları

Ekspertiz modeli **Türkiye modelidir**; alanları galeri kendi açıp kapatır.
Ayar `VehicleCatalog` içinde tekil bir agregattır (`VehicleFormSettings`) — başka modüle
konmaz, çünkü `Vehicle`'ın doğrulamasını belirler. Yazma yetkisi yalnızca **Yönetici**.

### Üç grup alan
**Çekirdek — kapatılamaz:** marka, model, yıl, kasa tipi, donanım paketi, kilometre,
yakıt, vites, çekiş, renk, fiyat, **şube**, en az bir görsel, yayın durumu.

**Her zaman gizli — toggle değil:** şase/VIN, plaka, iç notlar. Public API yanıtında
hiç bulunmazlar.

**Opsiyonel — açılıp kapanabilir:**
tramer/hasar kayıt tutarı · boyalı–değişen parça haritası (13 parça) · ağır hasar kayıtlı ·
değişen parça sayısı · ekspertiz raporu dosyası · garanti durumu · yetkili servis bakım
geçmişi · muayene geçerlilik tarihi · kimden (galeriden/sahibinden) · takasa uygun ·
araç durumu (ikinci el/sıfır/klasik) · motor hacmi & gücü · plaka & menşe durumu
(Türk plakalı / yabancı plakalı / ithal / GCC spec) · donanım işaret listesi · video & 360° tur.

### Alan başına iki eksen
| Eksen | Değerler |
|---|---|
| **Form durumu** | Kapalı · Opsiyonel · Zorunlu |
| **Public görünürlük** | Gizli · Görünür |

İkinci eksen gereklidir: galeri bir bilgiyi kayıt altına alıp vitrinde göstermek
istemeyebilir. Tek eksenli toggle bu ihtiyacı karşılamaz ve galeriye alanı tamamen
kapattırır — veri kaybı doğurur.

**Filtre üçüncü eksen değildir, türetilir:** bir alan filtrede görünür ⇔ açık **ve** public
**ve** doğası gereği filtrelenebilir.

### Dört kural
1. **Kapatmak silmek değildir.** Saklı veri olduğu gibi kalır; alan geri açıldığında geri
   görünür. Veri silme yalnızca ayrı ve iki aşamalı onaylı bir eylemle olur.
2. **Geriye dönük doğrulama yapılmaz.** Bir alan "zorunlu" yapıldığında o alanı boş olan
   mevcut araçlar geçersiz sayılmaz ve düzenlemeye kapanmaz — "eksik bilgi" işaretlenir.
   Zorunluluk yalnızca o andan sonraki kayıt ve düzenlemelere uygulanır.
3. **Toggle okuma modelini yeniden kurdurmaz.** Vitrin okuma modeli tüm alanları taşır;
   ne gösterileceği render anında ayarlardan belirlenir. *`0030` D8 ile uygulanır:* okuma
   modeli taşınabilir her opsiyonel değeri süzmeden taşır (`UnfilteredOptionalValues`,
   `UnfilteredPaintChangeMap`); detay sorgusu her istekte ayar tablosunu bir kez okur ve yalnız
   açık + görünür alanları yanıta koyar. Bu adları yalnız izinli yerler okur (`Architecture.Tests`,
   `OkumaModeliKapisiTests`).
4. **Bu bir özel alan tasarlayıcısı değildir.** Alan listesi kodda tanımlı, sabit ve
   versiyonludur; kullanıcı **yeni alan tanımlayamaz**. Bu sınır kalıcıdır — kullanıcı
   tanımlı alan, dinamik şema + dinamik doğrulama + dinamik çeviri + dinamik filtre demektir.
   Doğrudan sonucu: alan etiketleri sabit anahtar olduğu için TR/AR/EN çevirileri hazır gelir.

### API
- `GET /api/catalog/field-settings` → açık/public/filtrelenebilir haritası, `Cache-Control: no-store`,
  ETag yok (`0030` D9): ayar değişikliği bir sonraki istekte görünür. İlan detayı da `no-store`.
  Frontend formu ve filtre çubuğunu buradan kurar.
- `GET /api/admin/catalog/field-settings` ve `PUT /api/admin/catalog/field-settings/{fieldKey}`
  (yalnız Yönetici) → alan başına form durumu (`closed|optional|required`) ve görünürlük
  (`hidden|visible`), satır başına sürüm (`409 concurrency.lost`). Yalnız kod defterindeki
  opsiyonel alanlar; filtrelenebilirlik yazılmaz, türetilir (`0030` D1–D7).
- Araç yanıtının **şekli sabittir**; kapalı veya gizli alanlar yanıtta bulunmaz (null da gelmez).
  Gizleme Catalog'un query tarafında uygulanır, sunum katmanında değil.
- Olay yayılmaz (`0030` D10): abonesi yok — `Audit` modülü yok, önbellek yok (`no-store`),
  JSON-LD opsiyonel alan taşımıyor. Gerçek değişiklik tek bir `Information` günlük kaydı yazar
  (`fieldKey`, eski ve yeni değerler, `staffId`).

---

## 5. YASAK LİSTESİ

Bunlar tercih değil, kuraldır. İhlal PR'ı reddeder.

### Veri erişimi
1. Başka modülün şemasındaki tabloya SQL/EF ile erişmek — **okuma dahil**.
2. Modüller arası foreign key kısıtı. Başka modülün kimliği kısıtsız `Guid` olarak tutulur.
3. Ortak `DbContext`, ortak migration zinciri, başka modülün migration'ını çalıştırmak.
4. Başka modülün blob/dosya depolama yoluna doğrudan erişmek.
5. İki modülün tablolarını birleştiren view veya stored procedure.

### Tipler ve kod
6. Başka modülün `internal` tipine erişmek. `InternalsVisibleTo` yalnızca o modülün kendi
   test projesine verilir.
7. Başka modülün `X` projesine referans vermek. **Tek izinli referans: `X.Contracts`.**
8. Entity, agregat, EF navigation property veya `DbContext`'in modül sınırını geçmesi.
9. Başka modülün `enum`'unu kullanmak. Gerekiyorsa kendi enum'unu tanımlar ve eşler.
10. "Tekrarı önlemek için" ortak DTO/entity çıkarmak. **Sınır boyunca tekrar bilinçlidir.**
11. `BuildingBlocks`'a iş kuralı, domain tipi, modüle özgü enum veya entity koymak.

### Çağrı ve akış
12. Çift yönlü bağımlılık (`A → B` ve `B → A`).
13. Zincirleme senkron çağrı (`A → B → C`).
14. Uygulamanın kendi HTTP endpoint'ini `HttpClient` ile çağırması.
15. Modül sınırını aşan transaction (`TransactionScope`, iki `SaveChanges` tek transaction).
16. Bir modülün başka modülün outbox/inbox tablosuna yazması.
17. `Notifications` dışından doğrudan e-posta/SMS/WhatsApp göndermek. İstisna yok.
18. Yayıncının abone listesini bilmesi (`if (module == "X")` tarzı dallanma).
19. Başka modülün DI kaydına veya servis implementasyonuna (arayüz değil) erişmek.
20. İş mantığının host/endpoint katmanında yaşaması.

### Çok dillilik ve biçimlendirme
21. Merkezi `translations` tablosu veya çevirileri tek modülde toplamak.
22. Veritabanında çevrilmiş enum/durum adı saklamak — kod saklanır, uçta çevrilir.
23. API'nin son kullanıcıya gösterilecek çevrilmiş hata/doğrulama metni dönmesi.
    (İstisna: modülün sahibi olduğu içerik, örn. blog gövdesi.)
24. Kullanıcıya görünen metni bileşene gömmek (hardcoded string).
25. CSS'te fiziksel yön özellikleri (`left`, `right`, `margin-left`, `text-align: left`).
26. Parayı `decimal(_,2)` ile saklamak veya `Money` yerine çıplak `decimal` taşımak.
27. Ham metin kolonu üzerinde `ILIKE`/`lower()` ile arama.
28. `Accept-Language`'a göre otomatik yönlendirme.
29. Locale önekini opsiyonel bırakmak veya geçersiz öneki kabul etmek.
30. `DateTime.Now` / sunucu yerel saati — UTC + saat soyutlaması.
31. Dize birleştirmeyle cümle kurmak (`"Toplam " + n + " araç"`). ICU mesaj formatı zorunlu.

### Galeri, şube, lokasyon
32. `Dealership`'in başka modüle senkron çağrı yapması.
33. Şube adı/adres/telefonunu başka modülde **gerçek kaynak gibi** saklamak. Vitrin okuma
    modelinde denormalizasyon serbesttir — yalnızca `Dealership` olaylarından beslenerek,
    ve o kopya düzenlenemez.
34. Kodda hafta sonu günü, çalışma günü sayısı veya tek açılış/kapanış saati varsaymak.
35. Sunucu saat dilimiyle "açık/kapalı" hesaplamak.
36. `TenantId` benzeri kiracı alanı eklemek.
37. Şubeyi opsiyonel bırakmak. "Şubesiz araç" durumu modelde yoktur.

### Alan yapılandırması
38. Kapalı bir alanın verisini silmek veya kapatmayı veri silmeyle birleştirmek.
39. Ayar değişikliğini mevcut kayıtlara geriye dönük doğrulama olarak uygulamak.
40. Kullanıcı tanımlı alan, dinamik şema veya form oluşturucu.
41. Gizli/kapalı alanı public yanıta koyup gizlemeyi frontend'e bırakmak.
42. Çekirdek alanları toggle edilebilir yapmak.
43. Alan etiketini kullanıcıdan almak.

### Sınır dayatması — zorunlu
- Modül başına **ayrı assembly**. Derleyici zorlamıyorsa kural değil temennidir.
- xUnit içinde **mimari testler** (NetArchTest/ArchUnitNET): yasak referansları CI'da kırar.
  **İlk gün yazılır, son gün değil.**
- CI kontrolü: modül X'in migration'ı yalnızca `x` şemasına dokunabilir.
- `X.Contracts` dışında hiçbir şey `public` değildir; varsayılan erişim `internal`.
- Şema başına ayrı PostgreSQL rolü — sınır veritabanı seviyesinde de dayatılır.

---

## 6. V1 Kapsam Dışı — Bilinçli Kararlar

Her satır bir karardır, bir eksiklik değil. Tetikleyicisi olan kararlarda tetikleyici yazılıdır.

| Karar | Gerekçe / tetikleyici |
|---|---|
| Mikroservis, message broker, ayrı okuma veritabanı | Tek galeri, tek ekip. Outbox soyutlaması geçişi ucuz tutar. |
| Ayrı `Discovery` (arama) modülü | Birkaç yüz araçta PostgreSQL FTS yeterli. *Tetikleyici:* EF ile karşılanamayan arama kalitesi / Elasticsearch. |
| Elasticsearch | Aynı gerekçe. |
| Public üyelik / hesap sistemi | Favoriler `localStorage`'da. Üyelik KVKK yükü getirir, V1'de değer üretmez. |
| Online ödeme, kapora, sanal POS | Gerçek para akışı; PCI ve muhasebe yükü. |
| Alıcı–satıcı mesajlaşma / canlı sohbet | Telefon + WhatsApp derin bağlantısı, galerinin gerçek çalışma biçimi. |
| Banka / kredi entegrasyonu | V1: istemci tarafı taksit hesaplayıcı; kredi ilgisi `Leads`'e düşer. |
| İlan besleme (sahibinden/arabam XML) | V1.1'de `CatalogSyndication` olarak, olay abonesi modül. Catalog sınırı buna hazır. |
| ERP / muhasebe / fatura / alış maliyeti & kâr takibi | Ayrı domain. Girerse `VehicleCatalog` ikiye ayrılır. |
| Çok kiracılı tek kurulum | Galeri başına ayrı kurulum kararıyla kapandı. *Tetikleyici:* 15–20 galeri. |
| Çok para birimli fiyatlandırma | Kur yönetimi ayrı domain. Kurulum başına tek para birimi. |
| Hicri takvim gösterimi | Körfez'de ticari işlemler Miladi takvimle yürür. Gerekirse uçta biçimlendirme kararı. |
| Makine çevirisi ("Arapçaya çevir" butonu) | V1: elle çeviri + "eksik çeviri" panosu. |
| Çeviri onay iş akışı | 2–3 kişilik ekipte sürtünme üretir. Locale başına yayın durumu yeterli. |
| Şube bazlı yetkilendirme / kayıt seviyesi izin | Basit rol modelini izin motoruna dönüştürür. *Tetikleyici:* "X şubesi danışmanı Y stoğunu düzenleyemesin". |
| PostGIS, mesafeye göre sıralama | Şube sayısı tek haneli; istemci tarafı hesap yeterli. |
| Şubeler arası transfer onay akışı | V1'de transfer tek adımlı alan güncellemesi (`VehicleRelocated`). |
| Şube bazlı fiyatlandırma | Fiyat araca aittir, şubeye değil. |
| Şube bazında farklı alan ayarları | Ayar kurulum genelidir. |
| **Kullanıcı tanımlı özel alanlar / form tasarlayıcı** | Kalıcı sınır. Bkz. § 4. |
| Toplu alan doldurma sihirbazı | V1: "eksik bilgi" rozeti + filtreli liste. |
| Alan ayarı sürüm geçmişi / geri alma | `Audit` kaydı yeterli. |
| Mobil uygulama, push bildirim | Mobil-öncelikli responsive web. |
| A/B testi, öneri motoru, analitik panosu | Üçüncü parti analitik (Plausible/GA). |
| Tam SSR | Sunucu tarafı meta/JSON-LD enjeksiyonu SEO değerinin çoğunu Node runtime'sız verir. |

### V1'de bilinçli olarak VAR olanlar
Araç ekspertiz/tramer detayı · KVKK aydınlatma + iletişim izni kaydı · medya filigranı ·
fiyat geçmişi · talep–danışman ataması · çok dil (TR/AR/EN) + tam RTL · çok şube ·
yapılandırılabilir alanlar.

Bunlar "sonra ekleriz" denildiğinde sonradan eklenmesi en pahalı olan şeylerdir.

---

## 7. Karar Defteri

Bu tablo kararın **ne olduğunu** söyler. Kararın **neden** öyle olduğu, hangi
alternatiflerin neden elendiği ve hangi bedelin bilerek ödendiği `docs/decisions/`
altındaki ADR'lerdedir.

| Konu | Karar |
|---|---|
| Kurulum modeli | Galeri başına ayrı kurulum + ayrı DB (white-label) |
| Şube | Kurulum içinde 1..N; araç bir şubede durur |
| Diller | TR / AR / EN; varsayılan yapılandırmadan |
| Vitrin adresleri | `/{locale}/` ana sayfa · `/{locale}/cars` araç listesi · `/{locale}/cars/{slug}` ilan · `/{locale}/favorites` favoriler · `/{locale}/compare?listing=…` karşılaştırma (iki ad çevrilmez; belge `noindex`, kanoniksiz, `no-referrer`, sitemap dışı — `frontend-003` D1–D3) · `/{locale}/contact` iletişim sayfası (çevrilmez, ayrılmış ad; indekslenir, sitemap'te — `0028` D2, D12); eski liste adresi (`/{locale}/?bodyType…`) `301` ile listeye gider (`0014` D9, D21) |
| Vitrin liste parametreleri | `bodyType` · `fuel` · `transmission` (tekrarlı slug) · `yearMin`/`yearMax` · `mileageMin`/`mileageMax` · `priceMin`/`priceMax` (ana birimde tam sayı, dahil sınır) · `sort`; varsayılan sıralama ve `page=1` yazılmaz; geçersiz aralık ve `sort`'u uç düzeltir, tanınmayan slug adreste kalır (`0015` C12, D18) |
| Etkin diller (uç) | Sunucu `<meta name="enabled-locales">` olarak basar; uç dil listesini koddan değil buradan türetir (`0014` D22) |
| Para birimi | Kurulum başına tek, sabit, `decimal(19,4)` |
| `VehicleCatalog` | Tek modül, içinde `Vehicle` + `Listing` agregatları |
| `Discovery` | Ayrı modül yok |
| `Engagement` | İnce modül olarak var |
| `Localization` | Modül yok |
| Olay dağıtımı | Tek mekanizma: outbox, en-az-bir-kez, idempotent |
| Outbox yazıcısı | Modül başına **konkret** `OutboxWriter<TDbContext>`; paylaşılan soyutlama yok (silindi, #52) |
| `VehicleCatalog` olayları | Sekiz entegrasyon olayı, hepsi `Vehicle*` önekli; yayıncısı `0012b` |
| İlan adresi (slug) | Yazma modelinde; **ilk yayına alma** anında bir kez üretilir, bir daha değişmez |
| Toplu eylem sonucu | `200` + ilan başına sonuç listesi; kısmi başarı dördüncü ekran durumudur |
| Toplu eylemde okuma bütçesi | **Aynı yanıtı veren** okumalar ve **küme hâlinde sorulabilen** kapak adresleri istek başına bir kez, komuta verilir; **tazeliği gereken** okuma (medya hazırlığı) kayıt başına ve kilidin altında |
| Öne çıkarma | Vitrin sıralama ağırlığının **iki değerli** kullanımı; ayrı kolon yok, duyuru yok, arşiv dışında her durumda çalışır ve **idempotenttir** |
| Modülün DI kaydı | Modül **kendi** bağımlılığını kendi kaydeder; başka modülün kaydına yaşayan bir bağımlılık bırakılmaz (iki kez ödendi: #52 ve `0012b`'nin kaçan hatası) |
| Paylaşılan altyapı seçenekleri | Modül başına **tiplenir** (`InvariantGuardOptions<TContext>`, `OutboxWriter<TDbContext>`); non-generic paylaşılan bir kayıt yok — kap tek ve son kayıt kazanır |
| `VehicleCatalog` olaylarının gövdesi | `(EventId, OccurredAt, VehicleId, ListingId, Slug)`; **durum alanı yok** — durumu olayın tipi söyler |
| Vitrin okuma modeline yazma | **Görünürlük kararı** yalnız yansıtmada; kopyalanmış kolonları (kapak URL'i, şube adları, galeri yuvalarının durumu ve türevleri) besleyen işleyiciler bunun dışında |
| Vitrin galerisi | Okuma modelinde ayrı tablo (`showcase_listing_media`): konum, durum, türevlerin gerçek boyutu; `MediaAssetReady`/`MediaAssetFailed` günceller, detay isteği `Media`'yı çağırmaz (`0016b` D25) |
| İçerik sayfası adresi | `/{locale}/{slug}`; slug dil başına ve Latin. Tek parçalı tanınmayan yol içerik adayıdır (listeye düşmez); iki ve daha çok parçalı tanınmayan yol `404` ve "bulunamadı" (`0004` D8 — `0017` D9'un "listeye düşer" yarısı kalktı). Ayrılmış adlar (`cars`, `admin`, `api`, `assets`, `newsletter`, `favorites`, `compare`, `contact`) `Content.Contracts`'ta tek yerde, uçta `route.ts` aynası; sitemap ayrılmış adlı içerik sayfasını süzer (`0017` D9, D11; `0018` D26; `frontend-003` D1; `0028` D2, D12) |
| Eski içerik slug'ı | Kabuk, ayrılmamış tek parçalı yolda `Content`'e "eski slug mu" diye sorar; eşleşirse tek `301` ile güncel adrese (zincir yok); diğer adresler okuma yapmaz (`0017` D13, D27, D33) |
| İçerik gövdesi | CommonMark alt kümesi ham saklanır; ziyaretçi tarafı doğrudan arayüz öğelerine çizer, hiçbir aşamada HTML üretmez. Sunucu yalnız izinsiz bağlantı şemasını reddeder; ham HTML metin olarak basılır (`0017` D19, D26) |
| İçerik yazma yetkisi | `AdminSurface.ContentPolicy`: Yönetici + İçerik Editörü; rol kontrolü `Identity`'nin politikasında, `Content` rol kodu karşılaştırmaz (`0017` D25) |
| İlan detayı ilk görseli | Kabuk, `/{locale}/cars/{slug}` için galerinin ilk hazır görselini `<link rel="preload">` olarak basar; `imagesrcset`/`imagesizes` uçla birebir aynı (`0016b` D37) |
| Sistem tepkisiyle gelen toplu geçiş | Şube kapanması (A8) personelin seçim üst sınırına tabi değil; şube olayı başına tek işlem, geçişleri duyurulur |
| Çok kayıtlı eylemde çapraz modül okuması | **Aynı yanıtı veren** okumalar istek başına bir kez (yapılandırma, ad haritaları); **tazeliği gereken** okuma kayıt başına ve kilidin altında |
| Oturum öncesi ara durum | "Parola doğru, ikinci adım bekleniyor" hâli **oturum DEĞİLDİR**: kendi adı olan kısa ömürlü bir çerez + `identity` satırı taşır ve hiçbir yönetim isteği onunla çalışmaz. Kurulumu **olmayan** hesapta ise gerçek oturum verilir ve ikinci bir **kapı** yüzeyi üç yola daraltır — orada parola zaten tek faktördür |
| Marka ve model | `VehicleReference`'ta; model tam olarak bir markaya aittir ve başka markaya taşınamaz, aracın markası modelinden türer. Silme yok, pasif var. Vitrin okuma modeli markayı **taşımaz**: marka ekseni seçilen markaları sözleşmeden model kimliği kümesine çevirir; tam ad (marka + model) okuma anında çözülür ve talep kopyası, e-posta, panel listesi ve yeni ilan adresi onu kullanır (`0021` D2, D14, D15, D17) |
| Proje sayısı | Modül başına 2 (`X`, `X.Contracts`) |
| Syndication | V1 dışı, V1.1'de ayrı modül |
| SSR | Yok; sunucu tarafı meta + JSON-LD enjeksiyonu |
| Admin paneli | Tek Vite uygulaması, `/admin` rota ağacı, lazy-load |
| Veritabanı | PostgreSQL, şema başına ayrı rol |
| Migration uygulama | Tek seferlik kurulum adımı (`--migrate`); çalışan uygulama yalnız doğrular |
| Galerinin görünen adı | Dil başına, **ticari unvandan ayrı** (unvan yasal ad, vitrinde gösterilmez); vitrine sunucunun bastığı `<meta>` ile ilk boyamada gelir, ayrı istek yok; ilk değeri kurulum adımı varsayılan dilde unvandan yazar (`0020` D4, P1, P2) |
| En az bir aktif şube (B5) | Kalıcı kapatma, kapatılan şubenin durumundan bağımsız olarak **başka aktif şube yoksa** reddedilir; geçici kapatma son aktif şubede de serbesttir (`0020` D13) |
| Kapatılmış şube ve araç | Kapatılmış şubeye yeni araç bağlanamaz ve araç ona taşınamaz; şubesine dokunmayan kaydetme serbesttir (`0020` D14) |
| Dağıtım | Tek konteyner imajı (ön yüz içinde derlenir), iki komut, imajda sır yok; init süreci imajda; ters proxy `X-Forwarded-For` + `X-Forwarded-Proto` iletir, yalnız listelenmiş proxy'ye güvenilir (ADR `0012`) |
| Medya | S3-uyumlu (R2/MinIO) + CDN, ilk günden |
| Medya işleme | Türevler (1600/800/400 WebP) ve filigran **sunucuda**; asenkron hat + işleme durumu |
| Filigran kaynağı | Yapılandırmadaki bir **nesne anahtarı** (`Media`'nın kendi kovasında); medya varlığı kimliği değil |
| Orijinal medya | **Ham saklanır**, `private/` önekinde; CDN'e bağlanmaz ve hiçbir yanıtta yolu dönmez |
| Teklif/pazarlık | Yalnızca bir `Lead` tipi; durum makinesi yok |
| Ekspertiz modeli | Türkiye modeli, alanlar yapılandırılabilir |
| Coğrafi arama | PostGIS yok |
| Şube bazlı yetki | Yok (V1) |
| Personel oturumu | Sunucu tarafı opak oturum çerezi; JWT yok (rol ve durum her istekte kaynaktan) |
| İki adımlı doğrulama | **Kapsamda** (`0013`): zamana bağlı kod (HMAC-SHA1 · 6 hane · 30 sn, parametre kümesi **dondurulmuş**), **Yönetici** rolünde zorunlu, diğer rollerde opsiyonel. Doğrulama sırrı geri döndürülebilir saklanmak **zorundadır** ve uygulama düzeyinde şifrelenir; anahtar dağıtım yapılandırmasından. SMS, donanım anahtarı ve "bu cihazı hatırla" kapsam dışı |
| İkinci adımın kaydı | `identity` şemasında **kendi tablosu**; kurulum · kapatma · sıfırlama · kurtarma kodu kullanımı yazılır, **başarısız denemeler yazılmaz**. Bu depodaki ilk denetim kaydı — tüketicisi olmayan bir entegrasyon olayı değil |
| Satış geri alma kaydı | `vehicle_catalog` şemasında **kendi tablosu** (`listing_sale_reversals`); yalnız ekleme alır, düzenleyen ya da silen uç yoktur. Personelin adı kayıt anındaki hâliyle kopyalanır. `0013`'ün denetim kaydı deseninin ikinci örneği (spec `0023` / D7) |
| Eşzamanlılık | Invariant koruması: satır kilidi + tek transaction (`InvariantGuard`); iyimser eşzamanlılık yok |
| Şase tekilliği | `vehicles` üzerinde kısmi tekil indeks (`NOT is_archived`); araç kendi arşiv bayrağını taşır |
| Opsiyonel alan tipleri | Kapalı tip kümesi; alan → tip eşlemesi KODDA, değer tipli kolonlarda (tutar `numeric(19,4)` + kod + üs); parça haritası `PartMap` — yazma ve okuma modelinde `jsonb`, yalnız kod (ADR 0007 Ek 1, `0016a` D26) |
| Panel sayfa boyutu | Varsayılan 25, üst sınır 100; dağıtım yapılandırmasından, vitrinin 24'ünden ayrı eksen |
| Bildirim gönderimi | Veritabanı kuyruğu + arka plan servisi; gönderici port arkasında (V1: SMTP/MailKit) |
| Bülten aboneliği | `Notifications`'ın ilk public ucu ve ilk zamanlı işi; çift onay, haftalık dönem (dağıtım yapılandırmasından, UTC), tek adımlı çıkış (HMAC imzalı, saklanmayan bağlantı); "yeni araç" = ilan kimliğinde tekil aday, pencere olay zamanına değil devreye giriş anına bağlı; izin olayları yalnız eklenir (`0018` D4, D13, D20, D25, D27) |
| Tema (renk) | Dağıtım yapılandırmasından, **ya tam ya hiç**; panelden düzenlenmez |
| Kontrast güvencesi | Başlangıçta doğrulanır — karşılanmazsa uygulama ayağa kalkmaz; varsayılan palet için ayrıca CI testi |
| Tipografi | V1'de yapılandırılamaz; yazı tipleri kendi kaynağımızdan servis edilir |
| İzin anındaki aydınlatma metni | `Content`, `privacy`'nin bir dili taslaktan yayına geçtiğinde ya da yayındaki dilin başlığı/gövdesi değiştiğinde **değişmez bir sürüm** yazar (yalnız eklenir; `UPDATE`/`DELETE` veritabanında deyim düzeyinde reddedilir). Talep kaydedilirken `Leads`, `Content.Contracts`'tan o dilde yayındaki sürümü **tek atlamayla** okur ve kimliğini + durumunu (`published` · `not_published` · `not_recorded`) tutar; okuma hata verirse talep yazılmaz. `Content` yaprak değildir (`0019` D1, D8, D9, D14) |
| Sitemap | İstek anında, vitrinin o anki hâlinden: `/sitemap.xml` dizini + `/sitemap-{locale}.xml`; olayla beslenen depo yok, `lastmod` yok (`0004` D3, D4) |
| Belge etiketleri (SEO) | Host kabuğu yazarken sayfa türünü, durum kodunu ve başlık/açıklama/kanonik/alternatif/Open Graph/JSON-LD'yi tek yerde kurar (`SeoHeadBuilder`); `<title>` yalnız Host'tan. Detay tek okuma (`FindAsync`), ön yükleme etiketlerden önce. Metinler ön yüzün vitrin kataloğundan ve SEO kümesinden (`locales/seo/`), Host'ta metin yok (`0004` D11–D13, D17, P2, P5, P6) |
| Gerçek 404 | Görünmeyen/olmayan ilan, o dilde görünmeyen içerik sayfası ve tanınmayan vitrin yolu `404` + `noindex`; gizli ile olmayan aynı yanıtı ve aynı okumayı alır. Eski içerik slug'ının `301`'i önce gelir (`0004` D7, D8) |
| Sitenin kökü | Tek dağıtım değeri (`Notifications:PublicBaseUrl`): kanonik, sitemap, robots.txt ve e-posta bağlantıları; yalnız `http`/`https`, yolsuz; istek başlıklarından türetilmez (`0004` D2, C10, P1) |
| robots.txt | Her şeye izin, yalnız `/api/` kapalı; panel ve bülten sayfaları `noindex` ile dışarıda (`0004` D5, D6) |
| Galerinin yazdığı vitrin metni (ilk boyama) | Host belgeye `<meta>` olarak basar (öznitelik kodlamalı), uç senkron okur; ayrı istek yok. Belge `Cache-Control: no-store` — önbellek/geçersizleme yerine her istekte okuma (`0022` D6, D20, D21; emsal `0020` P1) |
| Gövdede "alan yok" ile açık `null` | İkisi de "değişmez"dir; silmenin tek yolu boş koleksiyondur. Düz nullable koleksiyon yeterli, `Optional<T>`/`JsonElement` yok. `0025`'in şube programı aynı kural (`0024` D4, P1) |
| Galerinin sosyal hesapları | Kapalı platform listesi domain'de (`SocialPlatform`), doğrulama birebir ana makine + yazılmış port reddi + 200 UTF-8 bayt; kaydetme kümeyi bütünüyle ve YERİNDE yerine koyar. Ziyaretçi okuması `socialLinks` (platform, url), ana sayfa `sameAs` aynı okumadan (`0024` D2–D4, D7, D8, P2, P3) |
| Vitrinde marka simgeleri | Simple Icons (CC0) yolları kaynağa kopyalanır, paket bağımlılığı yok; tek renk (`currentColor`), tembel ve sabit adlı tek parça (`social-icons`, `chunkFileNames`); parça girişle modül paylaşmaz, kritik yolda tek JS (`modulepreload` yok), ≤3072 B gzip; CI `check:social-icons` ile denetler (`0024` D6, D9(b), P6, QA 2 BULGU-1) |
| Performans tohumu (galeri profili) | Tek bayrak `Development:SeedGalleryProfile`, gerçek yazma yolundan; `0024` hesapları, `0025` her aktif şubeye en kötü program (21 farklı aralık), `0026` logo aynı yönteme eklenir (`0024` P9, `0025` P9) |
| Şube çalışma programı | Haftalık program şubenin duvar saatidir (`TimeOnly`, UTC'ye çevrilmez); `dealership.branches.opening_hours jsonb`, NULL = girilmemiş. Yedi boş gün siler, gövdede alan yoksa/`null`'sa değişmez. Ziyaretçi okumasında şube başına `openingHours`, ana sayfa `department` öğesinde gruplanmış `openingHoursSpecification` (`0025` D2, D4, D8, D9, D11, P1, P3) |
| Şube özel günleri ve "şu an" | Özel günler `dealership.branches.special_hours jsonb` (aynı satır, aynı sürüm); tek kapı doğrulama, geçmiş kayıt düşmeden önce doğrulanır. "Şu an" `Dealership`'te `IClock` + IANA bölgesiyle (yaz saati dâhil) hesaplanır; ziyaretçi okuması `openNow` + 30 günlük `specialHours` taşır, `Cache-Control: no-store`. Uç tembel parçada basar, tek yenileyici `performance.now()` ile (`0027` D6–D9, D14, D15) |
| Saat bloğu ve "şu an" iletişim sayfasında | Haftalık liste, özel günler ve "şu an" satırı (yenileyiciyle) `/{locale}/contact`'ın şube bölümlerinde; altlıkta yalnız ad, adres, telefon ve tek bir "İletişim ve çalışma saatleri" bağlantısı. Sayfanın gövdesi, saat kodu ve metinleri tek tembel parçada (dördüncü katalog kümesi `contact`); `<h1>` ve iskelet ilk paketteki rota kabuğunda, parça ve okuma aynı anda başlar; bölümler font yüzleri yüklenince (en çok ~1500 ms) basılır. Yapısal veri ikiye ayrılır: ana sayfanın şube öğesi ad/adres/telefon, iletişim belgesininki saatler, e-posta, `hasMap`, `geo`; iki kök aynı `@id` (`0028` D9, D11, D13, D14; `0027` D1'in "yalnız altlık" kararının yerini alır) |
| Harita | Tıkla-yükle: yer tutucu yalnız yerel CSS, Google'a istek yalnız ziyaretçi "Haritayı göster"e basınca ve yalnız iframe'den (`referrerpolicy` `strict-origin-when-cross-origin`); vitrinin TEK üçüncü taraf isteği. Onay kalıcı değil. Adresler sunucuda tek yerde (`BranchMapAddress`): koordinat (InvariantCulture) ya da varsayılan dildeki adres, `Uri.EscapeDataString`, 2048 karakter sınırı. Maps Embed API anahtarı kurulum yapılandırmasında (`GoogleMaps:EmbedApiKey`); yoksa yalnız "Google Haritalar'da aç" bağlantısı (`0028` D6, D7, D15) |
| Metin kuralı ve bağlama hataları | Metin kuralı `BuildingBlocks`'ta (`TextRule`), her modülün kapısında; bağlama hataları Host'ta tek yerde `422` `request.invalid_body`, her ortamda aynı (`0029` D1, D5, D8) |
| Medya işleme türü | `Media` "nasıl işlenir"i bilir, "kime ait"i bilmez: `photo` (üç türev, filigran, siyah zemin) ve `logo` (iki türev, filigransız, saydam). Tür yüklemede `kind` alanıyla, tek kapıdan; bilinmeyen değer `422` `media.kind_unknown`. `VehicleCatalog` araca yalnız `photo` bağlar ve yayın kapısı logoyu hazır görsel saymaz (`0026` D1, D16, P1–P3) |
| Galeri logosu vitrinde | Bağ `Dealership`'te (doğrulamasız); Host adı ve logo kimliğini ayrı marka okumasından (`IGalleryBrandingQueries`, tek sorgu) alır, türevleri `Media.Contracts`'tan tek okumayla çözer ve yalnız hazır + logo türünü kullanır; `Media` düşerse belge 200 ve logosuz. Bilgi belgeye `<meta name="gallery-logo">` olarak basılır (`0026` D3, D5, D17, P4–P6) |
| Favoriler tarayıcıda | Favori verisi sunucuya hiç gitmez (sahip kararı S3); `Engagement` doğmadı. Kayıt tek anahtarda, dilden bağımsız; her yazma o anki kaydı yeniden okur ve ekranda görünen hâlin eylemini uygular. Depo kullanılamazsa favori arayüzü basılmaz. Ekranlar mevcut detay okumasını slug başına kullanır — backend sözleşmesi değişmez (`frontend-003` D4, D9, D14, D15) |
| Alan görünürlüğü | Okuma modeli tüm taşınabilir opsiyonel değerleri taşır; görünürlük detay sorgusunda, her istekte uygulanır. Panelden değişiklik yeniden yansıtma istemez (`0030` D8; `0010b` C4'ten ayrılış) |
| Pano'nun araç sayıları | Yönetim özetinin `statusCounts` ve `archivedCount` alanları `archived` bayrağından BAĞIMSIZDIR ve tek gruplu komuttan gelir (kova anahtarı aracın bayrağı; komutla üretilemeyen tutarsız satır `draft` sayılır ve `Warning` yazılır). Bu, `0012b` D35'in "liste ve sayaç aynı evreni sayar" kuralına bilinçli bir istisnadır: iki alan liste ekranında gösterilmez, envanterin tamamını anlatır. Var olan üç alan bayrağa bağlı kalır (`0031` D16, D17) |
| Panelde talep okuma yüzeyi | `0032`: `0005` D1'in koşulu (koruma) sağlandı. `AdminSurface.LeadsPolicy` (Yönetici + Satış Danışmanı); yalnız okuma: liste, Pano'nun dar son talepler okuması, detay, bülten sayıları. Kişisel veri liste projeksiyonunda yalnız ad; telefon, e-posta ve mesaj detayda. Günlüğe girmez (çalışma anı ölçüsü, D11); detay açılışı kimlikle `lead.detail_viewed`. Yazma, durum akışı ve anonimleştirme ayrı kart (`0032` D1, D2, D11, D12, X1, X2) |
| Talep anonimleştirme | `0033`: agregat yolu (`Lead.Anonymize`, `ExecuteUpdate` yok); satırda kim/ne zaman (`anonymized_at`, `anonymized_by_staff_id`, eşzamanlılık belirteci); tetikleyiciyle yalnız boşaltma (iletişim kolonu düzenlenemez, silme kaydı değişmez); olay yok, Notifications alıcıyı kaynaktan okur. Yalnız Yönetici (`ManagerPolicy`). "Hiçbir yerde kalmaz" çalışma anında bütün şemalar taranarak ölçülür (`0033` D1–D4, D7, D12) |
