# 0029 — Panel doğrulaması: denetim karakterleri ve bağlama hataları

| | |
|---|---|
| **Durum** | Tamamlandı (2026-11-29) — kararlar ve kriterler #147 → `0cd4b13`, uygulama #148 → `a7ac02a` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `BuildingBlocks` (ortak metin kuralı) · `Host` (bağlama hatalarının tek çevirisi) · `Dealership`, `Content`, `Identity`, `VehicleReference`, `VehicleCatalog`, `Media`, `Leads` (kendi tek kapılarında metin kuralı) · Frontend (panel formlarında hata eşlemesi ve yapıştırılan metnin temizlenmesi) · `docs/conventions.md` § 5 |
| **Bağımlı spec'ler** | `0027` (QA 2 **BULGU-7**: tip uyuşmazlığı 500; **C8** tek kapı; ders 2: ekran sırası ≠ gövde sırası) · `0028` (#145 "önceden var olan kusurlar" 1: adreste NUL → 500; **D7**: harita sorgusunda denetim karakteri boşluğa çevrilir) · `0020` (**C5** kararlı `errorCode` ve alan anahtarı) · `0017` (**C5** içerik alan hataları) · `0012a` (alt metin) · `0005` (talep formu) |
| **Karar bekliyor** | yok — D1–D14 Proje Yöneticisi kararı (2026-11-29, dört ek şartla: (a)–(d)); SS1 sahip kararı (2026-11-29). CLARIFY B1–B9 Proje Yöneticisi kararı (2026-11-29). |

> **Sahip kararı (2026-11-29):** test bakımı en sona kaldı. Önceki kartların ölçtüğü üç kusur bu kartta
> kapanır:
> 1. Şube adresinde NUL → kaydetmede `500`.
> 2. Yalnız denetim karakterinden oluşan adres `201` ile kaydediliyor.
> 3. Gövdede tip uyuşmazlığı → üretimde boş gövdeli `400`, Development'ta `500`.
>
> **Sahibin cevabı (sahip kararı, 2026-11-29):** SS1 → (a). Panel görünmeyen karakterleri kendiliğinden
> temizler, sunucu reddeder (D11, D5).
>
> **Proje Yöneticisi kararı (2026-11-29):** D1–D14 onaylandı. Dört ek şart işlendi ve her biri bir
> kritere döndü:
> - **(a)** bağlama yanıtı ve günlüğü değer taşımaz: D8 → **AC-53**, **AC-54**;
> - **(b)** temizlik yalnız yasak kümeye dokunur, yön ve birleştirme karakterleri ile imleç korunur:
>   D11 → **AC-55**, **AC-56**;
> - **(c)** NUL ve yarım vekil için önce/sonra ölçümü PR'da, talep formu dahil: DoD → **AC-57**;
> - **(d)** kural tek geçişli O(n), uzunluk ile yasak karakter arasındaki sıra sabit: D5, D7 →
>   **AC-58**, **AC-59**.
>
> Var olan numaralar değişmedi.
>
> **QA CLARIFY turu (QA 1, `6662ade`; Proje Yöneticisi kararları, 2026-11-29):** B1–B9 işlendi.
> - Değişen kararlar "CLARIFY" diye işaretli: **D1**, **D2**, **D3**, **D4**, **D5**, **D6**, **D8**, **D10**.
> - Metni değişen kriterler: AC-35, AC-37, AC-42, AC-53, AC-54.
> - Yeni kriterler: **AC-60–AC-69**. Context'e P0 (çerçeve davranışının doğrulanması) eklendi.
>
> **Proje Yöneticisi kararı (2026-11-29, ikinci tur):** yanıtın zarfı (`type`, `status`, `traceId`) kalır. D11'in boşluğa çevirme kuralı kalır, tam silme yok. AC-58 ısınma sonrası 5 tekrarın medyanıyla ölçülür.

---

## Intent

Panelde çalışan yönetici ya da personel, başka bir yerden kopyaladığı metni bir alana yapıştırdığında
metinle birlikte görünmeyen karakterler de gelebiliyor. Bugün bunların bir kısmı kaydı "sunucu hatası"
ile düşürüyor. Personel neyin yanlış olduğunu göremiyor ve aynı şeyi tekrar denemekten başka yolu yok.
Bir kısmı ise hiç fark edilmeden kaydediliyor ve görünüşte boş bir adres "dolu" sayılıyor. Panelin
gönderdiği veri bir hatayla bozulursa da sunucu ya boş bir yanıt ya da yine "sunucu hatası" dönüyor ve
form hiçbir şey söyleyemiyor.

Bu iş bittiğinde panelin hiçbir alanı görünmeyen bir karakter yüzünden "sunucu hatası" vermez.
Görünmeyen karakterler yapıştırma anında temizlenir (**SS1**). Panel dışından gelen bozuk metin, hangi
alanın hatalı olduğunu söyleyen bir doğrulama hatasıyla reddedilir. Bozuk ya da yanlış tipte bir gövde,
diğer doğrulama hatalarıyla aynı biçimde, mümkünse alanını göstererek reddedilir. Geliştirme
ortamında da üretimdekiyle aynı yanıt alınır.

---

## Requirements

- **R1.** Panelin metin saklayan her alanı aynı **metin kuralına** uyar: hangi görünmeyen karakterlerin
  yasak olduğu, satır sonunun nerede serbest olduğu ve neyin "boş" sayıldığı tek yerde tanımlıdır (D2–D4).
- **R2.** Kurala uymayan metin, alanın anahtarını ve kararlı bir hata kodunu taşıyan bir doğrulama
  hatasıyla (`422`) reddedilir. Kaydın hiçbir alanı değişmez ve sunucu hiçbir girdide `500` dönmez (D5).
- **R3.** Yalnız boşluk ya da görünmez karakterden oluşan bir değer **boş** sayılır. Zorunlu alanda
  bugünkü "zorunlu" hatası, opsiyonel alanda "girilmemiş" sonucu verir (D4).
- **R4.** Gövdesi okunamayan istek (bozuk JSON, yanlış tip, eksik gövde, sayı yerine metin gibi bağlama
  hataları) panelin diğer doğrulama hatalarıyla aynı biçimde `422` alır. Bağlanamayan değerin yolu
  biliniyorsa yanıtta yer alır (D8).
- **R5.** Üretim ve geliştirme ortamı aynı bağlama hatasına aynı yanıtı verir (D9).
- **R6.** Panel formu sunucunun yeni hatalarını doğru alanın altında, çevrilmiş metinle gösterir.
  Alanı gösterilemeyen hata formun genel hata satırına düşer ve kaybolmaz (D10).
- **R7.** Panelde bir alana yazılan ya da yapıştırılan metindeki yasak karakterler kaydetmeden önce
  temizlenir (**SS1**, D11).
- **R8.** Kayıtlı veride bu karakterler varsa vitrin bugünkü gibi çalışır. Panelde açılıp kaydedilen
  kayıt temizlenmiş olarak yazılır (D12).

---

## Constraints

### Uyulması zorunlu

- **C1.** **Tek kapı** (`0027` C8): her modülde metni ayrıştıran ve doğrulayan çağrı aynıdır. Kural
  bir kez yazılır (`BuildingBlocks`) ve her modülün bugünkü kapısından çağrılır. Uçta ya da
  veritabanı katmanında ikinci bir denetim yoktur.
- **C2.** Hata yanıtı biçimi her modülde **bugünkü biçimidir** (`0020` C5, `0017` C5, `docs/conventions.md`
  § 5). Yeni bir biçim yalnız bağlama hataları içindir ve modülden bağımsızdır (D8).
- **C3.** Yanıtta çevrilmiş metin, hatalı karakterin kendisi, istisna metni, tip adı ya da yığın izi
  yoktur (`docs/conventions.md` § 5, `Program.cs:217-221`).
- **C4.** Bu kart migration eklemez ve kayıtlı veriye yazmaz (D12).
- **C5.** Uzunluk sınırları ve anlamları değişmez. Uzunluk bugünkü gibi `.NET` dize uzunluğuyla
  (UTF-16) ve kırpmadan sonra ölçülür (D3).
- **C6.** Vitrinin okuma uçları ve vitrin ekranları bu kartta değişmez.
- **C7.** Modüller birbirinin koduna erişmez. Ortak kural `BuildingBlocks`'ta, alan adlarını bilmeyen
  saf bir işlevdir (`docs/architecture.md` modül sınırları).
- **C8.** Bu kart `main` @ `aeb31af`'yi temel alır.

### KAPSAM DIŞI

- **X1.** **Parolalar, doğrulama kodları ve bağlantı anahtarları** (`CurrentPassword`, `NewPassword`,
  `InitialPassword`, TOTP ve kurtarma kodu, bülten anahtarı) — *neden:* metin olarak saklanmazlar.
  Parola özetlenir, kod ve anahtar biçimle doğrulanır. Parolayı normalleştirmek onun anlamını değiştirir
  ve kullanıcıyı dışarıda bırakır. Bağlama kuralı (D8) bunlara da uygulanır.
- **X2.** **Kayıtlı verinin geriye dönük temizlenmesi** (migration ya da toplu düzeltme) — *neden:* D12.
- **X3.** **Diğer görünmez Unicode karakterleri** (sıfır genişlikli boşluk U+200B, yön işaretleri
  U+200E/U+200F/U+202A–U+202E, U+2028/U+2029) — *neden:* biçim (`Cf`) ve ayraç karakterleridir,
  denetim karakteri değildir. Arapça ve karışık yönlü metin yön işaretlerine ihtiyaç duyar. Bunlar
  yasaklanmaz, ama "boş" kuralında görünmez sayılır (D4).
- **X4.** **Gövdede tanınmayan alanların reddedilmesi** — *neden:* bugün yok sayılıyorlar ve panel eski
  bir sürümle de çalışabilmeli. Ayrı karar.
- **X5.** **`Content-Type` yanlış ya da gövde çok büyük** — *neden:* bugünkü `415` ve `413` HTTP
  anlamına uygun. Bağlama hatası değil, isteğin kendisinin reddi.
- **X6.** **Yol kısıtına uymayan adres** (`/branches/abc`) — *neden:* yönlendirme `404` veriyor. Uç hiç
  eşlenmedi, bu bir bağlama hatası değil.
- **X7.** **Vitrin okuma uçlarında sorgu dizesi hatası** — *neden:* C6. D8'in çevirisi `/api/` altındaki
  her uçta çalışır, ama vitrin okumalarının sorgu parametreleri bugün opsiyonel metin ve bağlama
  hatası üretmiyor. Bu kart onları ölçmez.

---

## Context

> Her iddia `main` @ `aeb31af` üzerinde ölçüldü. Satır numaraları o commit'e aittir.

### Kod doğrulamaları

**1. Panelin yazma uçları.** `/api/admin/**` altında **48 yazma çağrısı** var (`MapPost`/`MapPut`/`MapDelete`; GET dahil 67). Araç durum geçişleri
ve toplu eylemler döngüyle birden çok uç üretiyor (`VehicleAdminEndpoints.cs:70`, `:112`).

| Modül | Dosya | Uç | Metin taşıyan gövde |
|---|---|---|---|
| `Identity` | `AdminEndpoints.cs:48-72`, `TwoFactorEndpoints.cs:49-69` | 10 | `AddStaffRequest` (`DisplayName`, `LoginId`, `Role`, `PreferredLocale`), `ChangeRoleRequest`. Parola ve kod gövdeleri X1 |
| `Content` | `ContentEndpoints.cs:34-60` | 12 | `PageTextBody` (`Locale`, `Title`, `Body`, `Slug`), `FaqTextBody` (`Question`, `Answer`), `HomeTextBody` (altı metin), `LocaleActionBody`, `MoveFaqBody` |
| `VehicleReference` | `ReferenceAdminEndpoints.cs:36-58` | 9 | `NameBody`, `SaveNameBody`, `SaveModelBody` (`CanonicalName`, `DisplayNames{dil}`) |
| `VehicleCatalog` | `VehicleAdminEndpoints.cs:33-122` | 6 eşleme | `CreateVehicleBody`, `UpdateVehicleBody` (tip kodları, `TrimLevel`, `Color{dil}`, `Vin`, `ListingTitle{dil}`, `ListingDescription{dil}`, isteğe bağlı alan `Value`/`Values{dil}`, boya parçası), `RevertSaleBody` (`Reason`, `ExpectedStatus`) |
| `Dealership` | `DealershipAdminEndpoints.cs:33-53` | 8 | `SaveGalleryBody` (`CommercialName`, `TaxNumber`, `TradeRegistryNumber`, `DisplayNames{dil}`, `SocialLinks{platform}`), `OpenBranchBody`/`SaveBranchBody` (`Names{dil}`, `Addresses{dil}`, `Phone`, `WhatsApp`, `Email`, `TimeZone`, `Slug`, saatler, özel günler) |
| `Media` | `MediaAdminEndpoints.cs:44-69` | 3 | `SetAltTextBody` (`AltText{dil}`). Yükleme çok parçalı form |

Vitrinin yazma uçları: `POST /api/leads` (`LeadEndpoints.cs:27`, `CaptureLeadRequest`: `FullName`,
`Phone`, `Email`, `Message`, …), bülten (`NewsletterEndpoints.cs:48-60`), oturum
(`SessionEndpoints.cs:82-107`).

**2. Metin bugün nasıl doğrulanıyor?** Her modülün kendi kapısında. Ortak bir metin kuralı yok.
- Bugün `char.IsControl` üç yerde geçiyor ve üçü de başka bir kural: bağlantı hedefinin şema denetimi
  (`ContentRules.cs:67`), sosyal hesap adresi (`SocialLink.cs:139`; yorumu NUL'un `22021` ile `500`
  ürettiğini zaten yazıyor) ve harita sorgusu (`BranchMapAddress.cs:76`). Hiçbiri metin alanlarını kapsamıyor.
- `Dealership`: `BranchDraft.Texts` yalnız `Trim()` yapıyor ve uzunluğu sınırlıyor (`BranchDraft.cs:126-150`).
  Adres en çok 300, ad en çok 120 karakter (`DealershipLimits.cs:14-15`). İçerideki satır sonu, sekme
  ve NUL geçiyor.
- **NUL → `500`:** PostgreSQL `text` ve `jsonb` U+0000'ı kabul etmiyor. Ad ve adres `jsonb` kolonlarında.
  Kaydetme veritabanında düşüyor ve `UseExceptionHandler` bunu `500`'e çeviriyor (`Program.cs:221`,
  `:254`). Ölçüm: `POST /api/admin/branches`, tr adresi `"Bağdat\u0000Cad. 1"` (#145 gövdesi, önceden
  var olan kusur 1).
- **Yalnız denetim karakteri → `201`:** `"\u0001\u0002"` `Trim()` ile boşalmıyor (`char.IsWhiteSpace`
  denetim karakterlerini boşluk saymıyor). Zorunlu adres "dolu" sayılıp kaydediliyor. `0028` yalnız
  harita tarafını kapattı (`BranchMapAddress` → `map: null`).
- **Eşleşmeyen yarım vekil** (`"\uD800"`) de aynı sınıftan: JSON geçerli, .NET dizesi geçerli, ama UTF-8'e
  çevrilemiyor. Npgsql yazarken düşer. Kodda ve testte ölçülmedi, ama NUL'la aynı yoldan `500` beklenir
  (→ D2, AC-6).
- Biçimli alanlar (telefon, e-posta, slug, saat dilimi, `HH:mm`, `YYYY-MM-DD`, tip kodları) kendi
  ayrıştırıcılarıyla doğrulanıyor. `0027` özel günün tarihinde NUL'u zaten `422` ile reddediyor
  (`OzelGunZinciriTests.cs:300`).

**3. Hata yanıtının bugünkü iki biçimi.** İkisi de RFC 7807 (`application/problem+json`), `type`,
`status`, kararlı `errorCode`:
- **Çok alanlı** (`Dealership`, `Content`): `errorCode` = `dealership.validation_failed` ya da
  `content.validation_failed`. `fields` = virgüllü alan listesi. Her alan anahtarı kendi kodunu taşır
  (`Dealership/Domain/FieldErrors.cs:12-42`, `Content/Application/FieldErrors.cs`). Alan anahtarları
  noktalı ve sayı indekslidir: `address.tr`, `openingHours.monday.0.start`, `specialHours.0.from`,
  `tr.title`.
- **Tek alanlı** (`Identity`, `VehicleReference`, `VehicleCatalog`, `Leads`): `errorCode` hatanın kendi
  kodu, `field` alanın anahtarı (`Error.With(code, "field", …)`; `ReferenceCommands.cs:32`,
  `LeadErrors.cs:34`). `Media` dili `locale` parametresiyle taşır (`SetAltTextCommand.cs:58`).
- Panel istemcisi ikisini de okur: `ApiError.field` ve geri kalan dize parametreleri `parameters`'ta
  (`shared/api/client.ts:8-52`, `:129-170`).

**4. Bağlama hatası bugün.** Minimal API gövdeyi işleyiciden önce bağlar. Bağlama düşerse:
- `RouteHandlerOptions.ThrowOnBadRequest` **Development'ta varsayılan `true`**: `BadHttpRequestException`
  fırlar, `UseExceptionHandler` `500` döner.
- Üretimde varsayılan `false`: **boş gövdeli `400`**. Panelin istemcisi gövdeyi okuyamaz ve
  `api.unavailable` koduna düşer (`client.ts:166-169`). Form "servise ulaşılamadı" der.
- Host'ta bu davranışı ayarlayan kod yok (`src/Host` altında `ThrowOnBadRequest` geçmiyor).
- **Host testleri çoğunlukla Development'ta koşuyor**: `WebApplicationFactory`'nin varsayılan ortamı.
  Yalnız birkaç sahte ortam `"Test"` diyor (`GorunenAdEtiketiTests.cs:99`). `0027` QA 2 BULGU-7'nin
  testi üretim değerini elle kuruyor (`OzelGunZinciriTests.cs:62-67`) ve `400` **ya da** `422` kabul
  ediyor (`:367-381`).
- `BadHttpRequestException`'ın iç istisnası `JsonException` olduğunda `Path`'i (`$.specialHours[0].from`)
  bağlanamayan değerin yerini söylüyor. Eksik gövdede iç istisna ve yol yok.

**5. Panel formları sunucu hatasını nasıl eşliyor?**
- `Dealership`: `fieldErrorsOf` yalnız `errorCode === 'dealership.validation_failed'` iken `fields`'ı
  okuyor (`dealershipForm.ts:15-23`). Kod `dealership.fieldError.<kod>` anahtarına çevriliyor, katalogda
  yoksa genel alan hatasına düşüyor (`:35-38`). Başka bir kod `actionErrorKey` ile genel hataya düşüyor (`:44-52`).
- `Content`: aynı desen, `content.validation_failed` (`contentErrors.ts:7-16`).
- `VehicleCatalog`: tek `field`. Form yalnız işaretleyebileceği alanları işaretliyor, diğerlerini genel
  şeride düşürüyor (`VehicleEditPage.tsx:212-230`, `markable`). **Önceden var olan kusur:** ilan başlığı ve
  açıklamasının hatası dil taşımıyor (`field` = `listingDescription`, `UpdateVehicleCommand.cs:241-247`).
  Form her dilin alanına aynı `errorKeyFor('listingDescription')`'ı veriyor (`VehicleEditPage.tsx:494`,
  `:506`), yani tr'deki hata üç dilin alanında birden görünüyor (→ D10).
- `Identity`, `VehicleReference`, `Media`: tek `field` (ya da `locale`), kod → anahtar eşlemesi ve
  bilinmeyen kodda genel mesaj (`staffActionState.ts:32`, `referenceForm.ts`, `MediaAssetCard.tsx`).
- **`0027` ders 2** (ekran sırası ≠ gövde sırası): panel gövdelerinde indeksli tek liste özel günler.
  `0027` bunu eşledi. Haftalık saatler gün anahtarlı, içerik metinleri dil anahtarlı. Yeni kural
  çoğunlukla anahtarlı alanlara düşer. İndeksli olan özel günlerin metin alanı yok, tarih ve saat
  ayrıştırıcıdan geçiyor.

**6. Çok satırlı alanlar.** Panelde `<textarea>` olanlar:
- şube adresi (`BranchEditPage.tsx:282-295`, `text('addresses', …, true)`);
- içerik sayfası gövdesi (`ContentEditPage.tsx:269`);
- SSS cevabı (`ContentAdminPage.tsx:394`);
- ana sayfa metinlerinin uzun ikisi (`HomeTextsPage.tsx:303`);
- satış geri alma gerekçesi (`SaleRevertDialog.tsx:194`).

Vitrinde de talep mesajı (`LeadFields.tsx:131`). İlan açıklaması panelde tek satırlık bir `Field`
(`VehicleEditPage.tsx:502-513`), ama vitrinde paragraf olarak basılıyor. → D6'da çok satırlı.

**7. Kayıtlı veri.** NUL veritabanında **olamaz** (PostgreSQL reddeder). Diğer denetim karakterleri
olabilir. Canlı kurulum yok (barındırma seçilmedi). Sahibin yerel veritabanında ölçülmedi → DoD'da
salt-okur bir sayım.

### Uygulama planına not (CLARIFY B1)

- **P0 — Çerçeve davranışı önce doğrulanır.** Uygulamanın ilk adımı, D8'in dayandığı üç davranışı
  ASP.NET Core kaynağından ya da bir Host testiyle doğrular:
  1. bağlama hatasının `BadHttpRequestException(StatusCode = 400)` olarak fırladığı;
  2. `415`, `413` ve benzerlerinin kendi `StatusCode`'larıyla fırladığı ya da hiç fırlamadığı;
  3. `ExceptionHandlerMiddleware`'in işlenen istisnayı günlüğe nasıl yazdığı.

  Sonuç PR'a yazılır. Bir davranış beklenenden farklıysa D8'e dokunan değişiklik Proje Yöneticisine
  gider (AP-08).

### Verilen kararlar — plan turu (DEV, 2026-11-29)

R/C/AC'ye dokunmayan uygulama kararları. Bir kararı değiştiren her şey Proje Yöneticisine gider (AP-08).

- **P0 — Çerçeve doğrulaması (yapıldı, D8 değişmiyor).** Geçici bir Host sondasıyla, `main` @ `0cd4b13`,
  .NET 10, `/api/leads` üzerinde ölçüldü. Sonda commit'lenmedi.
  1. Bağlama hatası `BadHttpRequestException`, `StatusCode = 400`.
     - Tip uyuşmazlığı, iç içe tip hatası ve yarım JSON: iç istisna `JsonException`, `Path` dolu
       (`$.locale`, `$.fullName`).
     - Boş gövde: iç istisna ve yol yok ("Implicit body inferred … no body was provided").
  2. `415` (`text/plain`) ve `413` istisna olarak fırlamaz. Çerçeve bu kodları kendisi yazar, işleyiciye
     istisna ulaşmaz.
     - `413` yalnız Kestrel'de oluşur: TestServer gövde sınırı uygulamıyor, 40 MB'lık gövde bağlandı.
       AC-37'nin `413`'ü Kestrel'li bir test Host'uyla ölçülür (`WebApplicationFactory.UseKestrel`,
       `MaxRequestBodySize` küçük).
  3. Günlük. Bugün `ThrowOnBadRequest=true` (Development) iken `ExceptionHandlerMiddleware` `Error`
     düzeyinde "UnhandledException" yazar ve istisnayı iliştirir. `false` (Production) iken
     `RequestDelegateFactory` `Debug` düzeyinde "InvalidJsonRequestBody" yazar ve `JsonException`'ı
     iliştirir.
     - Bir `IExceptionHandler` istisnayı **işlediğinde** (`true` döndüğünde) iki kayıt da yazılmaz
       (.NET 10 varsayılanı).
     - `ExceptionHandlerOptions.SuppressDiagnosticsCallback` var. Varsayılana güvenilmez, açıkça kurulur (P5).
     - Sondadaki iletilerde değer yoktu. Ama sözlük anahtarı yolda yer alır (`$.openingHours.ISARET-…`)
       ve iletiye girer. Bu yüzden işlenen istisnanın kaydı bastırılır.
- **P1 — Metin kuralı (D2–D4, D7).** `BuildingBlocks/Text/TextRule.cs`: `TextRule.Check(string?, TextKind)`.
  `TextKind` `SingleLine` ya da `MultiLine`'dır.
  - Sonuç: normalleştirilmiş değer (CR → LF), kırpılmış hâli, `IsEmpty` ve hata (`text.invalid_characters`
    ya da yok).
  - Tek geçiş: yasak karakter, CR çevirisi, görünürlük (`White_Space`, `Cf`, B9 listesi) ve kırpılmış
    uzunluk aynı döngüde hesaplanır.
  - Kırpma kümesi yalnız boşluk, sekme, CR ve LF'dir. NEL (U+0085), VT ve FF `char.IsWhiteSpace` olsa da
    kenarda da yasaktır: `Trim()` onları sessizce yutardı (AC-7).
  - Hangi değerin saklanacağı (kırpılmış ya da yalnız normalleştirilmiş) modülün bugünkü davranışıdır (D3).
- **P2 — Kapılar (D5, D6).** Her modül kuralı bugünkü kapısından çağırır:
  - `Dealership`: `BranchDraft.Texts`, `Gallery` profil metinleri;
  - `Content`: `ContentRules.Normalize`'ın yerini alır, `FieldErrors` toplar;
  - `Identity`: `StaffCommands`, giriş `loginId`;
  - `VehicleReference`: `ReferenceCommands`;
  - `VehicleCatalog`: `VehicleWriteRules`, satış geri alma;
  - `Media`: `SetAltTextCommand`;
  - `Leads`: istek doğrulaması;
  - `Notifications`: bülten e-postası.

  D6'nın sınıfı kapıda alan başına yazılır. Varsayılan tek satırdır.
- **P3 — Biçimli alanlar (D5).** Biçimli alanda önce bugünkü ayrıştırıcı koşar. Ayrıştırıcı kabul ederse
  kural koşar ve yasak karakter varsa `text.invalid_characters` döner. Gözlenen sonuç D5'in sırasıyla
  aynıdır: ayrıştırıcının reddettiği değer bugünkü kodunu korur (AC-27, AC-28 ve CLARIFY B4 testleri
  değişmez).
- **P4 — Veritabanından önce (D5 B7, AC-65, AC-69).** Kural ve bellek içi denetimler veritabanına giden
  her denetimden önce koşar. Tekillik, tip kodu ve ad aramaları kural hatasında hiç çağrılmaz.
  - Giriş: `loginId` kuralı `LoginCommand`'ın ilk satırıdır. Hesap kilidi sayacının (`identity.login_attempts`)
    anahtarı kurulmadan ve her sorgudan önce koşar.
  - IP başına istek sınırlayıcı (`LoginRateLimitPolicy`) gövde okunmadan önce ara katmanda koşar ve her
    isteği sayar. Bu bugünkü davranıştır ve değişmez (PM'e soruldu).
- **P5 — Bağlama çevirisi (D8, D9).** `Host/Errors/BindingErrorHandler : IExceptionHandler`. Yalnız şunu
  işler: `/api/` altında ve `BadHttpRequestException { StatusCode: 400 }`.
  - Yanıt: `422` ve `{type, status, errorCode: request.invalid_body, field?, traceId}`. `traceId` bugünkü
    `ProblemDetails` ile aynı kaynaktan gelir.
  - `field`: `BindingErrorPath.From(JsonException.Path)` (B3 kalıbı, en çok 128 karakter). İç istisna
    `JsonException` değilse alan yoktur: sorgu, rota, başlık ve boş gövde (B2). İleti hiç ayrıştırılmaz.
  - Günlük: `Information`, `"{Method} {Route} {Field}"`. `Route` uç şablonudur
    (`RouteEndpoint.RoutePattern.RawText`); şablon yoksa `-`.
  - `RouteHandlerOptions.ThrowOnBadRequest = true` her ortamda kurulur.
  - `ExceptionHandlerOptions.SuppressDiagnosticsCallback` bu işleyicinin işlediği istisna için tanılamayı
    açıkça bastırır (P0-3).
- **P6 — Vitrin slug okumaları (D1 B6, AC-67).** Yasak karakterli slug modülün kapısında sorgudan önce
  `null` döner, yani bugünkü "bulunamadı" ve belge 404'ü. Kapı şu okumalardır:
  - `Content`: `FindBySlugAsync`, `FindCurrentSlugAsync` (Host'un 301 araması dahil) ve sayfa ucu;
  - `VehicleCatalog`: detay okuması ve `FindFirstImageAsync`.
- **P7 — Panel temizliği (D11).** `shared/lib/cleanText.ts`:
  - `cleanText(value, multiline)`: saf işlev, yasak karakter yoksa aynı dize örneği döner;
  - `cleanInputChange(event, multiline)`: imleci D11'e göre hesaplar; değer değişmediyse hiçbir şey yapmaz.
  - Panel formlarının metin girdileri bu yardımcıyı `onChange`'de çağırır. Kayıtlı değer forma yüklenirken
    `cleanText`'ten geçer (tuzak 6).
  - Durumsuz bir yardımcıdır ve abonelik yoktur. Yine de imleç geri yüklemesini taşıyan bileşen
    StrictMode'lu vitest'le ölçülür.
- **P8 — Form eşlemeleri ve katalog (D10, D13).**
  - Her form ailesinin kataloğuna `…text_invalid_characters` ve `request.invalid_body` genel metni eklenir.
  - `contentErrors.ts`'e katalog yedeği eklenir (B8).
  - `VehicleCatalog` dil başına metin hatalarına `locale` ekler; form `locale`'in alanını işaretler.
- **P9 — Testler.**
  - `BuildingBlocks.Tests` (varsa, yoksa uygun test projesi): kural birim testleri (AC-47'nin sunucu
    karşılığı, AC-58, AC-62, AC-68).
  - Host: `PanelDogrulamaTests` (AC-1–AC-29, AC-59, AC-63–AC-69) ve `BaglamaHatasiTests` (iki ortam
    teorisi, AC-30–AC-39, AC-53, AC-54, AC-60, AC-61). Günlük yakalayıcı `0028`'in desenidir.
  - vitest: `cleanText` (AC-47, AC-55), imleç (AC-56, StrictMode) ve form eşlemeleri.
  - e2e: AC-44–AC-46 ve AC-43'ün talep formu yarısı.
- **P10 — AC-57'nin `main` sütunu.** Aynı Host testi `main`'in temiz bir worktree'sinde, yalnız durum kodunu
  yazan ölçüm kipinde, iki ortamda koşar. Çıktı PR'a eklenir. Tahmin yoktur.
- **P11 — Sahibin veritabanı (D12).** 5080'in veritabanında `default_transaction_read_only` oturumunda
  yalnız `SELECT` koşar: D6'nın metin kolonlarında yasak karakter taşıyan satırlar tablo başına sayılır.

### Uygulama planı

1. Plan ve P0 (bu bölüm).
2. `TextRule` ve birim testleri.
3. Host bağlama çevirisi (P5) ve iki ortamlı testler.
4. Modül kapıları (P2–P4, P6) ve Host testleri. Bilerek değişen testler.
5. Panel: temizlik (P7), eşlemeler ve katalog (P8); vitest.
6. e2e, AC-57 ölçümü (P10), sahibin veritabanı (P11), belgeler (D14), ilk paket.

### Bilinen tuzaklar

1. **`Trim()` denetim karakterini kırpmaz.** `"\u0001"` boş sayılmaz. "Boş" kuralı `Trim()`'e
   bırakılamaz (D4).
2. **Satır sonu her yerde yasak olamaz.** Adres, gövde ve cevap çok satırlı. Tek satırlık alanda (ad,
   başlık, slug) satır sonu ise görünmeyen bir hatadır (D2).
3. **`\r\n` ile `\n` uzunluğu değiştirir.** Tarayıcı `textarea` değerini `\n` ile verir, ama başka bir
   istemci `\r\n` gönderebilir. Uzunluk sınırına yakın bir metin istemciye göre geçer ya da düşer (D3).
4. **Ortam farkı testi yanıltır.** Host testleri Development'ta koştuğu için bugün `500` görüyor.
   Üretimde aynı istek boş `400`. İkisini ayrı ölçmeyen test birini kaçırır (D9, AC-30).
5. **`ThrowOnBadRequest = false` çevirmeyi devre dışı bırakır.** İstisna hiç fırlamazsa onu çeviren
   işleyici de çalışmaz. D8 değeri her ortamda `true` kurar. `OzelGunZinciriTests.cs:67`'deki elle kurulum
   kaldırılmalıdır (tablo).
6. **Kayıtlı bozuk değer ilgisiz bir kaydetmeyi düşürür** (`0027` tuzak 6'nın benzeri). Yönetici yalnız
   telefonu değiştirse de form adresi de gönderir. Adreste kayıtlı bir denetim karakteri varsa kaydetme
   `422` alır. Karakter görünmediği için yönetici onu düzeltemez → D11: panel değeri yüklerken de temizler.
7. **Hata yanıtında karakterin kendisi.** Yasak karakteri yanıtta "şu karakter" diye geri göndermek NUL'u
   JSON'a, oradan da günlüğe taşır (C3). Yanıt yalnız kodu ve alanı taşır.

### Bilerek değişecek eski testler (kod taranarak çıkarıldı)

| Test | Bugün ölçtüğü | Bu kartla |
|---|---|---|
| `tests/Host.Tests/OzelGunZinciriTests.cs:367-381` (`0027/D14`, QA 2 BULGU-7) | tip uyuşmazlığında `400` **ya da** `422`, şube değişmez | **tam `422`**, `errorCode` `request.invalid_body`, `field` beklenen yol (ör. `specialHours.0.from`). Şube değişmez. Çok etiketli: `0027/D14, 0029/AC-…` |
| `tests/Host.Tests/OzelGunZinciriTests.cs:62-67` | `ThrowOnBadRequest = false` elle kurulur (üretim değeri) | elle kurulum **kalkar**: D8 değeri Host kurar. Ortam farkı AC-30'un teorisiyle ölçülür |
| `tests/Host.Tests/OzelGunZinciriTests.cs:300` ve `frontend/e2e/ozel-gunler.spec.ts:208` (`0027/AC-10`) | tarihte NUL → `422` `special_hours.invalid_date` | **değişmez.** D5'in sırası: metin kuralı biçimli alanda da önce koşar, ama tarih ve saat zaten ayrıştırıcıdan geçiyor ve kodları korunur (D5) |
| `tests/VehicleCatalog.Tests/Application/AracDuzenlemeTests.cs:258` ve `AracKaydiTests.cs:234` | `TextTooLong`, `field` = `listingDescription` / `listingTitle` | **değişmez.** Yanıta yalnız `locale` parametresi eklenir (D10). Test ek olarak `locale`'i ölçebilir |
| `frontend/src/features/catalog/admin/VehicleEditPage.tsx` testleri (`VehicleEditPage.test.tsx`, ilan metni hatası) | hata her dilin alanında | hata yalnız `locale`'in alanında (AC-41). Testi bugün dil başına ölçen yok; yeni test eklenir |
| Bağlama hatası bekleyen başka test | — | **yok.** `tests` altında `BadRequest`/`400` bekleyen başka test bulunmadı (arama: `HttpStatusCode.BadRequest`, `Status400`, `StringContent` ile ham gövde). `AydinlatmaMetniHataYoluTests.cs` ve `IletisimZinciriTests.cs:314`'teki `500`'ler veritabanı hatası yolunu ölçüyor, bağlamayı değil: **değişmez** |
| *(CLARIFY B4)* `tests/Host.Tests/IletisimZinciriTests.cs:248-256` (`0028/AC-92`, QA 2 BULGU-3) | adresi `"\u0001\u0002"` olan şubeyi **API ile** açar, sonra `map: null` ve `hasMap` yok | bu kartla API `422` döner. Kayıt **tohuma, doğrudan veritabanına** taşınır. `0028/AC-92`'nin okuma ölçüsü (`map` null, `hasMap` yok) aynen korunur |
| *(CLARIFY B4)* `tests/Host.Tests/SosyalHesapZinciriTests.cs:157-170` (`0024/AC-83`) | NUL, satır sonu, U+202E, `"><script>` → `422` `gallery.social_link_invalid` | **değişmez.** Sosyal hesap biçimli alandır ve kendi kodunu korur (D5) |
| *(CLARIFY B4)* `tests/Host.Tests/LogoYuklemeUcuTests.cs:96-103` (`0026/AC-72`) | `logo\0`, `logo\n` dahil → `422` `media.kind_unknown` | **değişmez.** Medya türü biçimli alandır (D5) |
| *(CLARIFY B4)* `tests/Host.Tests/SosyalHesapZinciriTests.cs:126-132` (`0024/AC-7`, `AC-13`) | `"  https://…/otogaleri \t"` kırpılır ve kabul edilir | **değişmez.** Kenardaki sekme denetimden önce kırpılır (D2, CLARIFY B5) |
| *(CLARIFY B4)* `tests/Content.Tests/Domain/KuralTests.cs:66` (`0017/AC-10`) | `ContentRules.Normalize("\t\n ")` = boş | normalleştirme ortak işleve taşınır. Aynı girdinin boş sonucu **yeni yerde** ölçülür. `:68`'in `" a "` → `" a "` sonucu da korunur (D3) |
| `0028`'in harita sorgusu testleri (`BranchMapAddress`, `0028/AC-97`) | kayıtlı adresteki denetim karakteri sorguda boşluğa çevrilir | **değişmez.** Yeni kayıtta bu karakter olmaz, ama kayıtlı veri için yol kalır (D12) |
| *(uygulama, QA 2 BULGU-2, PM kararı (a), AP-08)* `tests/Host.Tests/BaglamaHatasiTests.cs` `HaftalikTipi`, `DegerSizmaz`; `BaglamaYoluTests` (AC-31, AC-32, AC-61, AC-62) | `field` = `openingHours.monday…` / yok | `field` ilk sözlük segmentinde kesilir: `openingHours` |
| *(uygulama, QA 2 BULGU-2)* `PanelDogrulamaTests.Adres_YarimVekil` (AC-6) | `field` = `addresses.tr` | `addresses` |
| *(uygulama, QA 2 BULGU-1)* `BaglamaHatasiTests.IstekGunlugu_UygulamaFiltresi` (AC-54) | tam kategori adıyla açma: "kod kazanır" | "bilinçli açılır"; önekler açamaz (post-configure) |

> **e2e ikizi:** Yukarıdaki Host satırlarının e2e karşılığı arandı. Tip uyuşmazlığını ölçen e2e yok.
> NUL'u ölçen tek e2e `ozel-gunler.spec.ts:208` ve değişmiyor. Yeni Host kriterlerinin e2e ikizleri
> AC'lerde ayrı yazıldı (AC-44–AC-46).

---

## Verilen kararlar (öneri — Proje Yöneticisi onayı bekliyor)

Biçim: **karar** · *gerekçe* · *bedel*.

**D1 — Kapsam.** (R1–R8)
- Metin kuralı **panelin her metin alanına** uygulanır (Context 1, D6).
- Kural ayrıca **talep formuna** (`POST /api/leads`) uygulanır.
- *(CLARIFY B6:)* Kural ayrıca şunlara uygulanır:
  - **bülten aboneliğinin e-postasına** (`POST /api/newsletter/subscriptions`): anonim uç, aynı gerekçe;
  - **girişin `loginId`'sine** (`POST /api/identity/sessions`): tek satırlıdır. Kural, hız sınırı
    sayacının anahtarı kurulmadan ve her veritabanı erişiminden önce koşar. Parola kural dışı kalır (X1).
- *(CLARIFY B6:)* **Vitrinin slug taşıyan okumaları:** içerik sayfası (`GET /api/content/pages/{slug}`),
  ilan detayı ve bunların belgeleri (`/tr/{slug}`, `/tr/cars/{slug}`). Slug'ında D2'nin yasak
  karakterlerinden biri olan istek **sorguya gitmeden `404`** alır: içerik için bugünkü "bulunamadı",
  belge için `0004` D7'nin 404 belgesi. `500` dönmez. Bu C6'nın tek istisnasıdır ve yalnız reddetmedir.
- Bağlama çevirisi `/api/` altındaki **her uca** uygulanır: panel, talep, bülten ve oturum.

*Gerekçe:* talep formu imzasız ziyaretçiden metin alan tek uç. NUL orada da `500` üretir (Context 2 ile
aynı yol). Bağlama çevirisi modülden bağımsız tek bir yerdedir; yolla sınırlamak ikinci bir kural
olurdu. *Bedel:* vitrinin talep formu da `422`'nin yeni kodunu alabilir. Formun genel hata metni bunu
karşılar (AC-43).

**D2 — Yasak karakterler.** (R1, C3, tuzak 2)
- **Her metin alanında yasak:**
  - C0 denetim karakterleri U+0000–U+001F (aşağıdaki üç istisna dışında);
  - DEL U+007F;
  - C1 denetim karakterleri U+0080–U+009F;
  - eşleşmeyen yarım vekil (UTF-16 surrogate).
- **Çok satırlı alanda serbest:** satır sonu U+000A (LF), satır başı U+000D (CR, D3'te LF'ye çevrilir)
  ve sekme U+0009.
- **Tek satırlık alanda** bu üçü de yasaktır. *(CLARIFY B5:)* Yasak olan yalnız **içerideki** sekme, satır
  sonu ve satır başıdır. Değerin başındaki ve sonundaki boşluk karakterleri (sekme, CR, LF dahil) denetimden
  önce kırpılır. `"Kadıköy Şubesi\t"` kabul edilir, `"Kadıköy\nŞubesi"` reddedilir (AC-3, AC-63). Bugünkü
  API sözleşmesi korunur: bugün kenardaki sekmeyi kabul eden bir alan onu kabul etmeye devam eder.
- Biçim (`Cf`) ve ayraç (`Zl`, `Zp`) karakterleri yasak değildir (X3).

*Gerekçe:* Unicode'un "denetim" (`Cc`) sınıfı tam bu kümedir ve görünür bir karşılığı yoktur. Yarım
vekil UTF-8'e çevrilemez (Context 2). Yön işaretleri Arapça ve karışık metinde gereklidir. *Bedel:* bir
metinde bilerek sekme isteyen tek satırlık alan yok. Varsa bu kartla kaybeder.

**D3 — Normalleştirme ve uzunluk.** (C5, tuzak 3)
- Çok satırlı alanda `\r\n` ve tek başına `\r` → `\n`.
- Ardından baş ve son kırpılır (`string.Trim()`, bugünkü gibi). *(CLARIFY B5, B4:)* Kırpma denetim
  içindir. **Saklanan** değerin kırpılıp kırpılmadığı modülün bugünkü davranışıdır.
  - Örnek: `Content` dolu değeri bugün kırpmıyor (`ContentRules.Normalize(" a ")` = `" a "`,
    `KuralTests.cs:68`).
  - Bu davranış ortak işleve taşınınca da aynı kalır.
  - `KuralTests.cs:66`'nın ölçüsü (`"\t\n "` → boş) taşınan normalleştirmenin yeni yerinde, aynı sonuçla
    ölçülür.
- Uzunluk sınırı normalleştirilmiş değere, bugünkü birimle (UTF-16 kod birimi) uygulanır. Sınırların
  değerleri değişmez.
- Saklanan değer normalleştirilmiş değerdir.

*Gerekçe:* aynı metin istemciden bağımsız aynı uzunlukta ölçülür. *Bedel:* `\r\n` gönderen bir istemci
kaydettiğini `\n` ile geri okur.

**D4 — "Boş" kuralı.** (R3, tuzak 1)
- Kırpılmış değerin hiçbir karakteri görünür değilse değer **boştur**.
- Görünmez sayılanlar: Unicode `White_Space` (boşluk, NBSP U+00A0, U+3000, satır sonu, sekme) ve biçim
  karakterleri (`Cf`: U+200B, U+200E, U+200F, U+FEFF, U+202A–U+202E…).
- *(CLARIFY B9:)* Ayrıca boş görünen harf ve simgeler de görünmez sayılır: Hangul doldurucuları U+3164,
  U+115F, U+1160, U+FFA0 ve Braille boşluğu U+2800 (AC-68).
- Boş değer bugünkü boş değer gibi davranır: zorunlu alanda alanın bugünkü "zorunlu" kodu
  (ör. `branch.default_locale_address_required`), opsiyonel alanda "girilmemiş" (`null` ya da dil
  saklanmaz).
- Yasak karakter taşıyan değer boş sayılmaz, D5'in hatasını alır: `"\u0001\u0002"` →
  `text.invalid_characters`.

*Gerekçe:* "görünüşte boş ama dolu" adres (Context 2) ancak görünürlükle tanımlanır. Yasak karakteri
"boş" saymak hatanın nedenini gizlerdi. *Bedel:* yalnız yön işaretinden oluşan bir değer artık
saklanmaz. Bunun kasıtlı bir kullanımı yok. *(CLARIFY B9:)* **Bilinçli sınır:** tek başına bir
birleştirici işaret (ör. yalnız U+0301) "görünür" sayılır ve değer boş olmaz. Birleştirici işaretlerin
görünürlüğü yazı tipine ve önceki karaktere bağlı, güvenilir bir küme yok.

**D5 — Hata ve kapı sırası.** (R2, C1–C3, tuzak 7)
- Kod: **`text.invalid_characters`**. Hatalı karakter, konumu ve sayısı yanıtta yoktur.
- Hata **modülün bugünkü biçimiyle** ve alanın bugünkü anahtarıyla döner:
  - `Dealership`: `dealership.validation_failed` + `fields` + `address.tr: text.invalid_characters`;
  - `Content`: `content.validation_failed` + `tr.body: text.invalid_characters`;
  - tek alanlı modüllerde `errorCode: text.invalid_characters` + `field`;
  - dil başına alanlarda ek olarak `locale` (D10).
- Sıra, alan başına:
  1. metin kuralı (D2): yasak karakter → `text.invalid_characters`;
  2. normalleştirme (D3);
  3. boş (D4);
  4. uzunluk;
  5. alanın kendi biçim ayrıştırıcısı.

  Çok alanlı modülde bütün alanlar toplanır (bugünkü gibi). Tek alanlı modülde ilk hata döner.
- *(PM şartı (d):)* **Aynı alanda iki hata varsa `text.invalid_characters` önce gelir** ve alanın tek
  hatasıdır. Uzunluk yalnız normalleştirilmiş, yasak karaktersiz değerde ölçülür. Yasak karakter
  taşıyan ve sınırı aşan değer `text.invalid_characters` alır, `…_too_long` almaz (AC-59).
- *(CLARIFY B7:)* **Kapı sırası:** kural ve bellek içi biçim denetimleri önce koşar. Hangi kodun döneceği
  bunlardan sonra belirlenir. **Veritabanına giden her denetim** kuraldan sonra koşar: tekillik (slug,
  giriş kimliği, marka adı), tip kodunun varlığı, marka ve model araması. Bir alan kuraldan düşerse
  veritabanı denetimi koşmaz, yanıt yalnız bellek içi hataları taşır (AC-69).
- *(CLARIFY B7:)* **Biçimli alanların tam listesi:** telefon, WhatsApp, e-posta, slug, saat dilimi, `HH:mm`,
  `YYYY-MM-DD`, araç tip kodları, sosyal hesap adresi, medya türü, rol ve dil kodu.
- **Biçimli alanların bugünkü kodları korunur:** saat, tarih, telefon, e-posta, slug, saat dilimi ve
  tip kodu alanlarında kural önce koşar, ama yasak karakter taşıyan değer bu alanlarda bugün de
  ayrıştırıcıdan geçemiyorsa ayrıştırıcının kodu döner. Kural bu alanlarda **yalnız ayrıştırıcının
  geçirdiği** değeri reddeder.
  - Pratikte metin kuralı biçimli alana, ayrıştırıcı denetim karakterini kabul ediyorsa düşer.
  - `0027` AC-10'un `special_hours.invalid_date`'i değişmez.
  - *(CLARIFY B4:)* Sosyal hesap adresinde NUL bugünkü gibi `gallery.social_link_invalid` alır
    (`SosyalHesapZinciriTests.cs:157-170` değişmez). Medya türünde NUL bugünkü gibi `media.kind_unknown`
    alır (`LogoYuklemeUcuTests.cs:96-103` değişmez).

*Gerekçe:* C2. Panelin bugünkü eşlemesi (Context 5) yeni kodu kendiliğinden doğru alana koyar, yalnız
kataloğa bir anahtar eklenir. Biçimli alanın kodu daha anlamlıdır ("geçersiz saat"). *Bedel:* aynı
karakter biçimli alanda başka, serbest metinde başka kod verir.

**D6 — Alan sınıfları.** (R1, Context 1, 6)

| Sınıf | Alanlar |
|---|---|
| **Çok satırlı** | şube adresi (`addresses.{dil}`) · içerik gövdesi (`{dil}.body`) · SSS cevabı · ana sayfa `introBody`, `emptyBody` · ilan açıklaması (`listingDescription.{dil}`) · satış geri alma gerekçesi (`reason`) · talep mesajı (`message`) |
| **Tek satırlı** | *(CLARIFY B6:)* girişin `loginId`'si · vitrin okumalarının slug'ı (yalnız reddetme, D1) · diğer bütün metinler: galeri unvanı, vergi ve sicil no, görünen ad, sosyal hesap adresi, şube adı, telefon, WhatsApp, e-posta, saat dilimi, slug, içerik başlığı ve slug'ı, SSS sorusu, ana sayfa başlıkları, personel adı ve giriş kimliği, rol, dil, marka/model adları, araç tip kodları, donanım, renk, şasi, ilan başlığı, isteğe bağlı alan değerleri, boya parçası ve durumu, alt metin, talep adı/telefon/e-posta, bülten e-postası |
| **Kural dışı** (X1) | parolalar, TOTP ve kurtarma kodları, bülten anahtarı |

*Gerekçe:* panelin `<textarea>`'ları ve vitrinde paragraf basılan metinler (Context 6). *Bedel:* tablo
yeni bir alan eklendiğinde güncellenmelidir. Varsayılan "tek satırlı"dır (daha sıkı olan).

**D7 — Kuralın yeri.** (C1, C7)
- `BuildingBlocks`'ta saf bir işlev: girdi (dize, sınıf), çıktı (normalleştirilmiş değer, boş ya da
  `text.invalid_characters`). Alan adı, modül ya da dil bilmez.
- *(PM şartı (d):)* İşlev **tek geçişlidir, O(n)**. Değerin üzerinden bir kez geçer ve aynı geçişte
  yasak karakteri bulur, CR'yi çevirir, görünür karakter olup olmadığını ve normalleştirilmiş uzunluğu
  hesaplar. Düzenli ifade, geri izleme ya da karakter başına dize kopyası yoktur (AC-58).
- Her modül onu **bugünkü kapısından** çağırır. Örnekler: `Dealership` `BranchDraft.Texts`,
  `Content`'in `FieldErrors`'ı toplayan doğrulaması, `VehicleWriteRules`,
  `ReferenceCommands`, `StaffCommands`, `SetAltTextCommand`, `Leads`'in istek doğrulaması.
- Bir mimari test, `Map…` çağrısı yapan modül dosyalarında `char.IsControl` ya da kendi denetim
  karakteri listesini aramaz. Kuralın tek kopyası ölçülür (AC-34).

*Gerekçe:* tek gerçek kaynağı. Altı modülde altı ayrı liste er geç ayrışır. *Bedel:* `BuildingBlocks`
bir işlev büyür.

**D8 — Bağlama hatalarının tek çevirisi.** (R4, R5, C2, C3, tuzak 5)
- Host, `RouteHandlerOptions.ThrowOnBadRequest`'i **her ortamda `true`** kurar.
- Host'a bir `IExceptionHandler` eklenir. `/api/` altındaki bir istekte `BadHttpRequestException`'ı
  yakalar ve **`422`** döner.
- *(CLARIFY B1:)* Yalnız **`StatusCode == 400`** olan `BadHttpRequestException` `422`'ye çevrilir. Diğer
  durum kodlu olanlar (`415`, `413`…) kendi kodlarıyla döner. Bu `/api/` dışında da geçerlidir. Çerçevenin
  davranışı uygulamanın ilk adımında doğrulanır (P0).
- Gövde biçimi:
  `{ "type": "about:blank", "status": 422, "errorCode": "request.invalid_body", "field"?: "<yol>", "traceId": "…" }`.
- **`field`** şu kurallarla doldurulur:
  - iç istisna `JsonException` ve `Path` doluysa yol, `$.` atılıp `[n]` → `.n` çevrilerek yazılır:
    `$.openingHours.monday[0].start` → `openingHours.monday.0.start`. Bu, bugünkü alan anahtarlarının
    biçimidir (Context 3);
  - *(CLARIFY B3:)* çevrilmiş yol yalnız `^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9_]+)*$` kalıbına uyuyor ve en
    çok **128** karakterse yazılır. Uymuyorsa ya da kök `$` ise `field` **yoktur**. Gelen JSON'un
    anahtarları yolda yer alır. Kalıp, bir anahtarın içine konmuş değeri (ör. `"ISARET-7f3a9c"`)
    yanıta taşımayı engeller (AC-61, AC-62);
    *(AP-08, Proje Yöneticisi kararı, 2026-11-29; QA 2 BULGU-2:)* "Gelen JSON'un anahtarları yolda yer alır"
    cümlesi düzeltildi: **sözlük anahtarı istemciden gelir ve `field`'a girmez.** Yol gövdenin TİPİYLE yürünür;
    yalnız gövde tipinin özellikleri (adı tipten) ve liste indeksleri yazılır. Sözlükte, serbest JSON'da ya da
    tipte karşılığı olmayan segmentte yol kesilir (`openingHours.ISARET7f3a9c` → `openingHours`, `names.X` →
    `names`). Kalıp tire içermeyen bir anahtarı (`ISARET7f3a9c`) durdurmuyordu (ölçüldü). Panelin genel
    hata satırı (D10) değişmez;
  - *(CLARIFY B2:)* **sorgu, rota ve başlık parametresi** bağlama hatalarında `field` **yoktur** ve
    istisna iletisi ayrıştırılmaz (`?version=abc` → `field` yok);
  - eksik gövde, gövde başında bozuk JSON, eksik zorunlu sorgu parametresi ve yolu belirsiz her durumda
    `field` **yoktur**.
- Yanıt istisna metni, tip adı ve iç istisna taşımaz (C3).
- *(PM şartı (a):)* **Yanıt ve günlük değer taşımaz.**
  - Gövdede bilgi taşıyan alanlar **yalnız `errorCode` ve `field`'dır**. Diğerleri RFC 7807'nin zarfı
    (`type`, `status`) ve bugünkü `traceId`'dir. `title`, `detail`, istisna metni, `JsonException.Message`
    ve gelen değerin herhangi bir parçası gövdeye girmez.
  - Günlüğe yazılan kayıt **yalnız ucu** (yöntem ve yol şablonu, ör. `PUT /api/admin/branches/{id}`) ve
    **`field`'ı** taşır. İstisnanın kendisi, mesajı, gelen değer, sorgu dizesi ve gövde günlüğe yazılmaz.
    Talep formu anonim kişisel veri taşıyor.
  - Bu, çerçevenin kendi kayıtları için de geçerlidir. `ExceptionHandlerMiddleware`'in "unhandled
    exception" kaydı ve minimal API'nin bağlama hatası kaydı, bu çeviriyle işlenen istisna için
    istisnayı ya da mesajını yazmaz. Nasıl bastırılacağı (ör. `ExceptionHandlerOptions`'ın tanılama
    süzgeci, kategori düzeyi) uygulamanın plan kararıdır. Ölçü AC-54'tür.
- `/api/` dışındaki yollarda (belge, varlıklar) davranış değişmez.
- `415`, `413` ve yönlendirme `404`'ü değişmez (X5, X6).

*Gerekçe:* bugün tek bir bozuk alan formu "servise ulaşılamadı"ya düşürüyor (Context 4). Çeviri modülün
hata biçimini bilmeden tek yerde yapılabilir. `ThrowOnBadRequest = true` iki ortamı tek yola indirir.
*Bedel:* yeni bir `errorCode` biçimi (`request.invalid_body`) ve `docs/conventions.md` § 5'e bir satır.
Çok alanlı modüllerin formları bu kodu alan hatası olarak okumaz, genel hataya düşürür (D10).

**D9 — Ortam ve testler.** (R5, tuzak 4)
- Bağlama yanıtı Production ve Development'ta birebir aynıdır.
- Host testleri bağlama kriterlerini **iki ortamda** koşar: `UseEnvironment("Production")` ve
  `UseEnvironment("Development")`. Teori iki ortamı parametre olarak alır.
- Test kendi `ThrowOnBadRequest` değerini kurmaz.

*Gerekçe:* tuzak 4. *Bedel:* bağlama testleri iki kez koşar.

**D10 — Panel formlarının eşlemesi.** (R6, Context 5)
- Her form ailesi yeni kodun çevirisini kendi kataloğuna ekler:
  - `dealership.fieldError.text_invalid_characters`;
  - `content.fieldError.text_invalid_characters` (`contentErrors.ts` kodun önekini atıyor; `text.` öneki
    için eşleme eklenir). *(CLARIFY B8:)* `Content`'in `fieldErrorKey`'i bugün katalogda olmayan kodda var
    olmayan bir anahtar üretiyor (`contentErrors.ts:24-26`). `Dealership`'teki gibi katalog yedeği eklenir:
    anahtar yoksa `content.fieldError.generic`;
  - aracın, markanın, personelin, medyanın ve talebin bugünkü kod → anahtar eşlemesi.

  Metin örneği: "Bu alanda görünmeyen, izin verilmeyen bir karakter var. Metni yeniden yazın."
- **`request.invalid_body`** alan hatası olarak eşlenmez. Her formda **genel hata satırına** düşer:
  "Gönderilen bilgi okunamadı. Sayfayı yenileyip yeniden deneyin." Panel gövdeyi kendi tipli
  durumundan kurduğu için bu hata bir hatanın belirtisidir, kullanıcının düzelteceği bir alan değildir.
  `field` geliştirici ve günlük içindir.
- **İlan başlığı ve açıklaması** (önceden var olan kusur, Context 5):
  - `VehicleCatalog` dil başına metin hatalarına (uzunluk ve yeni kod) `locale` parametresi ekler. `field`
    değişmez (`listingTitle` / `listingDescription`), yani bugünkü testler kırılmaz.
  - Form hatayı yalnız o dilin alanında gösterir.
  - Aynı desen `Media`'nın alt metninde zaten var (`locale`).
- **`0027` ders 2:** yeni hatalar anahtarlı alanlara düşer (dil, gün, alan anahtarı). Gövde sırası ile
  ekran sırasının ayrıştığı tek liste olan özel günlerde metin alanı yoktur. Kriter yine de en az bir
  indeksli yol için bağlama hatasının formu bozmadığını ölçer (AC-40).

*Gerekçe:* C2 ve bugünkü eşleme. *Bedel:* altı katalogda yeni anahtar.

**D11 — Panel yapıştırılan metni temizler (SS1 önerisi (a)).** (R7, tuzak 6)
- Panelin her metin girdisinde, her değişiklikte (yazma ve yapıştırma) ve kayıtlı değer forma
  **yüklenirken** D2'nin yasak karakterleri temizlenir:
  - tek satırlık alanda her yasak karakter (sekme, satır sonu dahil) **tek boşluk** olur;
  - çok satırlı alanda U+000B (dikey sekme), U+000C (sayfa sonu) ve U+0085 (NEL) **satır sonu** olur,
    diğer yasak karakterler tek boşluk olur;
  - eşleşmeyen yarım vekil silinir.
- Temizleme D6'nın sınıflarını kullanır. Parola alanlarına uygulanmaz (X1).
- *(PM şartı (b):)* Temizleme **yalnız D2'nin yasak kümesine** dokunur. Diğer her karakter kod birimi
  kod birimi aynı kalır. Özellikle şunlar:
  - RLM U+200F, LRM U+200E, ALM U+061C;
  - ZWJ U+200D, ZWNJ U+200C;
  - LRI U+2066, RLI U+2067, FSI U+2068, PDI U+2069 ve diğer yön denetimleri U+202A–U+202E;
  - NBSP ve diğer Unicode boşlukları.

  Değerde yasak karakter yoksa alanın değeri **hiç yeniden atanmaz** (AC-55).
- *(PM şartı (b):)* **İmleç korunur.** Temizleme yazarken ya da yapıştırırken imleci ve seçimi taşımaz:
  - imleç, imlecin önündeki metnin temizlenmiş uzunluğuna kurulur. Boşluğa ya da satır sonuna çevirme
    uzunluğu değiştirmez. Yalnız yarım vekilin silinmesi imleci bir geri alır;
  - yasak karakter yoksa imlece hiç dokunulmaz (AC-56).
- Temizleme tek bir paylaşılan işlevdedir (`shared/lib/`). Her formun kendi kopyası yoktur.
- Sunucu temizlemez, **reddeder** (D5). İkisi birlikte şunu sağlar: panel kullanıcısı bu hatayı hiç
  görmez. Panel dışından gelen bozuk istek reddedilir. Kayıtlı bozuk değer, panelde açılıp
  kaydedildiğinde temizlenir (D12).

*Gerekçe:* görünmeyen bir karakteri görünür bir hata metniyle düzeltmesini istemek kullanıcıya
göremediği bir şeyi aratmak demek (tuzak 6). Kelime arasındaki NUL'u boşluğa çevirmek ("Bağdat Cad. 1")
silmekten ("BağdatCad. 1") daha doğru okunur. *Bedel:* temizleme kullanıcıya söylenmez. Metnin
görünmeyen bir parçası sessizce değişir. **SS1 (b) seçilirse:** temizleme yoktur. Sunucunun `422`'si
alanın altında görünür (D10). Kayıtlı bozuk değer için tuzak 6 açık kalır.

**D12 — Kayıtlı veri: yalnız ileriye dönük.** (R8, C4, X2)
- Migration ya da toplu temizlik yoktur.
- Gerekçeler:
  - NUL veritabanında olamaz. En ağır vaka zaten yok (Context 7).
  - Diğer denetim karakterleri okumada zararsız:
    - vitrin metni metin olarak basıyor;
    - JSON-LD kaçışlı (`0004` D16);
    - harita sorgusu boşluğa çeviriyor (`0028` D7).
  - Kayıt panelde açılıp kaydedilince D11 onu temizler.
  - Altı modülün şemasına dokunan bir veri göçü modül sahipliğini (C4) ve geri alınamaz bir yazmayı
    gerektirir.
  - Canlı kurulum yok.
- DoD'da sahibin yerel veritabanında, D6'nın metin kolonlarında yasak karakter taşıyan satır sayısı
  **salt-okur** bir sorguyla ölçülür ve PR'a yazılır. Sayı sıfır değilse kayıtlar panelden açılıp
  kaydedilerek temizlenir. Bu sahibin ya da Proje Yöneticisi'nin işidir, sorguyla yazılmaz.

*Gerekçe:* yukarıdaki maddeler. *Bedel:* panelde açılmayan bir kayıtta karakter kalır. Okumada zararsızdır.
API ile o kaydı aynı değerle yeniden göndermek `422` alır.

**D13 — Çeviri.** (DoD T6) `text.invalid_characters` ve `request.invalid_body` metinleri TR/AR/EN'de,
panel kataloğunda (talep formu için vitrin kataloğunda). Bu metinlerin hiçbiri hatalı karakteri
göstermez.

**D14 — Belgeler.**
- `docs/conventions.md` § 5 (hata sözleşmesi): `request.invalid_body` biçimi, `field` yolunun kuralı,
  `text.invalid_characters` ve D2'nin özeti.
- `docs/architecture.md` Karar Defteri: "Metin kuralı `BuildingBlocks`'ta, her modülün kapısında;
  bağlama hataları Host'ta `422` (`0029`)."
- `docs/testing.md`: "Bağlama kriterleri Production ve Development'ta ayrı koşar" (tuzak 4).

*Gerekçe:* tek gerçek kaynağı. *Bedel:* yok.

---

## Sahibe sorular

> **Cevaplandı (sahip kararı, 2026-11-29):** SS1 → (a). Metin sorulduğu hâliyle korunur.

**SS1 — Panelde bir alana başka bir yerden kopyalanan metinle görünmeyen karakterler gelirse ne
olsun?** (D11)
- **(a) — Panel bu karakterleri kendiliğinden temizlesin (öneri).** Görünen metin değişmez, kaydetme
  sorunsuz olur. *Bedel:* temizlendiği kullanıcıya söylenmez.
- **(b) — Kaydetme reddedilsin ve alanın altında "görünmeyen bir karakter var" yazsın.** *Bedel:*
  kullanıcı göremediği bir karakteri bulup silmek zorunda kalır. Kayıtlı eski bir değerde bu karakter
  varsa, o alana hiç dokunmayan bir kaydetme de reddedilir.
- Her iki durumda da panel dışından gelen bu tür veri sunucuda reddedilir. Bu teknik bir karardır (D5).

---

## Acceptance Criteria

> **Kurulum:** Host testleri gerçek PostgreSQL ile ve yöneticiyle oturum açılmış istemciyle koşar. "İki
> ortam" = `UseEnvironment("Production")` ve `UseEnvironment("Development")` (D9).

### Metin kuralı — sunucu (R1–R3 · D2–D7)

- **AC-1.** `POST /api/admin/branches` tr adresi `"Bağdat\u0000Cad. 1"` iken `422` döner:
  `dealership.validation_failed`, `fields` `address.tr`'yi içerir, `address.tr` =
  `text.invalid_characters`. Şube açılmaz.
- **AC-2.** Aynı istek, tr adresi `"\u0001\u0002"` iken `422` döner ve `address.tr` =
  `text.invalid_characters`. `201` dönmez.
- **AC-3.** Var olan bir şubenin kaydetmesinde tr adı `"Kadıköy\nŞubesi"` (tek satırlık alanda satır
  sonu) iken `422` döner, `name.tr` = `text.invalid_characters`. Şubenin hiçbir alanı değişmez ve sürümü
  artmaz.
- **AC-4.** Adres `"Bağdat Cad.\nNo:5\t1"` (çok satırlı alanda satır sonu ve sekme) kabul edilir ve aynen
  okunur.
- **AC-5.** Adres `"Bağdat Cad.\r\nNo:5\rKat 2"` kabul edilir ve `"Bağdat Cad.\nNo:5\nKat 2"` olarak okunur.
- **AC-6.** Adres `"Bağdat \uD800Cad."` (eşleşmeyen yarım vekil) `422` `text.invalid_characters`'tır.
  *(AP-08, Proje Yöneticisi kararı, 2026-11-29:)* Yarım vekil telde yalnız JSON kaçışıyla (`\ud800`) gelir
  ve System.Text.Json onu gövdeyi okurken reddeder. Bu yüzden Host düzeyinde beklenen `422`
  `request.invalid_body` + `field` = `addresses.tr`'dir (D8). *(QA 2 BULGU-2 ile, PM kararı (a):)* `addresses`
  sözlük olduğu için `field` = `addresses`'tır. `text.invalid_characters` birim testinde
  kalır. Global dönüştürücü yazılmaz. Panelin bu `422`'yi formun genel hata satırında gösterdiği (D10) bir
  vitest satırıyla ölçülür.
  `500` dönmez.
- **AC-7.** U+007F ve U+0085 taşıyan tr adres ayrı ayrı `422` `text.invalid_characters`'tır.
- **AC-8.** Adres `"‏  ​"` (yalnız biçim ve boşluk karakteri) iken tr adresi **boştur**:
  yanıt `address.tr` = `branch.default_locale_address_required`.
- **AC-9.** Opsiyonel en adresi `"‎"` iken kaydetme kabul edilir ve en adresi saklanmaz (okumada
  `en` anahtarı yoktur).
- **AC-10.** Adres `"مكتب‏الكويت"` (yön işareti, Arapça) kabul edilir ve aynen okunur (X3).
- **AC-11.** Uzunluk normalleştirmeden sonra ölçülür.
  - Ortasında bir `\r\n` bulunan 299 harfli adres (ham 301, normalleştirilmiş 300 UTF-16 birimi)
    kabul edilir.
  - Ortasında bir `\n` bulunan 300 harfli adres (301 birim) `branch.address_too_long`'dur.
- **AC-12.** Yasak karakterli adres ve boş tr adı birlikte gönderilince yanıt **iki alanı** birlikte
  taşır: `address.tr` = `text.invalid_characters`, `name.tr` = `branch.default_locale_name_required`.
- **AC-13.** Galeri profilinde tr görünen adı `"Oto\u0007Galeri"` iken `PUT /api/admin/gallery` `422`'dir:
  `displayName.tr` (bugünkü anahtar, `Gallery.cs:120`) = `text.invalid_characters`. Galeri değişmez.
- **AC-14.** İçerik sayfası oluşturmada tr başlığı `"Hakkımızda\u0000"` iken `422`'dir:
  `content.validation_failed`, `tr.title` = `text.invalid_characters`.
- **AC-15.** İçerik gövdesinde (`tr.body`) satır sonu ve sekme kabul edilir. U+0000 `422`'dir,
  `tr.body` = `text.invalid_characters`.
- **AC-16.** SSS sorusunda satır sonu `422`'dir, cevabında kabul edilir.
- **AC-17.** Ana sayfa metinlerinde `introTitle` içindeki satır sonu `422`'dir, `introBody` ve
  `emptyBody` içindeki satır sonu kabul edilir. Alan anahtarı bugünkü anahtardır.
- **AC-18.** Marka oluşturmada `canonicalName` `"Toyota\u0001"` iken `422` döner:
  `errorCode` `text.invalid_characters`, `field` `canonicalName`. `displayNames.ar` için
  `field` `displayNames.ar`'dır.
- **AC-19.** Personel eklemede `displayName` `"Ayşe\u0000"` iken `422` döner: `errorCode`
  `text.invalid_characters`, `field` `displayName`. Personel eklenmez.
- **AC-20.** Personel eklemede `initialPassword` `"parola\u0001parola"` kural dışıdır (X1). Yanıt
  parolanın bugünkü kurallarıyla belirlenir ve `text.invalid_characters` değildir.
- **AC-21.** Araç düzenlemede en ilan açıklaması `"Temiz\u0000araç"` iken `422` döner: `errorCode`
  `text.invalid_characters`, `field` `listingDescription`, `locale` `en`. Araç değişmez.
- **AC-22.** Araç düzenlemede tr açıklamasında satır sonu kabul edilir. tr ilan başlığında satır sonu
  `422`'dir (`field` `listingTitle`, `locale` `tr`).
- **AC-23.** Bugünkü `vehicle.text_too_long` yanıtı `field`'ını korur ve ek olarak `locale`
  parametresini taşır.
- **AC-24.** Satış geri almada `reason` satır sonu taşıyınca kabul edilir, U+0000 taşıyınca
  `422` `text.invalid_characters`'tır (`field` `reason`).
- **AC-25.** Alt metinde ar değeri `"صورة\u0000"` iken `422` döner: `text.invalid_characters`, `locale`
  `ar`. Varlığın alt metni değişmez.
- **AC-26.** Talep formunda `message` satır sonu taşıyınca kabul edilir. `fullName` U+0000 taşıyınca
  `422` döner, `text.invalid_characters`, `field` `fullName`. Talep oluşmaz.
- **AC-27.** Telefon alanı `"+90555\u00001112233"` iken yanıt telefonun bugünkü biçim kodudur
  (`phone_number.invalid_format`, `PhoneNumber.cs:11`), `500` değildir (D5'in sırası).
- **AC-28.** Özel günün tarihi `"2027-01\u00000-01"` iken yanıt bugünkü gibi
  `special_hours.invalid_date`'tir (`0027` AC-10 değişmez).
- **AC-29.** AC-1, AC-6, AC-13, AC-14, AC-18, AC-19, AC-21, AC-25 ve AC-26'nın her biri, iki ortamda
  da (D9) `500` dönmez. Bu uçların hiçbirinde, D6'nın her alanına U+0000 konarak denenen hiçbir istek
  `500` dönmez. Alan listesi bir teoriyle gezilir.

### Bağlama hataları (R4, R5 · D8, D9)

- **AC-30.** İki ortamda da, var olan bir şubenin kaydetme gövdesinde `specialHours` =
  `[{"from":123,"intervals":[]}]` iken `422` döner. Gövde
  `{"type","status":422,"errorCode":"request.invalid_body","field":"specialHours.0.from","traceId"}`
  anahtar kümesini taşır. Şube değişmez.
- **AC-31.** İki ortamda da `openingHours.monday` = `"x"` iken `422` döner,
  `field` = `openingHours.monday`.
  *(AP-08, Proje Yöneticisi kararı, 2026-11-29; QA 2 BULGU-2:)* `openingHours` sözlüktür; gün adı istemcinin
  yazdığı anahtardır ve `field` ilk sözlük segmentinde kesilir: beklenen `field` = `openingHours`. D10'a göre
  hata zaten formun genel satırına düşer; kullanıcı için kayıp yoktur. Host'a alan bilgisi konmaz.
- **AC-32.** İki ortamda da `openingHours.monday` = `[{"start":9,"end":"18:00"}]` iken
  `field` = `openingHours.monday.0.start`'tır.
  *(AP-08, Proje Yöneticisi kararı, 2026-11-29; QA 2 BULGU-2:)* `openingHours` sözlüktür; gün adı istemcinin
  yazdığı anahtardır ve `field` ilk sözlük segmentinde kesilir: beklenen `field` = `openingHours`. D10'a göre
  hata zaten formun genel satırına düşer; kullanıcı için kayıp yoktur. Host'a alan bilgisi konmaz.
- **AC-33.** İki ortamda da, `Content-Type: application/json` ile gönderilen boş gövde ve `{"version":`
  (yarım JSON) `422` `request.invalid_body` döner ve `field` taşımaz.
- **AC-34.** Mimari test: D2'nin karakter kümesi kodda **tek yerde** tanımlıdır (`BuildingBlocks`).
  - `src/Modules/**` altında `char.IsControl` ve `UnicodeCategory.Control` yalnız bugünkü üç yerde geçer.
    Bu üçü başka kurallardır ve izin listesindedir:
    - bağlantı hedefinin şema denetimi (`ContentRules.cs:67`, güvenlik);
    - sosyal hesap adresi (`SocialLink.cs:139`, adres biçimi);
    - harita sorgusu (`BranchMapAddress.cs:76`, kayıtlı veri için, D12).
  - Listeye yeni bir dosya eklenince test kırılır.
  - Metin kuralını uygulayan her kapı `BuildingBlocks` işlevini çağırır.
- **AC-35.** *(CLARIFY B2 ile değişti.)* İki ortamda da `DELETE /api/admin/content/pages/{id}?version=abc`
  `422` `request.invalid_body` döner ve gövde `field` taşımaz.
- **AC-36.** İki ortamda da yanıt gövdesi istisna metnini, `JsonException`, `BadHttpRequestException`,
  `System.` ya da `$.` dizelerini taşımaz.
- **AC-37.** *(CLARIFY B1 ile değişti.)* İki ortamda da:
  - `Content-Type: text/plain` ile gönderilen şube kaydetmesi bugünkü gibi `415`'tir;
  - bir JSON ucuna (şube kaydetme) Host'un gövde sınırını aşan bir gövde `413`'tür (test sınırı
    küçültülmüş bir Host'la ölçülür);
  - `/api/admin/branches/abc` bugünkü gibi `404`'tür.

  Üçünün de gövdesi `request.invalid_body` taşımaz (X5, X6).
- **AC-38.** `POST /api/leads` gövdesinde `"locale": 5` iken, iki ortamda da `422`
  `request.invalid_body` döner, `field` = `locale`.
- **AC-39.** `RouteHandlerOptions.ThrowOnBadRequest` Host'ta Production'da da `true`'dur. Ölçüm, Host'un
  hizmet sağlayıcısından okunan seçeneklerle yapılır.

### Panel arayüzü (R6, R7 · D10, D11)

- **AC-40.** Şube formu: sunucu `dealership.validation_failed` ve `address.ar` =
  `text.invalid_characters` döndüğünde hata yalnız ar adres alanının altında, panelin dilindeki
  çevrilmiş metinle görünür (tr/ar/en). Odak o alana gider. Aynı yanıtta
  `specialHours.1.from` = `special_hours.invalid_date` varsa hata, **ekranda** gövdenin 1. kaydına
  karşılık gelen satırdadır (`0027` ders 2).
- **AC-41.** Araç formu: `text.invalid_characters`, `field` `listingDescription`, `locale` `en` geldiğinde
  hata yalnız en açıklama alanında görünür. tr ve ar açıklama alanları hata taşımaz. Aynı ölçüm
  `vehicle.text_too_long` için de yapılır.
- **AC-42.** İçerik, SSS, ana sayfa metinleri, marka/model, personel ve alt metin formlarının her biri
  `text.invalid_characters`'ı kendi alanında, çevrilmiş metinle gösterir. Kodun kendisi ekranda
  görünmez. *(CLARIFY B8 ile eklendi.)* Hata metni boş değildir. Katalogda karşılığı olmayan bir kod
  geldiğinde de her form boş olmayan genel alan hatasını gösterir (içerik formu dahil).
- **AC-43.** `request.invalid_body` (`field` dolu ya da boş) geldiğinde her panel formu ve vitrinin talep
  formu genel hata satırında D10'un çevrilmiş metnini gösterir. Hiçbir alan işaretlenmez, form
  kullanılabilir kalır ve "servise ulaşılamadı" metni görünmez.
- **AC-44.** *(e2e ikizi)* Panelde şube adres alanına `"Bağdat\u0000Cad.\u000B1"` yapıştırılıp
  kaydedilince istek gövdesindeki tr adres `"Bağdat Cad.\n1"`'dir. Kaydetme başarılıdır ve form hata
  göstermez (SS1 (a)).
- **AC-45.** *(e2e ikizi)* Panelde şube adı alanına `"Kadıköy\nŞubesi\t"` yapıştırılınca alanın değeri
  `"Kadıköy Şubesi "`'dir. Kaydedilen ad `"Kadıköy Şubesi"`'dir.
- **AC-46.** *(e2e ikizi)* Tohumda tr adresi `"Moda\u0001Cad."` olan bir şube panelde açılır. Yalnız
  telefon değiştirilip kaydedilir. Kaydetme başarılıdır ve okunan adres `"Moda Cad."`'dir (tuzak 6).
- **AC-47.** Birim testi: paylaşılan temizleme işlevi D11'in her kuralını ayrı bir örnekle karşılar:
  - tek satırlıda: U+0000, U+0009, U+000A, U+000D, U+007F, U+0085 → boşluk;
  - çok satırlıda: U+000B, U+000C, U+0085 → satır sonu; U+0000 → boşluk; U+0009, U+000A korunur;
  - yarım vekil silinir;
  - U+200F, U+00A0 ve Arapça harfler korunur.
- **AC-48.** Personel ekleme ve parola değiştirme formlarının parola alanlarında temizleme yoktur:
  `"a\u0001b"` yazılınca alanın değeri aynen kalır (X1).
- **AC-49.** Panelde `check:locales` yeşildir. İki yeni kodun metni TR/AR/EN'de bütün ilgili
  kataloglarda vardır (D13).

### Kayıtlı veri (R8 · D12)

- **AC-50.** Bu kart migration eklemez. `git diff --stat main...HEAD` hiçbir `Migrations/` dosyası
  göstermez.
- **AC-51.** Tohumda tr adresi `"Moda\u0001Cad."` olan şube vitrinde bugünkü gibi okunur: galeri yanıtı
  `200`, iletişim sayfası `200`. Harita sorgusu `0028` AC-97'nin kuralıyla `Moda%20Cad.`'dir.
- **AC-52.** Aynı şubenin adresi panel dışından (API ile) aynı değerle yeniden gönderilince `422`
  `text.invalid_characters`'tır (D12'nin bedeli, ölçülür).

### Proje Yöneticisi şartlarıyla eklenenler (2026-11-29)

- **AC-53.** *(a)* İki ortamda da, şube kaydetme gövdesinde `"specialHours":"ISARET-7f3a9c"` (dizi yerine
  metin) ve talep formunda `"fullName":{"x":"ISARET-7f3a9c"}` (metin yerine nesne) iken:
  - yanıt `422 request.invalid_body`'dir;
  - gövdenin anahtar kümesi tam olarak `type`, `status`, `errorCode`, `field`, `traceId`'dir;
  - gövde `ISARET-7f3a9c` dizesini, `title`'ı ve `detail`'ı taşımaz.
  Ölçüm, bozuk JSON (`{"fullName":"ISARET-7f3a9c`) için de yapılır. *(CLARIFY B2 ile eklendi.)* Aynı ölçüm
  `DELETE /api/admin/content/pages/{id}?version=ISARET-7f3a9c` isteği için de yapılır: gövde `field` ve
  işareti taşımaz.
- **AC-54.** *(a; CLARIFY B2 ile değişti: dört istek.)* AC-53'ün dört isteği boyunca yakalanan günlük kayıtlarının hiçbiri `ISARET-7f3a9c`
  dizesini taşımaz. Ölçülen kayıtlar: bütün kategoriler, en düşük düzey `Trace`, ileti, kapsam
  değerleri ve iliştirilmiş istisnanın mesajı. Her istek için uç ve `field`'ı taşıyan en az bir kayıt
  vardır.
  *(AP-08, Proje Yöneticisi kararı, 2026-11-29:)* Trace, bütün kategoriler; `Microsoft.AspNetCore.Hosting.Diagnostics`
  yalnız uygulamanın kendi filtresiyle ölçülür. Çerçevenin istek günlüğü ("Request starting/finished") URL'yi
  sorgu dizesiyle yazar. Host bu kategoriyi her sağlayıcı için Warning'e sabitler (post-configure).
  *(QA 2 BULGU-1, Proje Yöneticisi kararı, 2026-11-29:)* Sağlayıcısız bir kod kuralı, sağlayıcıya özgü bir
  yapılandırma kuralı karşısında değerlendirilmiyordu. Testler: `Microsoft.AspNetCore` ve `Microsoft` önekleri
  (sağlayıcısız, Console'a ve yakalayıcıya özgü) Information/Trace'e çekilince istek günlüğü yazılmaz ve
  sorgudaki işaret hiçbir kayda girmez. Tam kategori adıyla (`Microsoft.AspNetCore.Hosting.Diagnostics`)
  yazılan kural bilinçli açmadır ve kayıt yazılır (`docs/deploy.md`).
- **AC-55.** *(b)* Birim testi (vitest): ar bir metin, içinde RLM, LRM, ALM, ZWJ, ZWNJ, LRI, RLI, FSI, PDI ve
  NBSP ile, tek satırlık ve çok satırlık bir alana yapıştırılır. Alanın değeri girdiyle **kod birimi
  kod birimi aynıdır** ve UTF-8 baytları da aynıdır. Aynı metnin ortasına bir U+0000 eklenince sonuç
  yalnız o konumda bir boşluk farkıyla aynıdır.
- **AC-56.** *(b)* Birim testi (vitest + Testing Library, kontrollü girdi):
  - imleç 5. konumdayken araya `"a\u0000b"` yazılınca imleç 8. konumdadır (çevirme uzunluğu
    değiştirmez);
  - imleç 5. konumdayken araya `"a\uD800b"` yapıştırılınca imleç 7. konumdadır;
  - yasak karakter içermeyen bir yazmada alanın `value`'su yeniden atanmaz ve seçim aynen kalır.
- **AC-57.** *(c)* PR, aşağıdaki tabloyu `main` (kural öncesi) ve head (kural sonrası) için ölçülmüş durum
  koduyla taşır. Her satır Host testinde de ölçülür (head'de `422`):

  | Uç | Alan | Girdi |
  |---|---|---|
  | `POST /api/admin/branches` | tr adres | `"Bağdat\u0000Cad. 1"` |
  | `POST /api/admin/branches` | tr adres | `"Bağdat \uD800Cad."` |
  | `POST /api/admin/content/pages` | tr başlık | U+0000 ve `\uD800` (iki satır) |
  | `PUT /api/admin/vehicles/{id}` | en ilan açıklaması | U+0000 ve `\uD800` (iki satır) |
  | `POST /api/leads` | `fullName` | U+0000 ve `\uD800` (iki satır) |
  | `POST /api/leads` | `message` | U+0000 ve `\uD800` (iki satır) |

  `main` sütunu tahmin değil ölçümdür. Ölçüm Production ve Development'ta ayrı yazılır.
- **AC-58.** *(d; Proje Yöneticisi kararıyla değişti, 2026-11-29: CI'da kırılgan olmasın.)* Birim testi:
  - kural işlevi 1 000 000 karakterlik, son karakteri U+0000 olan çok satırlı bir değerde
    `text.invalid_characters` döner;
  - süre, **ısınma** çağrılarından sonra **5 tekrarın medyanıyla** ölçülür ve kaba eşik **1 sn**'dir;
  - 2 000 000 karakterlik değerin medyanı 1 000 000'lik değerin medyanının 3 katını aşmaz (doğrusal
    büyüme). Oran iki medyan arasındadır, tek ölçümler arasında değil.

  Test tek koşuda tek ölçüme dayanmaz.

  *(AP-08, Proje Yöneticisi kararı, 2026-11-29, #150'nin CI'ı: medyan 3,9× ile kırıldı:)* ölçü **min / 7 tekrar**:
  oran 7 tekrarın **en küçükleri** arasındadır, her tekrar kuralı 8 kez çağırır (ölçülen süre 10 ms ölçeğinde
  kalmaz). Oran sınırı 3×, 1 sn kaba eşiği tek çağrı içindir. Başarı yolu testi aynı ölçüyü kullanır.

  *(AP-08, Proje Yöneticisi kararı, 2026-11-29, #152'nin CI'ı: min / 7 tekrarla da 3,1–3,2×:)* **oran
  kaldırıldı.** Gerekçe CI runner'ında önbellek etkisi: en küçük değerle bile 2M çağrısı ~32 ms, 1M ~10 ms;
  duvar saatiyle oran doğrusal kodda sistematik olarak 3×'e çıkıyor. AC-58'in yeni hâli **tek ölçüt, büyük
  girdide mutlak üst sınır:** 4 000 000 karakter (hata yolu ve başarı yolu), ısınmadan sonra 3 tekrarın en
  küçüğü < 1 sn. Ölçü (kuralın ilk çağrısı dahil) ayrı bir görevde koşar; 5 sn'de bitmezse test kırmızı
  verir ve asılı kalmaz. Doğrusal kural 4M'de CI'da ~40 ms sürer, O(n²) kural saatler; fark büyüklük
  mertebeleridir.
- **AC-59.** *(d)* 400 karakterlik, ortasında U+0000 bulunan tr adres (sınır 300) `422` döner ve
  `address.tr` = **`text.invalid_characters`**'tır, `branch.address_too_long` değildir. 400 karakterlik,
  yasak karaktersiz adres `branch.address_too_long`'dur.

### QA CLARIFY turuyla eklenenler (2026-11-29)

- **AC-60.** *(B2)* İki ortamda da `DELETE /api/admin/content/pages/{id}` (`version` sorgu parametresi
  yok) `422` `request.invalid_body` döner ve gövde `field` taşımaz. Sayfa silinmez.
- **AC-61.** *(B3)* İki ortamda da şube kaydetme gövdesinde `"openingHours":{"ISARET-7f3a9c":"x"}` iken
  `422` döner. Gövde ve AC-54'ün kurgusuyla yakalanan günlük kayıtları `ISARET-7f3a9c`'yi taşımaz.
  *(AP-08, QA 2 BULGU-2:)* `field` = `openingHours` (sözlükte kesilir). Tiresiz anahtarlarla da ölçülür:
  `ISARET7f3a9c` (haftalık saat), `AyseYilmaz05321234567` (şube adı), `GIZLI4242` (araç rengi ve alt metin);
  `field` kesik ve 2901 kaydı anahtarı taşımaz.
- **AC-62.** *(B3)* Birim testi: yol çeviricisi
  - `$.specialHours[0].from` → `specialHours.0.from`;
  - `$` → yok;
  - 129 karakterlik bir yol → yok;
  - `$.openingHours['a b']` ve `$.x-y` (kalıba uymayan anahtar) → yok.
  *(AP-08, QA 2 BULGU-2:)* Çevirici gövde tipiyle çalışır: `$.openingHours['a b']` → `openingHours` (sözlükte
  kesilir); `$.x-y` → yok (tipte karşılığı olmayan ilk segment); gövde tipi bilinmiyorsa → yok.
- **AC-63.** *(B5)* Şube kaydetmede tr adı `"Kadıköy Şubesi\t"` kabul edilir ve `"Kadıköy Şubesi"` saklanır.
  `" Kadıköy Şubesi\r\n"` de aynı sonucu verir.
- **AC-64.** *(B5)* İçerik sayfasında tr başlığı `"Hakkımızda\t"` kabul edilir ve saklanan değer `main`'deki
  davranışla aynıdır (`Content` dolu değeri bugün kırpmıyor, D3).
- **AC-65.** *(B6)* İki ortamda da `POST /api/identity/sessions` `loginId` = `"yonetici\u0000"` ile
  `422` döner. `identity` şemasının giriş denemeleri tablosuna satır yazılmaz, hız sınırı sayacı artmaz ve
  `500` dönmez. `loginId` = `"yonetici\uD800"` için de aynı.
  *(AP-08, Proje Yöneticisi kararı, 2026-11-29:)* "Sayaç" hesap başına kilit sayacıdır
  (`identity.login_attempts`): hesap kilidi sayacı artmaz. IP hız sınırı her isteği sayar (değişmez):
  ara katmandadır ve gövdeden önce koşar. NUL'lu istek seli de hız sınırına takılır.
- **AC-66.** *(B6)* `POST /api/newsletter/subscriptions` `email` = `"a\u0000@b.com"` ile `422` döner. Kod,
  e-postanın bugünkü biçim kodudur (D5) ya da `text.invalid_characters`'tır, `500` değildir. Abonelik
  oluşmaz.
- **AC-67.** *(B6)* İki ortamda da `GET /api/content/pages/%00x?locale=tr`, ilan detayının slug'ı `%01x` olan
  okuması, `/tr/%00` ve `/tr/cars/%00x` belgeleri `404` döner, `500` dönmez. Bu isteklerde EF Core'un
  `Microsoft.EntityFrameworkCore.Database.Command` kategorisinde komut kaydı yoktur (sorguya gidilmez).
  *(AP-08, Proje Yöneticisi kararı, 2026-11-29:)* Kestrel `%00`'ı uygulamadan önce `400` ile reddeder
  (TestServer isteği hiç kuramaz). `%00`'lı yollar için beklenen: Kestrel üzerinden `400`, `500` yok, yanıt
  gövdesinde `%00`'dan sonraki parça (`x`) yok. `%01` ile içerik ve belge yolları `404` döner ve EF komutu
  yoktur.
- **AC-68.** *(B9)* Birim testi: yalnız U+3164, yalnız U+115F, yalnız U+1160, yalnız U+FFA0, yalnız U+2800 ve
  bunların boşlukla karışımı **boştur**. Yalnız U+0301 boş değildir (D4'ün bilinçli sınırı). Host'ta tr
  adresi `"\u3164"` olan şube açma `branch.default_locale_address_required` alır.
- **AC-69.** *(B7)* Var olan `Toyota` markası varken `canonicalName` = `"Toyota\u0001"` ile marka oluşturma
  `422` `text.invalid_characters` döner. Tekillik hatası dönmez ve marka tablosunda ad araması yapılmaz
  (AC-67'nin EF kaydı ölçüsüyle).

---

## Definition of Done

- [x] Önerilen kararlar (**D1–D14**) onaylandı (Proje Yöneticisi kararı, 2026-11-29; şartlar (a)–(d) →
      AC-53–AC-59). **SS1** cevaplandı (sahip kararı, 2026-11-29: (a)).
- [x] QA CLARIFY turu işlendi (QA 1, `6662ade`, 9 bulgu → D1, D2, D3, D4, D5, D6, D8, D10; AC-60–AC-69;
      P0). *(Proje Yöneticisi kararı, 2026-11-29.)*
- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi. — 69/69; kriter → kanıt tablosu #148 gövdesinde. AP-08 notları: AC-6, AC-31, AC-32, AC-54, AC-61, AC-62, AC-65, AC-67, AC-46 e2e.
- [x] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0029-ac<n>.png`),
      boş ve hata durumları dâhil. Şube ve araç formunda alan hatasının ve genel hata satırının Arapça
      görüntüsü de var. — `docs/evidence/0029-*.png` (6 dosya).
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`). Bağlama kriterleri iki ortamda (D9). — Host 925 (Production ve Development); AC-57 önce/sonra tablosu: main'de NUL her yerde 500, head'de hepsi 422.
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok (AC-34 dahil). — Architecture 74/74 (kapanış commit'inde yeniden koşuldu).
- [x] <!-- DoD:T5 --> Yeni migration varsa yalnızca kendi şemasına dokunuyor. — bu kartta migration **yok** (C4, AC-50). — migration yok.
- [x] <!-- DoD:T6 --> Çeviri anahtarları TR/AR/EN üçünde de eklendi; eksik anahtar kontrolü yeşil. — üç küme; anahtar kapısı yeşil. Vitrine yalnız iki talep anahtarı (+232 B).
- [x] <!-- DoD:T7 --> Yeni domain terimi varsa `docs/domain.md` sözlüğüne eklendi. — yeni terim **yok**. — terim yok.
- [x] <!-- DoD:T8 --> Mimari karar verildiyse `docs/architecture.md` § Karar Defteri güncellendi (D14),
      `docs/conventions.md` § 5 ve `docs/testing.md` (D14). — Karar Defteri, `conventions.md` § 5, `testing.md`, `deploy.md` (istek günlüğü notu).
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). — `5922e5a`, CI `46248782371` + C3 `46248782400`: beş iş yeşil.
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2, head `053c776`: 4 gerçek bulgu (0/1/3) + 3 gürültü; dördü düzeltildi (`5922e5a`'ya kadar).
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. Bilerek
      değişen eski testler (§ Context tablosu) PR'da listelendi ve **çok etiketli** kaldı. Sahibin yerel
      veritabanında D6'nın metin kolonlarında yasak karakter taşıyan satırlar **salt-okur** bir sorguyla
      sayıldı ve tablo başına sayı PR'a yazıldı (D12). Sorgu veri yazmaz. *(PM şartı (c):)*
      AC-57'nin önce/sonra tablosu PR gövdesinde. — karşılanmayan kriter yok; tablo dışı kırılma yok. 5080 DB'sinde salt-okur sayım (P11): 41 kolonda yasak karakterli satır 0, olumlu denetimle. AC-57 tablosu gövdede.
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-11-29, `a7ac02a`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı. Taşımadan sonra `tests/Architecture.Tests`'in TAMAMI koşturuldu. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e a7ac02a^:specs/0029-panel-dogrulama.md` → var; #147 → `0cd4b13`. |
| **Kriter sayısı: önce → bugün** | 69 → 69 | Spec PR'ında 52 → 59 (PM şartları a–d) → 69 (CLARIFY); uygulamada sayı değişmedi, dokuz kriterin metni AP-08 ile revize edildi. |
| **Spec revizyon sayısı** | 3 | CLARIFY turu (QA 1, 9 bulgu, 0/6/3 → AC-60–69) + uygulama turunda çerçeve ölçümüyle AP-08 (AC-6, AC-54, AC-65, AC-67) + QA 2 turunda AP-08 (AC-31, AC-32, AC-54, AC-61, AC-62, AC-6). Plan turu (P0–P11) sayılmadı. |
| **Düzeltme turu sayısı** | 1 | QA 2 turu (BULGU-1…4). |
| **Dış bulgu (gerçek/gürültü)** | 4 / 3 | QA 2: 0 engelleyici / 1 önemli (istek günlüğü bastırması sağlayıcıya özgü config ile aşılıyordu; deploy.md iddiası yanlıştı) / 3 küçük (sözlük anahtarı `field`'a ve günlüğe; Content kural hatasında slug tekillik sorgusu; yasak karakterli anahtar yanıtta geri dönüyor — önceden var). |
| **Uygulama içi bulgu** | 8 | P0: çerçeve ölçümü (415/413 fırlatılmıyor, 413 yalnız Kestrel'de) · barrel temizlik kodunu vitrin girişine taşıyordu (+734 B) · Hosting.Diagnostics URL'yi sorgu dizesiyle yazıyor · yarım vekil telde STJ'de düşüyor · Kestrel `%00`'ı uygulamadan önce reddediyor · SSS düzenleyicisi reddi sessizce yutuyordu (main'de de) · şube formu hata sonrası odak taşımıyordu · AC-58 başarı yolu LOH çöpüyle 4,9× (tek geçişli Normalize). |
| **Regresyon sayısı** | 0 | Tablo dışı kırılma yok; QA 2 turunda bilerek değişen testler PM kararıyla tabloya eklendi. |
| **Kaçan hata** | **izleniyor** | Merge 2026-11-29 (`a7ac02a`). 2026-11-29: AC-58 oran testi CI'da kırılgan (#150), düzeltme #151. #151 yetmedi, #153. AC-67 günlük penceresi aralıklı, #153. |

**Bu spec'ten çıkarılan ders:**

1. **Kod günlük filtresi sağlayıcıya özgü config kuralına yenilir** (BULGU-1). .NET kural seçiminde
   sağlayıcısı eşleşen kural, sağlayıcısız `AddFilter`'dan önce gelir; `Logging:Console:LogLevel:Microsoft.AspNetCore`
   gibi bir ÖNEK bile bastırılmış kaydı açar. "Açılamaz (ölçüldü)" iddiası yalnız genel `Logging:LogLevel`
   yoluyla ölçülmüştü. Bastırma her sağlayıcı için tam kategori kuralıyla (post-configure) yapılır ve
   test sağlayıcıya özgü önekleri de dener.
2. **"İstek değeri günlüğe girmez" denetimi anahtarı da kapsar** (BULGU-2). Sözlük anahtarı istemcinin
   metnidir; kalıp (tire/boşluk) yalnız bazı değerleri durdurur. Yol, gövde tipinde olmayan ilk segmentte kesilir.
3. **Çerçevenin davranışını tasarımdan önce ölç** (P0). 415/413'ün fırlatılmadığı, 413'ün TestServer'da hiç
   olmadığı, `%00`'ın Kestrel'de düştüğü ve yarım vekilin STJ'de düştüğü ölçülünce dört kriter AP-08 ile
   gerçekle hizalandı; tahminle yazılsa testler yanlış şeyi ölçecekti.
4. **Barrel dışa aktarımı paneli vitrine taşır.** Bir bileşen panel-yalnız kod içe aktarıyorsa barrel'dan
   dışa aktarılmaz; ilk paket ölçümü head'de yapılmasa +734 B fark edilmezdi.
5. **Süre testinde oran, çöp üretimine duyarlıdır.** 2M/1M oranı LOH çöpüyle 4,9× oldu; medyandan önce
   `GC.Collect` ve tek geçişli kod.
