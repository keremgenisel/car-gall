# 0030 — Panelden alan görünürlüğü

| | |
|---|---|
| **Durum** | Tamamlandı (2026-11-29) — kararlar ve kriterler #150 → `bf94430`, uygulama #152 → `56a248f` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `VehicleCatalog` (alan ayarı yazma ucu, sürüm kolonu, okuma anında vitrin kapısı, yansıtmanın sadeleşmesi) · Frontend (panelde "Araç alanları" ekranı) · `docs/architecture.md` § 4 ve § 7 · `docs/deploy.md` |
| **Bağımlı spec'ler** | `0010b` (**C4** gizleme yansıtmada, **D21** alan defteri, **D28** vitrine taşınabilir tipler, AC-14–17) · `0016a` (**D26** parça haritasının tipli kanalı) · `0016b` (**C1** okuma tarafında ikinci eleme) · `0002` (AC-11–13) · `0001` (AC-11, AC-12, AC-24) · `frontend-003` (AC-55, DEV açık konusu a) · `0029` (**D5** hata sırası, **D8** `request.invalid_body`) · `0020` (**D23** erişim yok ekranı) · `0007` (`concurrency.lost`) · `0024` (AC-55 ilk paket tanımı) |
| **Karar bekliyor** | yok — D1–D16 Proje Yöneticisi kararı (2026-11-29, dört ek şartla: (a)–(d)); SS1–SS5 sahip kararı (2026-11-29); CLARIFY B1–B11 ve D17 Proje Yöneticisi kararı (2026-11-29). |

> **Sahip kararı (2026-11-29):** "başla". Sıra: 0030, sonra personel açılış sayfası, en sonda test bakımı.
>
> **Sahibin cevapları (2026-11-29):** SS1–SS5 hepsi önerilen seçenek (a):
> - SS1: yalnız iki alan;
> - SS2: tramer vitrinde gösterilmez;
> - SS3: kapalı alanın verisi düzenleme ekranında görünmez;
> - SS4: yalnız Yönetici;
> - SS5: yayında kalır, "eksik bilgi" işareti.
>
> **Proje Yöneticisi kararı (2026-11-29):** D1–D15 onaylandı. D8'in ayrılışı (okuma anında süzme,
> yeniden yansıtma yok) kabul edildi. Dört ek şart işlendi ve her biri bir kritere döndü:
> - **(a)** gizli ya da kapalı alanın değeri hiçbir public yüzeyde yer almaz; işaret değeriyle ölçülür ve
>   negatif kanıt istenir: D8 → **AC-68**, **AC-69**;
> - **(b)** AC-35 mimari kapısının negatif kanıtı: **AC-70**;
> - **(c)** "eksik bilgi" işareti panelde görünür ve sayılır, zorunluluk kalkınca kalkar, vitrinde hiç
>   görünmez: yeni **D16** → **AC-71**–**AC-75**;
> - **(d)** ayarı değiştiren testlerin sıra bağımlılığı bu kartta kapanır: D15 → **AC-76**, **AC-77**.
>
> Var olan numaralar değişmedi.
>
> **CLARIFY (QA 1, 2026-11-29):** 11 bulgu (0/6/5); Proje Yöneticisi kararlarıyla hepsi işlendi:
> - B1: AC-14 ve yeni AC-78 (`%00` uygulamaya ulaşmaz);
> - B2: D8.4, AC-35 ve AC-70 benzersiz üye adları;
> - B3: D17, AC-79 (ayrı Playwright projesi);
> - B4: AC-4, AC-71 ve AC-72 farkla ölçülür;
> - B5: D6 sırası, AC-80 ve AC-81;
> - B6: test tablosu;
> - B7: D9 ve D14 (`deploy.md` madde numarası);
> - B8: D7 ve AC-65;
> - B9: D7 ve AC-82;
> - B10: AC-68 kurulumu ve yüzeyleri;
> - B11: AC-83.
>
> Var olan numaralar değişmedi; yeni kriterler AC-78–83.

---

## Intent

Galeri yöneticisi, araç kaydında hangi ek bilgilerin (tramer tutarı, boyalı ve değişen parça haritası)
istendiğini ve hangilerinin ziyaretçiye gösterildiğini bugün kendisi değiştiremiyor. Bu ayar yalnız
geliştiricinin veritabanına doğrudan yazmasıyla değişiyor. Bir bilgiyi vitrinden kaldırmak ya da
kayıtta zorunlu yapmak istediğinde birini çağırması gerekiyor.

Bu iş bittiğinde yönetici panelde bir ekrandan her ek alan için iki şeyi seçer:
- alanın araç formunda **kapalı**, **isteğe bağlı** ya da **zorunlu** olması;
- alanın vitrinde **gizli** ya da **görünür** olması.

Değişiklik vitrinin bir sonraki açılışında görünür. Alanı kapatmak kayıtlı bilgiyi silmez; alan yeniden
açıldığında bilgi geri gelir. Satış danışmanı ve içerik editörü bu ekranı görmez.

---

## Requirements

- **R1.** Panelde yalnız Yöneticinin açabildiği bir "Araç alanları" ekranı vardır. Ekran, galerinin
  açıp kapatabildiği her ek alanı listeler (D1, SS1).
- **R2.** Her alan için iki seçim yapılır ve ayrı ayrı kaydedilir:
  - **form durumu:** Kapalı · İsteğe bağlı · Zorunlu;
  - **vitrin görünürlüğü:** Gizli · Görünür.

  Filtrelenebilirlik seçilmez; iki seçimden türetilir (D2).
- **R3.** Vitrinde gösterilemeyen bir alan "Görünür" yapılamaz. Ekran bunun nedenini söyler (D3, SS2).
- **R4.** Bir alanı kapatmak o alanın kayıtlı değerlerini silmez. Alan yeniden açıldığında değerler
  hem panelde hem vitrinde geri gelir (`architecture.md` § 4 kural 1).
- **R5.** Bir alanı zorunlu yapmak geriye dönük değildir:
  - yayındaki ilanlar yayında kalır;
  - değeri eksik araçlar "eksik bilgi" işareti alır;
  - zorunluluk yalnız bundan sonraki yayına almalarda uygulanır (kural 2).
- **R6.** Kaydedilen değişiklik vitrine bir sonraki istekte yansır: ilan detayı, karşılaştırma,
  favoriler ve aracın panel formu. Hiçbir ilanın yeniden kaydedilmesi ya da yayımlanması gerekmez (D8).
- **R7.** İki yönetici aynı alanı aynı anda değiştirirse ikincinin kaydı reddedilir ve ekran yeniden
  yüklemesini söyler. Sessizce üzerine yazılmaz (D7).
- **R8.** Ekran her alanda o alanda kayıtlı değeri olan araç sayısını gösterir. Böylece yönetici
  kapatmanın neyi gizlediğini bilir (D11, SS3).
- **R9.** Ekran Türkçe, İngilizce ve Arapça çalışır. Arapçada sağdan sola dizilir.

---

## Constraints

### Uyulması zorunlu

- **C1.** Yasak Listesi 38–43:
  - kapatmak silmek değildir;
  - geriye dönük doğrulama yapılmaz;
  - kullanıcı tanımlı alan yoktur;
  - gizleme frontend'e bırakılmaz;
  - çekirdek alanlar değiştirilemez;
  - alan etiketi kullanıcıdan alınmaz.
- **C2.** Yazma yetkisi yalnız Yönetici rolündedir (`architecture.md` § 4: "Yazma yetkisi yalnızca
  **Yönetici**"). Sınır sunucudadır; panelin menüyü gizlemesi ek bir nezakettir.
- **C3.** Hata gövdeleri kararlı `errorCode` taşır ve VehicleCatalog'un tek alanlı biçimindedir
  (`errorCode` + `field`). Gövde bağlama hataları `0029` **D8**'in `422 request.invalid_body`
  biçimindedir.
- **C4.** Satır kilidi (`FOR UPDATE`) yalnız `src/BuildingBlocks/Concurrency/` altında yazılabilir
  (`0007` AC-9). Bu kart satır kilidi yazmaz.
- **C5.** Panel kodu vitrinin ilk paketine girmez (`0024` AC-55 tanımı; `0029` barrel dersi).
- **C6.** Yeni migration yalnız VehicleCatalog şemasına dokunur.

### KAPSAM DIŞI

- **X1.** Bugün kodda olmayan ek alanlar: garanti, muayene, ağır hasar, kimden ve
  `architecture.md` § 4 listesindeki öbürleri. *Neden:* her biri yeni bir tip, form girdisi, çeviri ve
  vitrin kanalı demektir; alan listesi kodla ve sürümlü büyür (kural 4). SS1.
- **X2.** Tramer tutarının vitrinde gösterilmesi. *Neden:* tutar okuma modeline taşınamıyor
  (`0010b` **D28**: biçimlendirme uçta, üç dilde para). Tipli bir kanal ve vitrin bileşeni ister. SS2.
- **X3.** Kasa tipi dahil çekirdek alanların gizlenmesi ya da kapatılması. *Neden:* Yasak Listesi 42.
- **X4.** Alan sıralaması. *Neden:* sıralanacak iki alan var. Vitrinde ve formda sıra koddan gelir.
- **X5.** Kapalı alanın verisini silen eylem. *Neden:* kural 1 bunu "ayrı ve iki aşamalı onaylı bir
  eylem" diye tanımlıyor; bu kart yalnız görünürlüğü yönetir.
- **X6.** Değişiklik geçmişi ekranı ve denetim kaydı. *Neden:* `Audit` modülü yok. Değişiklik
  yapılandırılmış günlüğe yazılır (D10).
- **X7.** Açık duran vitrin sayfasının canlı güncellenmesi. *Neden:* sayfa yenilendiğinde ya da başka
  sayfaya geçildiğinde değişiklik görünür (D9). Canlı itme altyapısı yok.

---

## Context

### Bugünkü durum (kodda doğrulandı, main @ `f5cf245`)

**Ayar tablosu.**
- `vehicle_field_settings` üç satır taşıyor (`VehicleFieldSettingConfiguration.cs:24-50`):

  | Anahtar | Tür | Form durumu | Görünürlük |
  |---|---|---|---|
  | `body_type` | çekirdek | Zorunlu | Görünür |
  | `damage_record_amount` (tramer, `Amount`) | opsiyonel | Opsiyonel | Gizli |
  | `paint_change_map` (`PartMap`) | opsiyonel | Opsiyonel | Görünür |

- Sürüm kolonu yok.
- Kod tarafında iki eksen var: `FieldFormState` ve `FieldPublicVisibility` (`VehicleFormSettings.cs`).
- `IsFilterable` bir kolon değil, türetilir: `IsCore && IsOpen && IsPublic` (`VehicleFormSettings.cs:44`).
  Yani filtrelenebilir olabilen tek alan kasa tipi, o da çekirdek.
- Kart metnindeki "üç bayrak" (`FieldSettingDto`) aslında **iki ayar + bir türetilmiş değer**.

**Alan defteri.** `VehicleFieldDefinitions.cs:26-38` yalnız iki opsiyonel alan tanıyor: tramer (`Amount`)
ve parça haritası (`PartMap`). Çekirdek alanlar defterde değil.

**Okuma ucu.** `GET /api/catalog/field-settings` herkese açık ve önbellek başlığı yok
(`FieldSettingsEndpoints.cs:13`). `architecture.md` § 4 "ETag'li, agresif önbellekli" diyor ama bu hiç
uygulanmadı. Vitrin yanıtı yalnız kasa tipi ekseninin kapısı olarak okuyor (`bodyTypeOptions.ts:29`).

**Yazma yolu.** Panelde ve API'de yok. Testler ayarı veritabanında değiştiriyor (aşağıdaki tablo).

### Ayar nerede okunuyor (her çağrı her istekte tabloyu okuyor; önbellek yok)

| Yer | Ne için |
|---|---|
| `ShowcaseProjectionWriter.cs:299-306`, `ListingReadContext.cs:161-178` | Yansıtma: yalnız **açık + görünür** opsiyonel alanların değeri okuma modeline yazılıyor (`ShowcaseListingProjector.cs:78-97`). |
| `ShowcaseListingDetailQueries.cs:95-115` | Detay: parça haritası **ŞU AN** açık + görünür değilse düşüyor (`0016b` C1 ikinci eleme). |
| `ShowcaseListingDetailQueries.cs:172-180` | Detay: opsiyonel metin nitelikleri (`OptionalValues`) **eleme olmadan** basılıyor. |
| `VehicleAdminQueries.cs:123-157, 166-187, 262-268` | Panel: form alanları, araç detayında açık alanların değerleri. |
| `VehicleAdminQueries.cs:253-259`, `PublishEligibility.cs:136-146` | Panel: "eksik bilgi" işareti ve yayın kapısının zorunlu alan kümesi. |
| `UpdateVehicleCommand.cs:281-302` | Panel: kapalı alana değer yazımı reddi (`vehicle.field_closed`). |
| `ShowcaseSeeder.cs:92-93` | Gösteri tohumu: yalnız açık + görünür alanlara değer üretiyor. |

### Bilinen tuzak (`frontend-003` DEV açık konusu a)

Opsiyonel metin nitelikleri ayarı yalnız **yansıtmada** süzüyor, okumada süzmüyor:
- Alan kapatılınca değer, ilan yeniden yansıtılana kadar vitrinde kalıyor.
- Alan açılınca değer, ilan yeniden yansıtılana kadar vitrine gelmiyor.

Parça haritasında durum biraz farklı:
- Kapatma hemen yansıyor (okuma tarafında eleme var).
- Açma yine yeniden yansıtma bekliyor, çünkü gizliyken yansıtılan satırda harita `null`.

Bugün bu tuzak kimseyi ısırmıyor, çünkü ayarı değiştiren bir yol yok. Bu kart yolu açtığı anda tuzak
gerçek olur.

**`architecture.md` § 4 kural 3** zaten doğru cevabı yazıyor: "Toggle okuma modelini yeniden kurdurmaz.
Vitrin okuma modeli tüm alanları taşır; ne gösterileceği render anında ayarlardan belirlenir." Kod bu
kuraldan `0010b` **C4** ("gizleme yansıtmada") ile ayrılmıştı. D8 kuralı geri getirir.

### Filtrelenebilirlik, URL'ler ve sitemap

- Panelden filtrelenebilirlik değişemez (D2). Kasa tipi çekirdek ve kilitli; opsiyonel alanlar hiçbir
  zaman filtrelenebilir değil.
- Sitemap yalnız ilan detay adreslerini listeliyor (`ShowcaseSitemapQueries.cs:13-17`); filtre adresi
  taşımıyor.
- Kasa tipi ekseni yalnız veritabanında kapatıldığında liste daraltmasız çalışıyor (`0001` AC-12). Bu
  davranış değişmez; panelden ulaşılamaz.

### SEO

Detay sayfasının JSON-LD'si opsiyonel alan taşımıyor (`SeoHeadBuilder.cs:395-430`: ad, yıl, km, görsel,
fiyat). Sunucu tarafı başlık detay sorgusunu kullandığı için D8'in kapısı oradan da geçer. Değişiklik
gerekmez; AC-38 bunu kilitler.

### Eşzamanlılık deseni

Dealership ve Content'te desen aynı:
- `int Version` gövdede gelir;
- kolon `IsConcurrencyToken`;
- uyuşmazlık `409 concurrency.lost` (`GalleryCommands.cs:40-42`, `BranchConfiguration.cs:55`).

VehicleCatalog `ConcurrencyErrors.Lost`'u 409'a zaten eşliyor (`VehicleAdminEndpoints.cs:534`).

### Roller ve panel

- Roller: `manager`, `sales_advisor`, `content_editor`.
- Yönetici menüsü ve "erişim yok" ekranı `AdminApp.tsx:217-300`'de (`0020` D23).
- Alan adlarının panel çevirileri hazır: `vehicle.field.damage_record_amount`,
  `vehicle.field.paint_change_map` (`locales/panel/*.json:187, 413`).
- Panel API dosyası `shared/api/catalogAdmin.ts` yalnız panelden içe aktarılıyor.
- `shared/ui/index.ts` vitrinle ortak.

### Önceden var olan, ölçülmemiş bir tehlike

`KarsilastirmaAlanAyariTests` ortak test veritabanına `frontend_003_not` satırını **Açık + Görünür**
ekliyor ve silmiyor; `ShowcaseDatabase.ResetAsync` yalnız iki satırı geri kuruyor.
- Aynı koleksiyondaki `VitrinTipKapisiTests` defterde olmayan açık + görünür bir alanı "sorunlu" sayar.
- Bu yüzden sıra değişirse kırmızı verebilir.
- Ölçülmedi; D15 sıfırlamayı tohum kümesine eşitler.

### Verilen kararlar — plan turu (DEV, 2026-11-29)

R/C/AC'ye dokunmayan uygulama kararları. Bir kararı değiştiren her şey Proje Yöneticisine gider (AP-08).
Kod `main` @ `bf94430` üzerinde okundu.

- **P1 — Sürüm kolonu ve migration (D7, AC-65).**
  - Migration `AddFieldSettingVersion`: `vehicle_catalog.vehicle_field_settings.version integer NOT NULL
    DEFAULT 1`. Kolon `IsConcurrencyToken`; `HasData` üç satıra `Version = 1`.
  - Okuma modeli üyelerinin yeniden adlandırılması (P5) şema değiştirmez: kolon ve tablo adı yapılandırmada
    açıkça yazılı. Migration'ın yalnız `version` kolonunu eklediği diff'te gösterilir.
  - AC-65'in veritabanı yarısı `VehicleCatalog.Tests/Integration`'da, `IzinMetniGocuTests` deseniyle: boş
    veritabanı `IMigrator.MigrateAsync("20261118204759_AddSaleReversal")` (main'in son migration'ı) ile
    kurulur, sonra en son sürüme. Üç satırın `version` değeri 1, kolonun varsayılanı
    `information_schema.columns`'tan `1`. Şema yarısı var olan `MigrationSchemaTests` kapısıdır.
- **P2 — Yazma ucu (D4–D7, D10).** `Endpoints/FieldSettingsAdminEndpoints.cs`, `AdminSurface.ManagerPolicy`.
  - Gövde `record FieldSettingBody(string? FormState, string? PublicVisibility, int? Version)`. Kodlar `string?`
    bağlanır: `"Closed"` bağlanır ve kural kapısında `422` olur, `42` STJ'de düşer ve `request.invalid_body`
    olur. Böylece D6.1 çerçevenin kendi sırasıdır (AC-18, AC-80).
  - İşleyicide sıra: defter araması (bellek, ordinal) → `formState` → `publicVisibility` → kanal (P3) →
    satır okuma ve sürüm karşılaştırması (`version ?? 0`) → değer karşılaştırması → kayıt. Sürüm uyuşmazlığı
    elle `409`; yarışta kaybeden `DbUpdateConcurrencyException` → `ConcurrencyErrors.Lost`.
  - `CatalogProblems`'e `field_setting.not_found` → `404` satırı (AC-81).
  - Günlük: tek `Information`, `"{FieldKey} {OldFormState}/{OldVisibility} → {NewFormState}/{NewVisibility}
    {StaffId}"`. Değişiklik yoksa yazılmaz.
  - Okuma ucu aynı dosyada. `vehiclesWithValue`: `vehicle_optional_field_values` üzerinde anahtar başına tek
    `GROUP BY` sayımı, arşiv dahil.
- **P3 — Vitrin kanalı tek fonksiyon (D3, AC-67).** `VehicleFieldDefinitions.HasShowcaseChannel(FieldValueKind)`
  → `LocalizedText or PartMap`. Çağıranlar: yazma ucu, okuma ucunun `canBePublic`'i, `VitrinTipKapisiTests`.
- **P4 — Okuma anında kapı (D8.1–D8.3, D8.5).**
  - Projektör `publicOptionalFieldKeys`'i, `ListingReadContext` `PublicFieldKeys`'i bırakır. Taşınabilir tipin
    her değeri yazılır; `Amount` yine inmez.
  - Detay sorgusu ayar tablosunu bir kez okur → açık + görünür anahtar kümesi. Hem `attributes`'ın opsiyonel
    nitelikleri hem `paintChangeMap` bu kümeden geçer; satırı olmayan anahtar kümede yoktur.
  - Tohum (`ShowcaseSeeder`) yalnız `IsOpen`'a bakar.
- **P5 — Mimari kapı ve SQL araması (D8.4, AC-35, AC-70).** `Architecture.Tests/OkumaModeliKapisiTests.cs`.
  - Yöntem: kaynak Roslyn'le (`Microsoft.CodeAnalysis.CSharp`, yalnız `Architecture.Tests`'e) ayrıştırılır.
    Yorumlar trivia olduğu için kendiliğinden sayılmaz; satır başı `//` sezgisine gerek kalmaz.
  - **Ad araması:** `UnfilteredOptionalValues` ve `UnfilteredPaintChangeMap` tanımlayıcı belirteçleri.
  - **SQL araması:** her dize belirteci (düz, `@`, ham `"""`, interpolasyonun metin parçaları).
    `showcase_listing_optional_values` geçen her dize ihlaldir. `paint_change_map` geçen dize, onu kapsayan en
    yakın deyim (`StatementSyntax`; alan başlatıcısında üye bildirimi) içinde `showcase_listings` geçen bir dize
    de varsa ihlaldir. Bu, D8.4'ün "aynı ifadede"sidir: `VehicleFieldKeys.PaintChangeMap = "paint_change_map"`
    deyiminde tablo adı yok, yanlış pozitif vermez.
  - Bilinen sınır (kapının yorumunda yazılır): SQL iki ayrı deyimde parça parça kurulursa kapı görmez.
  - Migration dosyaları (`/Migrations/`) muaf. İhlal dosya adıyla söylenir.
  - *(Proje Yöneticisi kararı, 2026-11-29:)* tanımlayan `Infrastructure/ReadModel/ShowcaseListing.cs`
    dördüncü izinli yerdir, yalnız üye tanımı için (`PropertyDeclarationSyntax.Identifier`); aynı dosyada adı
    okuyan bir `IdentifierNameSyntax` ihlaldir (AC-35 AP-08 notu).
  - *(Proje Yöneticisi kararı:)* paket yalnız `Architecture.Tests`'e, sürüm sabit ve SDK'nın Roslyn'iyle
    uyumlu (MIT, üretim bağımlılığı değil). `testing.md`'ye bir satır; derleme süresi farkı yerelde ve CI'da
    PR'a yazılır.
  - Reddedilen yöntem: `CodeLines` + `;` ile deyim bölme. Paket gerektirmez, ama dize içindeki `;` deyimi
    böler ve tablo ile kolon ayrı parçaya düşerse ihlal görünmez.
- **P6 — Önbellek (D9).** Üç uç `Cache-Control: no-store` yazar; liste ucu dokunulmaz. `deploy.md` madde 7,
  duman testi 8; atıf taraması `grep -rn "madde 7\|duman" docs/`.
- **P7 — Eksik bilgi sayısı (D16).** `GetSummaryAsync` zorunlu küme boşsa sayımı atlar (0). Doluysa evrendeki
  araçların opsiyonel değer anahtarları çekilir ve `PublishEligibility.MissingRequiredFields` ile sayılır; rozet
  aynı fonksiyondan. Bugünkü özetin "dar projeksiyon, galeri ölçeği" gerekçesiyle aynı.
- **P8 — Test yalıtımı (D15, AC-76, AC-77).**
  - `ShowcaseDatabase.ResetSettingsAsync`: tohumda olmayan satırları siler, üç tohum satırını değer ve
    `version = 1` ile geri kurar. `ResetAsync` onu çağırır.
  - AC-76 kapısı `Architecture.Tests`'te. "Yazan dosya": `tests/` altında `VehicleFieldSettings` ile birlikte
    `Add`/`Remove`/`ExecuteUpdate`/`ExecuteDelete`/`SaveChanges` ya da `vehicle_field_settings` ile birlikte
    `INSERT`/`UPDATE`/`DELETE` geçen dosya. Şart: aynı dosyada bir `finally` bloğu içinde `ResetSettingsAsync`
    (Roslyn ile blok içinde aranır) ya da kendi veritabanını kuran kurulum (dosyada boş veritabanı kuran
    yardımcının çağrısı; adı uygulamada belirlenir ve kapıda tek listede yazılır).
  - AC-77 `vitrin-veritabani` koleksiyonunda tek test.
- **P9 — Ortak ayar e2e projesi (D17, AC-79).**
  - Ad `ortak-ayar`. Dosyalar `frontend/e2e/ortak-ayar/*.spec.ts`; `testMatch: /ortak-ayar\/.*\.spec\.ts$/`.
  - `mobil` ve `masaustu` aynı deseni `testIgnore`'a alır (mobil'in kanıt deseniyle birlikte dizi).
  - `use: devices['Desktop Chrome']`, `workers: 1` (Playwright 1.63 proje başına destekliyor),
    `dependencies: ['mobil', 'masaustu']`.
  - Bedel: Playwright bağımlı projeyi, bağımlılıklardan biri düşerse **koşturmaz**. Kırmızı bir koşuda bu üç
    test atlanmış görünür; koşu zaten kırmızıdır.
  - Her dosyanın `afterAll`'ı ayarı uçtan, okunan güncel sürümle tohuma döndürür.
- **P10 — AC-83 kapısının yeri: `Architecture.Tests`.** Node betiği reddedildi: zorunlu kapı yalnız Backend
  işi. `YayinlanmisParolaTests` `frontend/e2e`'yi zaten tarıyor.
  - Yazan dosya: `frontend/e2e/**/*.ts` içinde `field-settings` ile birlikte `'PUT'`/`"PUT"`/`.put(`, ya da
    `vehicle_field_settings` ile birlikte `INSERT`/`UPDATE`/`DELETE` (harfe duyarsız).
  - Şart: dosya `e2e/ortak-ayar/` altında. İhlal dosya adıyla söylenir.
  - Aynı dosyada AC-79'un yapı yarısı: `playwright.config.ts` metninde `ortak-ayar` projesi, `workers: 1`,
    `dependencies`'te öbür proje adlarının hepsi ve öbür projelerin `testIgnore`'unda desen.
- **P11 — Kestrel ve iki ortam (AC-14, AC-15, AC-18, AC-78).** `Host.Tests`'te `0029`'un `BaglamaOrtami`'yla:
  Production/Development istemcileri, EF komut sayımı (AC-15: `vehicle_field_settings` için 0) ve
  `KestrelZiyaretci`. AC-78 Kestrel'li Host'ta (TestServer değil), Yönetici oturumuyla, günlük yakalayıcıyla.
  Etiketi [E]; ölçü Kestrel'li Host'ta yapılır (Proje Yöneticisi notu).
- **P12 — Panel (D11–D13).** `features/catalog/admin/FieldSettingsPage.tsx` (tembel rota), API
  `shared/api/catalogAdmin.ts`'te. `shared/ui/index.ts`'e ve `shared/api/catalog.ts`'e ekleme yok; bileşenler
  doğrudan yoldan içe aktarılır (`0029` barrel dersi). İlk paket head commit'te ölçülür.
- **P13 — Ölçümler.**
  - AC-31: aynı Host testi `main`'in temiz bir worktree'sinde koşar (kırmızı), head'de yeşil; çıktı PR'da.
  - D8 geçiş sayımı: 5132'nin veritabanında ve *(Proje Yöneticisi kararı)* 5080'in veritabanında
    `default_transaction_read_only` + `BEGIN READ ONLY` oturumunda yalnız `SELECT` (0029 P11 deseni). Veri
    yazılmaz; sonuç PR'a.
  - Süre ölçen test yok. Yazılırsa `0029` AC-58 dersi: en küçük değer, büyük boy.
- **P14 — Tam e2e:** `mobil` + `masaustu` + `ortak-ayar`, koşular arası ≥ 40 sn.

- **QA 2 turu (Proje Yöneticisi kararı, 2026-11-29): kapılar genişledi.** Ürün davranışı değişmedi.
  - **P8 / AC-76 (BULGU-1):** "yazma" artık şunları da kapsıyor:
    - alıcı zincirinde `VehicleFieldSettings` geçen EF yazma çağrısı (`Where(...).ExecuteUpdateAsync` dahil);
    - ayar tipini anan dosyada `Update`/`UpdateRange`/`Attach…` ve `Entry(...)…CurrentValue`;
    - `field-settings` dizesiyle birlikte her biçimde HTTP PUT.
    - Muafiyet yalnız adı listede olan yardımcının çağrısıdır (`TazeVeritabaniAsync`); `CREATE DATABASE` dizesi muaf saymaz. Kapının kendi klasörü (`tests/Architecture.Tests/`) taranmaz.
  - **P10 / AC-83 (BULGU-2):** PUT harfe duyarsız ve şablon dizgiyi kapsıyor; `ortak-ayar/ayar` içe aktaran dosya ayar yazan sayılıyor.
  - **P5 / AC-35 (BULGU-3):**
    - iki üye adı dize içinde de aranıyor (`Include("…")`, `EF.Property<T>(…, "…")`);
    - ham SQL araması harfe duyarsız;
    - `showcase_listings` ile aynı deyimde `SELECT *` / `SELECT l.*` ihlal sayılıyor (izin listesi dışında bugün kullanım yok).
  - **AC-67 (BULGU-4):** `VitrinKanaliKapisiTests`. `LocalizedText` ile `PartMap`'i birlikte sayan `or` örüntüsü ya da `||` ifadesi yalnız `VehicleFieldDefinitions.HasShowcaseChannel`'da geçebilir. `IsLocaleSafeAtRest` ile ayrışma riski iki yerde yorumda yazılı.

### Uygulama planı

1. Plan (bu bölüm).
2. Migration, sürüm, kanal fonksiyonu (P1, P3); AC-65 testi.
3. Uçlar ve Host testleri (P2, P6, P11). Test yalıtımı (P8).
4. Okuma anında kapı ve bilerek değişen testler (P4); mimari kapı (P5) ve negatif kanıtlar.
5. Eksik bilgi sayısı (P7).
6. Panel ekranı, çeviriler, vitest (P12).
7. e2e projesi ve kapısı (P9, P10); e2e; ölçümler (P13); belgeler (D14); ilk paket.

---

## Verilen kararlar

> Onay bekliyor (Proje Yöneticisi). Her kararın **gerekçe**si ve **bedel**i yazılıdır.

**D1 — Ayarlanabilir alanlar kod defterinden gelir.**

Ekran ve yazma ucu yalnız `VehicleFieldDefinitions` defterindeki opsiyonel alanları tanır; bugün bunlar
tramer ve parça haritası (SS1).
- Çekirdek alanlar listede yoktur.
- Defterde olmayan anahtar (`body_type` dahil) yazma ucunda `404 field_setting.not_found` döner.
- Anahtar kontrolü bellekte yapılır, veritabanına gitmeden.
- Yeni alan = yeni kart: defter girdisi + migration tohumu + form girdisi + çeviri.

*Gerekçe:* kural 4 ve Yasak Listesi 40, 42. Çekirdek alan bir ayar kaynağı değildir. Ona özel bir "kilitli"
hata kodu, hiçbir ekranın ulaşamayacağı bir kod olurdu.

*Bedel:* `0001` AC-12'nin "kasa tipi gizli" durumu yalnız veritabanından kurulabilir olarak kalır.

**D2 — İki eksen yazılır, filtrelenebilirlik türetilir.**

Yazma ucu yalnız `formState` ve `publicVisibility` alır. `isFilterable` yazılamaz:
- gövdede gelirse yok sayılır;
- `0029` **D8** bilinmeyen üyeyi reddetmiyor; bugünkü bağlama davranışı korunur.

Sonuç: bu kartta hiçbir panel işlemi filtrelenebilirliği değiştirmez. Liste eksenleri, `?bodyType=`
adresleri ve sitemap etkilenmez (AC-36, AC-37).

*Gerekçe:* `architecture.md` § 4: "Filtre üçüncü eksen değildir, türetilir." `VehicleFormSettings.cs:44`
bunu zaten kodluyor.

*Bedel:* yok. Kart metninin "filtrelenebilirlik kapanınca" sorusu bu kartta doğmaz; cevabı Context'te.

**D3 — Eksenler arası kurallar.**

| Durum | Kural |
|---|---|
| Kapalı + Görünür | **Saklanabilir.** Etkisi Kapalı ile aynı (vitrinde yok, formda yok). Görünürlük seçimi korunur: alan yeniden açıldığında önceki görünürlükle döner. Panel Kapalı iken görünürlük seçimini devre dışı gösterir ve "Alan kapalıyken vitrinde görünmez" der. |
| Zorunlu + Gizli | Serbest: galeri bilgiyi zorunlu toplar ama göstermez (§ 4 "ikinci eksen gereklidir"). |
| Vitrin kanalı olmayan alan + Görünür | **Reddedilir:** `422 field_setting.public_unsupported`, `field: "publicVisibility"`. Bugün tramer (`Amount`). |
| Kanalı olmayan alan + Gizli, herhangi bir form durumu | Serbest. |

Bir alanın vitrin kanalı olup olmadığını **tek fonksiyon** söyler. Projektörün taşıdığı tipler
`LocalizedText` ve `PartMap`'tir (D28 + D26). Bu fonksiyonu üç yer kullanır:
- yazma ucu;
- okuma ucunun `canBePublic` alanı;
- `VitrinTipKapisiTests`.

*Gerekçe:* kanalı olmayan bir alanı Görünür yapmak sessiz bir yalandır; ayar "görünür" der, vitrin hiçbir
şey göstermez. `VitrinTipKapisiTests` bugün bu durumu yalnız tohumda yakalıyor, panel ise onu çalışma
anında üretebilir.

*Bedel:* tramer bu kartta vitrine açılamaz (SS2, X2).

**D4 — Uçlar ve gövde.**

`GET /api/admin/catalog/field-settings` (Yönetici) → `200`:

```json
{ "fields": [ { "fieldKey": "damage_record_amount", "kind": "Amount",
               "formState": "optional", "publicVisibility": "hidden",
               "canBePublic": false, "vehiclesWithValue": 3, "version": 1 }, … ] }
```

- Sıra: `fieldKey` ordinal.
- `kind`: defterin tip adı; mevcut `vehicle-fields` ucuyla aynı (`ToString()`).
- `vehiclesWithValue`: o alanda değeri olan araç sayısı. Arşivdekiler dahil, çünkü kapatma onların
  verisini de gizler.

`PUT /api/admin/catalog/field-settings/{fieldKey}` (Yönetici), gövde
`{ "formState": "…", "publicVisibility": "…", "version": n }` → `200` ve tek satırın aynı şekli
(yeni `version` ile).

- Kodlar küçük harf: `closed|optional|required`, `hidden|visible`. Harfe duyarlı.
- Herkese açık `GET /api/catalog/field-settings`'in şekli **değişmez**.

*Gerekçe:*
- Satır başına uç: iki alan birbirinden bağımsızdır. Tek gövdeli toplu kayıt, birinin çakışmasında
  öbürünü de düşürürdü.
- Kodlar: Yasak Listesi 22, kod saklanır ve uçta çevrilir.

*Bedel:* iki alanı değiştiren yönetici iki kez kaydeder.

**D5 — Yetki.**

- İki uç `AdminSurface.ManagerPolicy` taşır. Satış danışmanı ve içerik editörü `403` alır; oturumsuz
  istek `401`.
- Panelde menü bağlantısı yalnız Yöneticiye basılır.
- Doğrudan adres açılırsa `0020` **D23**'ün "erişim yok" ekranı gösterilir ve istek hiç gitmez (SS4).

*Gerekçe:* C2.

*Bedel:* yok.

**D6 — Doğrulama ve hata sırası.**

Kapılar şu sırada çalışır ve ilk düşen kapı yanıtı belirler:

1. Gövde bağlanamıyor (tip uyuşmazlığı, bozuk JSON) → `422 request.invalid_body` (`0029` D8). Bu kapı
   Minimal API'nin bağlama aşamasındadır ve işleyiciden önce çalışır. Bu yüzden ilk sıradadır
   (CLARIFY B5).
2. Rota anahtarı defterde değil → `404 field_setting.not_found`. Bellekte, veritabanından önce.
   - Denetim karakteri taşıyan anahtar da buraya düşer; `500` olmaz.
   - `field_setting.not_found` `CatalogProblems`'e açık bir `404` satırıyla girer. Satır olmazsa varsayılan
     kol onu `422` yapar.
   - **`%00` uygulamaya ulaşmaz:** Kestrel yolu işleyiciye hiç vermeden `400` döner (CLARIFY B1, ölçüldü).
     Bu yalnız Kestrel'li bir Host'ta ölçülebilir; `TestServer` yalancı yeşil verir (AC-78).
3. `formState` yok, `null` ya da üç koddan biri değil → `422 field_setting.invalid_form_state`,
   `field: "formState"`.
4. `publicVisibility` yok, `null` ya da iki koddan biri değil → `422 field_setting.invalid_visibility`,
   `field: "publicVisibility"`.
5. Kanalsız alan + `visible` → `422 field_setting.public_unsupported` (D3).
6. Sürüm uyuşmuyor → `409 concurrency.lost`. Bu ilk veritabanı kapısıdır ve değer karşılaştırmasından
   **önce** gelir: değerler aynı ama sürüm bayatsa da `409` (CLARIFY B9, AC-82).
7. Değerler kayıtlı olanla aynı → `200`, değişiklik yok (D7).

Ek kurallar:
- `version` yoksa `0` sayılır ve 6. kapıya düşer. Dealership'in `VersionBody` davranışıyla aynı.
- **`0029` metin kuralı:** gövdede serbest metin yok. İki kod alanı `0029` **D5**'in "biçim alanları kendi
  kodlarını korur" sınıfındadır.

*Gerekçe:*
- Bellekte yapılan denetimler veritabanından önce gelir (`0029` D5). Gövde bağlama çerçevenin doğal
  sırası olduğu için en önde kalır.
- Kural gereği red (`422`) eşzamanlılık kaybından (`409`) ayrıdır (`ConcurrencyErrors` belgesi).

*Bedel:* yok.

**D7 — Satır başına sürüm.**

- Migration `vehicle_field_settings`'e `version integer NOT NULL DEFAULT 1` ekler; kolon
  `IsConcurrencyToken`.
- `HasData` üç tohum satırına `Version = 1` yazar. Model anlık görüntüsü ile migration'ın varsayılanı aynı
  değeri söyler (CLARIFY B8).
- Gerçek değişiklik sürümü 1 artırır.
- **Değişiklik yok** (iki değer aynı, sürüm doğru) → `200`, sürüm artmaz, günlük yazılmaz.
- Değerler aynı ama sürüm bayat → `409`. Sürüm kapısı değer karşılaştırmasından önce gelir (D6.6).
- Doğru sürümle iki eşzamanlı kayıttan tam biri `200`, öbürü `409` alır. Okuma ile yazma arasında
  yarışan iki istek için de bu geçerlidir (`DbUpdateConcurrencyException` → `concurrency.lost`).

*Gerekçe:* Dealership/Content deseni. `FOR UPDATE` gerekmez (C4).

*Bedel:* bir migration.

**D8 — Vitrine yansıma: okuma anında kapı, yeniden yansıtma yok.**

1. **Yansıtma** artık görünürlüğe bakmaz. Vitrine taşınabilir **her** opsiyonel değeri okuma modeline
   yazar:
   - `LocalizedText` → `UnfilteredOptionalValues`;
   - `PartMap` → `UnfilteredPaintChangeMap`.

   `publicOptionalFieldKeys` parametresi ve `ListingReadContext.PublicFieldKeys` kalkar. Taşınamaz tipler
   (tramer dahil) okuma modeline yine **inmez** (D28 değişmez).
2. **Detay sorgusu** her istekte ayar tablosunu bir kez okur ve yalnız **açık + görünür** alanların
   değerini yanıta koyar. Bu hem `attributes`'taki opsiyonel nitelikler hem `paintChangeMap` için
   geçerlidir; tek küme, tek sorgu. Ayar satırı olmayan anahtar gizli sayılır.
3. Karşılaştırma, favoriler ve SEO başlığı detay sorgusundan okur; kapı onlara da uygulanır.
   - Liste kartı opsiyonel değer taşımaz.
4. **Mimari kapı (CLARIFY B2).** Okuma modelinin iki üyesi benzersiz adlara taşınır:
   `UnfilteredOptionalValues` ve `UnfilteredPaintChangeMap`. Ad hem kapının arayabileceği tek bir dizedir,
   hem de okuyana "süzülmemiş" der. `OptionalValues`/`PaintChangeMap` adları yazma modelinde ve DTO'larda
   da geçtiği için aranamazdı.

   Bu adlar yalnız şu üç yerde geçebilir:
   - `Application/Projection/`;
   - `Application/Detail/ShowcaseListingDetailQueries.cs`;
   - `Infrastructure/Configurations/ShowcaseListingConfiguration.cs`.

   Kapı ham SQL'i de tarar: `showcase_listing_optional_values` tablo adı izin listesi dışında geçmez.

   `paint_change_map` hem okuma modeli kolonunun hem alan anahtarının adı. Bu yüzden SQL araması yalnız
   tablo bağlamında yapılır (`showcase_listings` ile aynı ifadede). Nasıl yapılacağı **plan kararıdır**:
   - düz `grep` alan anahtarını yakalar ve yanlış pozitif verir;
   - kapının kendi yorumunda yöntem yazılır.

   Migration dosyaları muaftır. Yeni bir okuyucu kapıyı atlayamaz (AC-35, AC-70).
5. Gösteri tohumu (`ShowcaseSeeder.cs:92`) değer üretirken görünürlüğe bakmaz, yalnız alanın açık
   olmasına bakar.

*Gerekçe:*
- `architecture.md` § 4 kural 3'ün kendisi.
- Değişiklik bir sonraki istekte iki yönde de görünür. Kapatma hemen gizler, açma hemen gösterir.
- Yeniden yansıtma olmadığı için eşzamanlı bir araç düzenlemesiyle yarış da yoktur.
- Okuma maliyeti: ayar tablosunda üç satır, istek başına bir sorgu. Parça haritası için bugün zaten
  ödeniyor; D8 onu iki alana genişletir, sorgu sayısı artmaz.

*Reddedilen seçenek — kaydetmede bütün ilanları yeniden yansıtmak:*
- Kaydetme ilan sayısıyla büyür; her ilan şube adı ve medya okuması ister.
- Eşzamanlı bir araç düzenlemesi eski ayarla okuyup yeni yansıtmanın üzerine yazabilir. Açılan alan o
  ilanda görünmez ve kimse fark etmez.
- Bu yarışı kapatmak her yansıtma yoluna kilit gerektirir; C4 buna izin vermez.

*Bedel:*
- `0010b` **C4** ve `0016a` **D26**'nın "gizli alanın değeri okuma modeline hiç inmez" ilkesi değişir.
  Okuma modeli (iç tablo, public değil) gizli alanın değerini taşır.
- Public yanıt taşımaz. Yasak Listesi 41 korunur: gizleme Catalog'un sorgu tarafında, frontend'de değil.
- Bilerek değişen testler aşağıdaki tabloda: iki davranış değişikliği, üç imza ya da kurulum değişikliği.
- Karar Defteri'ne girer (D14).

*Geçiş:* bugün okuma modelinde değeri eksik kalmış satır yalnız bir yoldan oluşabilir: parça haritası
veritabanında gizlenmişken yansıtılmış ilan. Panelde böyle bir yol yoktu. Migration veri taşımaz:
- DoD'ta salt-okunur bir sayım koşulur: araçta harita var, yayındaki satırda yok.
- Sayım sıfır değilse tek seferlik yeniden yansıtmaya Proje Yöneticisi karar verir.

**D9 — Önbellek ve CDN.**

- Üç okuma ucu `Cache-Control: no-store` yazar:
  - herkese açık `GET /api/catalog/field-settings`;
  - `GET /api/catalog/showcase-listings/{slug}` (detay);
  - `GET /api/admin/catalog/field-settings`.
- ETag yok.
- Liste ucu değişmez: opsiyonel değer taşımıyor.
- Açık duran sayfa canlı güncellenmez. Yenileme ya da gezinme yeni değeri getirir (X7).
- `docs/deploy.md`'ye yeni madde 7: ters vekil ya da CDN bu iki vitrin yolunu kenarda önbelleğe almaz.
  - Madde 5 ile aynı biçim.
  - Duman testinden **önce** gelir; duman testi 8'e kayar (CLARIFY B7).
  - Duman testine atıf yapan başka belge varsa numara güncellenir.

*Gerekçe:*
- Uygulamada önbellek katmanı yok; değişikliği geciktirebilecek tek şey öndeki bir kenar önbelleği.
- `architecture.md` § 4'ün "agresif önbellekli" cümlesi hiç uygulanmadı. Uygulansaydı ayar değişikliği
  önbellek süresince görünmezdi.

*Bedel:* öndeki bir CDN detay okumalarını önbelleğe alamaz. Bugün de almıyor; detayda başlık yok ve
`Last-Modified` olmadığı için tarayıcı sezgisel önbellek de yapmıyor.

**D10 — Olay yok, günlük var.**

- `VehicleFormSettingsChanged` yayılmaz. § 4'ün saydığı üç abonenin hiçbiri yok:
  - `Audit` modülü yok;
  - önbellek yok (D9);
  - JSON-LD opsiyonel alan taşımıyor.
- Gerçek değişiklik `Information` seviyesinde bir yapılandırılmış günlük kaydı yazar: `fieldKey`, eski ve
  yeni `formState`/`publicVisibility`, `staffId`. Kişisel veri yok.

*Gerekçe:* abonesi olmayan olay ölü koddur. Yayıncının abone bilmesi de yasak (Yasak 18).

*Bedel:* § 4'ün API maddesi güncellenir (D14).

**D11 — Panel ekranı.**

Yönetici menüsünde "Araç alanları" bağlantısı (`AdminView` `field-settings`). Ekranda alan başına bir
kart var.

Kartın içeriği:
- **Ad:** mevcut `vehicle.field.*` çevirisi.
- **"Araç formunda"** `fieldset`: üç radyo, Kapalı · İsteğe bağlı · Zorunlu.
- **"Vitrinde"** `fieldset`: iki radyo, Gizli · Görünür.
  - `canBePublic` `false` ise iki radyo devre dışıdır ve açıklama gösterilir: "Bu bilgi vitrinde
    gösterilemez."
  - Form durumu Kapalı ise yine devre dışıdır ve açıklama gösterilir: "Alan kapalıyken vitrinde görünmez."
  - Seçili değer korunur.
- **Bilgi satırı:** "{count, plural, …} araçta kayıtlı değer var. Kapatmak bu değerleri silmez." ICU
  çoğul.
- **Zorunlu seçiliyken ek satır:** "Zorunluluk yalnız bundan sonraki yayına almalarda uygulanır;
  yayındaki ilanlar yayında kalır."
- **"Kaydet":** seçim kayıtlı değerden farklı değilse devre dışı. Kaydederken düğme meşgul.

Kaydetme sonuçları:

| Sonuç | Davranış |
|---|---|
| Başarı | Canlı bölgede "Kaydedildi". Kartın sürümü yanıttan güncellenir. |
| `409` | Kartta "Bu ayar başka bir oturumda değişti." ve "Yeniden yükle" düğmesi. Düğme listeyi yeniden okur; seçim sunucudakine döner. |
| `422` ya da `request.invalid_body` | Kartın genel hata satırı, koda göre çeviri. Bilinmeyen kod genel metne düşer. |

Ekran durumları:
- **Yükleniyor:** iki kart iskeleti.
- **Hata:** `ErrorState` ve "Yeniden dene".
- **Boş:** `EmptyState` (savunma; bugün ulaşılamaz).

*Gerekçe:*
- `fieldset`/`legend` radyo grubunun erişilebilir adıdır.
- Kart başına kaydet D4'ün satır başına ucuyla eşleşir.

*Bedel:* yok.

**D12 — İlk paket.**

- Yeni dosyalar `features/catalog/admin/` altında. Panel API fonksiyonları `shared/api/catalogAdmin.ts`
  içinde.
- `shared/ui/index.ts`'e ve `shared/api/catalog.ts`'e yeni dışa aktarım yok.
- Vitrin ilk paketi `0024` AC-55 tanımıyla ölçülür. JS ve CSS gzip farkı main'e göre **≤ +16 B**; bu pay
  yalnız parça adı karması içindir.
- Girişte `/api/admin/catalog/field-settings` dizesi geçmez.

*Gerekçe:* `0029`'da `PanelField` barrel üzerinden girişe +452 B taşıdı. Vitrin bu kartta değişmiyor.

*Bedel:* yok.

**D13 — Çeviriler.**

- Panel kataloğuna (tr/en/ar) eklenir: ekran başlığı, menü, iki `legend`, beş seçenek, üç açıklama,
  bilgi satırı (ICU çoğul), zorunlu notu, araç listesinin eksik bilgi sayı satırı (D16), kaydet, kaydedildi, 409 metni, yeniden yükle ve üç `422` kodu.
- Vitrin kataloğu değişmez.

**D14 — Belgeler.**

- **`architecture.md` § 4:**
  - kural 3'ün yanına "`0030` D8 ile uygulanır" notu;
  - API maddesinde "ETag'li, agresif önbellekli" yerine `no-store` (D9);
  - "`VehicleFormSettingsChanged` yayar" yerine D10;
  - yazma ucu satırı (D4).
- **§ 7 Karar Defteri:** "Okuma modeli tüm taşınabilir opsiyonel değerleri taşır; görünürlük detay
  sorgusunda uygulanır (`0030` D8; `0010b` C4'ten ayrılış)."
- **`deploy.md`:** yeni madde 7 (D9), duman testi madde 8.
- **`testing.md` § 3:** ortak ayarı değiştiren e2e'lerin ayrı projesi (D17).
- **`conventions.md` § 5:** üç yeni hata kodu.

**D15 — Testlerde ayar kurulumu.**

- Ayarı veritabanında değiştiren eski testler kurulum olarak **kalır**. Doğrudan ayar yazmak bir test
  için meşru kurulumdur; davranışın kendisi yeni uç testleriyle ölçülür.
- `ShowcaseDatabase.ResetAsync` ayar tablosunu **tohum kümesine eşitler**:
  - tohumda olmayan satırları siler;
  - üç tohum satırını (tramer dahil) form durumu, görünürlük ve `version = 1` ile geri kurar.
- Panel uçlarını ölçen yeni Host testleri ayarı **uçtan** değiştirir.

**Şart (d) — yalıtım:** ayarı değiştiren her test kendi sonunda tohuma döner: `finally` içinde
`ResetSettingsAsync`, assert patlasa da çalışır. Bunun tek alternatifi kendi veritabanını kuran yalıtılmış
bir kurulumdur. `KarsilastirmaAlanAyariTests`'in eklediği `frontend_003_not` satırı test sonunda
silinir. Ters sıranın ölçüsü AC-77'dedir.

*Gerekçe:* Context'teki ölçülmemiş tehlike. Yeni sürüm kolonu da sıfırlanmazsa sonraki testin `version`
beklentisi kayar.

*Bedel:* yok.

**D16 — "Eksik bilgi" sayılır (şart c, SS5).**

- Panel araç listesinin özeti (`VehicleAdminSummaryDto`) `missingRequiredInfoCount` taşır. Sayılan araç
  kümesi `translationIncompleteCount` ile aynıdır: `includeArchived` bayrağına uyar ve sayfadan
  bağımsızdır (`0010b` AC-23 deseni).
- Hesap var olan tek kuraldan (`PublishEligibility.MissingRequiredFields`) gelir; araç başına rozet
  (`hasMissingRequiredInfo`) ile sayı aynı kümeden çıkar.
- Liste ekranı sayıyı, çeviri eksik sayısının yanında ICU çoğullu bir satırla gösterir. Sayı 0 iken satır
  basılmaz.
- Vitrin bu işareti hiçbir yüzeyde taşımaz. Public sözleşmelerde böyle bir alan yok ve eklenmez.

*Gerekçe:* SS5 "yayında kalır, işaret alır" dedi. Sayı olmadan yönetici bir alanı zorunlu yapmanın kaç
aracı etkilediğini göremez.

*Bedel:* panel sözleşmesine bir alan, panel kataloğuna bir anahtar.

**D17 — Ortak ayarı değiştiren e2e'ler ayrı Playwright projesinde (CLARIFY B3, B11).**

- AC-61, AC-62 ve AC-75 tüm yığının paylaştığı ayarı değiştirir. Öbür e2e'lerle paralel koşarlarsa onların
  gördüğü vitrini değiştirirler.
- Bu yüzden `playwright.config.ts`'e yeni bir proje eklenir (adı plan kararı, ör. `ortak-ayar`):
  - yalnız masaüstü cihazı;
  - `workers: 1`;
  - `dependencies` ile öbür projelerin **hepsinden sonra** koşar.
- Öbür projeler bu dosyaları `testIgnore` ile dışarıda bırakır.
- Projedeki her dosya ayarı `afterAll`/`finally` içinde **uçtan** tohuma döndürür: tramer Opsiyonel +
  Gizli, parça haritası Opsiyonel + Görünür. Tohuma dönüş, okunan güncel sürümle yapılır.
- **Kapı (B11):** `frontend/e2e/` altında alan ayarı yazan (`field-settings` ucuna `PUT` gönderen ya da
  `vehicle_field_settings`'e SQL yazan) her dosya bu projenin `testMatch`'inde olmalıdır. Kapının yeri
  plan kararıdır: Architecture.Tests'te açık yol okuması ya da bir Node betiği.
- `docs/testing.md` § 3'e kural olarak yazılır: "ortak ayarı değiştiren e2e ayrı projede, en sonda, tek
  işçiyle".

*Gerekçe:* D15'in Host'taki yalıtımının e2e eşi. Paralel koşan e2e ortak durumu bozarsa hata başka bir
testte görünür ve kaynağı bulunamaz (`e2e-ardisik-kosu-kilitler` dersi).

*Bedel:* e2e koşusu bu üç test kadar uzar; masaüstü dışında koşmazlar.

---

## Sahibe sorular

> Sade dille, her birinde öneri var. Cevaplanana kadar öneri geçerli sayılır ve D'ler ona göre yazıldı.

**SS1 — Panelden hangi alanlar açılıp kapanabilsin?**

Bugün sistemde iki ek bilgi var: tramer tutarı ve boyalı/değişen parça haritası. Marka, model, yıl, km,
fiyat, kasa tipi gibi temel bilgiler her zaman açık kalır.
- **(a) Öneri:** şimdilik bu iki alan. Garanti, muayene tarihi, ağır hasar kaydı gibi öbür bilgiler
  istenirse her biri ayrı bir iş olarak eklenir. Her biri için form, çeviri ve vitrin görünümü
  hazırlamak gerekir.
- (b) Bu işte birkaç yeni alan da eklensin. Hangileri? İş büyür ve gecikir.

**SS2 — Tramer tutarı vitrinde gösterilebilsin mi?**

Bugün tramer yalnız panelde kayıtlı; vitrinde hiç gösterilmiyor ve gösterecek bir bölüm yok.
- **(a) Öneri:** bu işte hayır. Ekranda tramer için "vitrinde göster" seçeneği kapalı olur ve nedeni
  yazar. Gösterilmesi istenirse ayrı iş: tutarın üç dilde para olarak gösterilmesi gerekiyor.
- (b) Evet, bu işe eklensin. Bu kartın boyutu yaklaşık iki katına çıkar.

**SS3 — Kapatılan bir alanın kayıtlı bilgisi araç düzenleme ekranında görünmeye devam etsin mi?**

Bilgi hiçbir durumda silinmez.
- **(a) Öneri:** bugünkü gibi görünmesin. Alan açılınca bilgi olduğu gibi geri gelir. Ayar ekranı her
  alanda "N araçta kayıtlı değer var" yazar; böylece neyin gizlendiği bilinir.
- (b) Kapalı alanın bilgisi düzenleme ekranında salt okunur olarak görünsün. Ek iş, ama personel eski
  bilgiye bakabilir.

**SS4 — Bu ayarları kim değiştirebilsin?**

- **(a) Öneri:** yalnız Yönetici. Satış danışmanı ve içerik editörü ekranı görmez.
- (b) Satış danışmanı da değiştirebilsin. Bir danışman tüm vitrini etkileyen bir ayarı değiştirmiş
  olur.

**SS5 — Bir alan "zorunlu" yapıldığında, o bilgisi eksik olup zaten yayında olan ilanlar ne olsun?**

- **(a) Öneri:** yayında kalsınlar, panelde "eksik bilgi" işareti alsınlar. Zorunluluk yalnız yeni yayına
  almalarda uygulanır. Bu sistemin baştan beri kuralı ve bir ayar değişikliğinin vitrindeki ilanları
  birden kaldırmasını önler.
- (b) Yayından kalksınlar. Ayarın bir tıkla vitrini boşaltabilmesi demek; önermiyorum.

---

## Bilerek değişecek eski testler

> Kod taranarak çıkarıldı (`grep VehicleFieldSettings|vehicle_field_settings|field-settings`,
> `tests/` + `frontend/src` + `frontend/e2e`). Host satırları için e2e ikizi arandı.

| Test | Bugün | 0030'dan sonra | Neden | e2e ikizi |
|---|---|---|---|---|
| `ParcaHaritasiTests.cs:410-432` `Yansitir_YalnizPublicIken_TipliKanala` | Gizliyken yeniden yansıtılan satırda harita `null` (okuma modeli) | Gizliyken okuma modelinde harita **VAR**, detay yanıtında **YOK**. Test adı ve assert değişir. | D8 (`0016a` D26'dan ayrılış) | yok (`parca-haritasi.spec.ts` ayarı değiştirmiyor) |
| `DetayTests.cs:103-114` `0002/AC-11` `Gosterilir_AcikVePublicOpsiyonelAlan` | Okuma modeline ayar satırı olmayan `warranty_status` yazılıyor, detay gösteriyor | Kurulum `warranty_status` için **Opsiyonel + Görünür** bir ayar satırı da ekler. Assert aynı. | D8.2: ayar satırı olmayan anahtar gizli sayılır | yok |
| `DetayTests.cs:116-126` `0002/AC-13` | Yorum: "Gizli alanın değeri okuma modeline HİÇ yazılmaz (C4)" | Assert aynı; yorum D8'e göre düzeltilir | D8 | yok |
| `KarsilastirmaAlanAyariTests.cs:27-52` `frontend-003/AC-55 (a)` | Kapatıp **yeniden yansıtınca** YOK | Assert aynı. Ara bir assert eklenir: kapattıktan sonra yansıtmadan da YOK, açtıktan sonra yansıtmadan da VAR. Başlıktaki "yeniden yansıtılınca" düşer. Test sonunda `finally` içinde `frontend_003_not` silinir ve tohuma dönülür. | D8 (frontend-003 DEV açık konusu a kapanır), D15 (d) | `favoriler.spec.ts`/karşılaştırma e2e ayar değiştirmiyor; değişmez |
| `VitrinGaleriVeHaritaTests.cs:258-313` `0016b/AC-16`, `AC-17`, `AC-19` | Yansıtmadan önce ve sonra iki eleme ölçülüyor; AC-19 açınca yeniden yansıtıyor | **Değişmez**, hepsi yeşil kalır. AC-19'un yeniden yansıtması artık gereksiz ama zararsız. | — | yok |
| `ShowcaseDatabase.cs:53-76` `ResetAsync` | İki satırı geri kuruyor | Tohum kümesine eşitler; ayrıca `ResetSettingsAsync` olarak testlerin `finally` bloğundan çağrılır (D15, AC-76) | D15 | — |
| `FieldSettingsEndpointTests.cs:13-92` `0001/AC-11, 24, 12` | Herkese açık uç; AC-12 kasa tipini veritabanında gizliyor | **Değişmez.** Yanıt şekli aynı; `Cache-Control` assert etmiyor. | D2, D4 | `daraltma.spec.ts:119`, `evidence.spec.ts:26` yanıtı taklit ediyor; değişmez |
| `DetayEndpointTests.cs:75-91` `0002/AC-12, 13` | Tramer detayda yok | **Değişmez** (tramer okuma modeline yine inmez) | D8.1 | `detay.spec.ts` değişmez |
| `YonetimListesiTests.cs:252-350` `0010b/AC-16, 14, 17` · `AracDuzenlemeTests.cs:278-430` `0010b/AC-13, 15, 17` · `ParcaHaritasiTests.cs:34-75, 80-99, 265-282, 324-361` | Ayar veritabanında değiştiriliyor; panel formu, eksik bilgi, kapalı alan reddi | **Değişmez** (D15: kurulum olarak kalır) | — | `arac-duzenleme.spec.ts` ayar değiştirmiyor |
| `VitrinTipKapisiTests.cs:26-55` | Tipleri elle sayıyor (`LocalizedText or PartMap`) | Aynı fonksiyonu (D3) çağırır; assert aynı | D3 tek kaynak | — |
| `SeedYazmaModeliTests.cs:100-122` `0016a/AC-34` | Tohum üç haritalı ilan üretiyor | **Değişmez** (harita tohumda Görünür) | D8.5 | — |
| `SemaKurulumTests.cs:132` | Herkese açık uç `2xx` | **Değişmez** | — | — |
| Vitest: `HomePage`, `HomeCatalog`, `ShowcaseListPage`, `ListeEksenleri`, `MarkaEkseni`, `ComparePage`, `AnaSayfaMetinleri`, `BultenBolumu` (`fieldSettings` taklidi) | Herkese açık yanıtı taklit ediyor | **Değişmez** (şekil aynı) | D4 | — |
| `ProjectionTests.cs:33, 70, 82, 96, 111` | `ShowcaseListingProjector.Project(…, PublicAlanYok)` altı parametreyle çağrılıyor | Çağrı imzası değişir: `publicOptionalFieldKeys` parametresi kalkar. Assert'ler aynı. | D8.1 | — |
| `TopluEylemTests.cs:372` `0012c/D56` | `ListingReadContext` altı argümanla kuruluyor (ilk ikisi zorunlu ve public alan kümeleri) | Kurucu değişir: public alan kümesi (ikinci argüman) kalkar. Assert aynı. | D8.1 | — |
| `VehicleListPage.test.tsx:239` `0010b/AC-23` | Özet taklidi `{totalCount, translationIncompleteCount}` | Taklide `missingRequiredInfoCount` eklenir (tip zorunlu). Assert aynı. | D16 | — |
| `YonetimListesiTests.cs:238, 245` `0010b/AC-23` · `YonetimListesiArsivTests.cs:75` | Özetin `TotalCount` ve `TranslationIncompleteCount` değerleri | **Değişmez**: yeni alan bu assert'lere dokunmaz. | D16 | — |
| `AdminApp.test.tsx` | Yönetici menüsü | Yeni bağlantı **eklenir**; mevcut assert'ler menüyü tam liste olarak saymıyor (doğrulandı) | D11 | `admin.spec.ts` menüyü saymıyor |
| *(uygulama, AP-08)* `ParcaHaritasiTests.cs` `0016a/AC-2` | Eski şemayı EF varlığıyla okuyor | Eski şema ham SQL ile okunur; varlık artık D7'nin `version` kolonunu eşliyor ve o kolon o migration'da yok. Assert aynı. | D7 | — |
| *(uygulama, AP-08)* `ParcaHaritasiTests`, `VitrinGaleriVeHaritaTests`, `YonetimListesiTests`, `AracDuzenlemeTests`, `FieldSettingsEndpointTests` | `finally` ayarı elle geri kuruyor | `finally` `ResetSettingsAsync`'i çağırır (AC-76 kapısı). Assert aynı. | D15 (d) | — |
| *(uygulama, AP-08)* `ShowcaseListingBuilder.cs`, `SeedYazmaModeliTests.cs:115` | `OptionalValues` / `PaintChangeMap` üyeleri | Yeni adlar (`UnfilteredOptionalValues`, `UnfilteredPaintChangeMap`). Assert aynı. | D8.4 | — |
| *(uygulama, AP-08)* `VitrinTipKapisiTests` | `[Fact]` adsız | Denetim `SorunlularAsync`'e çıkar (AC-77 aynı denetimi çağırır); `DisplayName` eklenir. | D3, D15 | — |

---

## Acceptance Criteria

> Test türü köşeli parantezde: **[H]** Host/uç testi (gerçek Postgres; ortam açıkça kurulur, `0029` D9),
> **[U]** uygulama/entegrasyon, **[A]** mimari test, **[V]** vitest, **[E]** e2e, **[Ö]** ölçüm (PR'da).

### Okuma ucu ve yetki

- **AC-1. [H]** Yönetici oturumuyla `GET /api/admin/catalog/field-settings` `200` döner. `fields` tam
  olarak iki eleman taşır: `damage_record_amount` ve `paint_change_map`, bu sırayla.
- **AC-2. [H]** AC-1'in yanıtında `body_type` yoktur.
- **AC-3. [H]** Tohum kurulumunda tramer `{kind:"Amount", formState:"optional",
  publicVisibility:"hidden", canBePublic:false, version:1}`, parça haritası
  `{kind:"PartMap", formState:"optional", publicVisibility:"visible", canBePublic:true, version:1}` taşır.
- **AC-4. [H]** Önce `vehiclesWithValue` okunur. Ardından parça haritası olan iki araç ve tramer değeri
  olan bir **arşivlenmiş** araç eklenir. Yeni değer parça haritası için **önceki + 2**, tramer için
  **önceki + 1** olur. Ölçüm farkladır, mutlak sayı değil (CLARIFY B4).
- **AC-5. [H]** Satış danışmanı ve içerik editörü oturumuyla iki uç da `403` döner. Oturumsuz istek `401`
  döner.
- **AC-6. [H]** Satış danışmanının `PUT` denemesinden sonra ayar satırı ve sürümü değişmemiştir.

### Yazma ucu: mutlu yol

- **AC-7. [H]** Parça haritası `{formState:"closed", publicVisibility:"visible", version:1}` ile kaydedilir:
  - yanıt `200`;
  - yanıt `{formState:"closed", publicVisibility:"visible", version:2}`;
  - ardından `GET` aynı değerleri döner.
- **AC-8. [H]** Tramer `{formState:"required", publicVisibility:"hidden"}` ile kaydedilir ve `200` döner.
- **AC-9. [H]** Kayıtlı değerle aynı gövde doğru sürümle gönderilir: `200`, sürüm artmaz, günlükte
  değişiklik kaydı yoktur.
- **AC-10. [H]** AC-7'den sonra herkese açık `GET /api/catalog/field-settings` parça haritası için
  `isOpen:false, isPublic:true, isFilterable:false` döner. Şekil değişmemiştir; anahtar kümesi
  `{fieldKey,isOpen,isPublic,isFilterable}`.
- **AC-11. [H]** Gerçek bir değişiklik tek bir `Information` günlük kaydı yazar. Kayıt `fieldKey`, eski ve
  yeni iki değeri ve `staffId`'yi taşır; günlük metninde oturum çerezi ve parola alanı geçmez.

### Yazma ucu: hata yolu ve sıra

- **AC-12. [H]** `PUT …/field-settings/body_type` geçerli bir gövdeyle `404`
  `errorCode:"field_setting.not_found"` döner ve `body_type` satırı değişmez.
- **AC-13. [H]** `PUT …/field-settings/warranty_status` (defterde yok) `404 field_setting.not_found`
  döner.
- **AC-14. [H]** Rota anahtarı `%0A`, `%1F` ya da `%E2%80%8B` taşıyan istek `404 field_setting.not_found`
  döner, `500` dönmez. Production ve Development'ta ayrı ayrı ölçülür. `%00` bu kriterde **yoktur**:
  Kestrel `400` döner ve istek uygulamaya ulaşmaz. Ölçüsü AC-78'de (CLARIFY B1).
- **AC-15. [H]** Defterde olmayan anahtarla gelen istek veritabanına gitmeden düşer. Sayan bir sorgu
  dinleyicisiyle ölçülür: `vehicle_field_settings` için sorgu sayısı 0.
- **AC-16. [H]** `formState:"Closed"` (büyük harf), `"kapali"`, `null` ve anahtarın hiç olmaması ayrı ayrı
  `422 field_setting.invalid_form_state` ve `field:"formState"` döner.
- **AC-17. [H]** `publicVisibility:"Visible"`, `"shown"`, `null` ve yokluk ayrı ayrı
  `422 field_setting.invalid_visibility` ve `field:"publicVisibility"` döner.
- **AC-18. [H]** `formState:42` (sayı) `422 errorCode:"request.invalid_body"` döner. Production ve
  Development'ta ayrı ayrı ölçülür (`0029` D8).
- **AC-19. [H]** Tramer `{formState:"optional", publicVisibility:"visible"}` ile `422
  field_setting.public_unsupported` ve `field:"publicVisibility"` döner; satır değişmez.
- **AC-20. [H]** Tramer `{formState:"closed", publicVisibility:"visible"}` de AC-19'un yanıtını alır. Kural
  form durumundan bağımsızdır.
- **AC-21. [H]** Geçersiz `formState` ve geçersiz `publicVisibility` aynı gövdede geldiğinde yanıt
  `invalid_form_state`'tir (D6 sırası).
- **AC-22. [H]** Tramere `{formState:"bogus", publicVisibility:"visible"}` gönderilir; yanıt
  `invalid_form_state`'tir, `public_unsupported` değil.
- **AC-23. [H]** Geçersiz `formState` ve bayat sürüm aynı gövdede geldiğinde yanıt `422`'dir, `409`
  değil.
- **AC-24. [H]** `isFilterable:true` taşıyan geçerli bir gövde `200` döner. Herkese açık uç parça haritası
  için `isFilterable:false` döndürmeye devam eder.

### Eşzamanlılık

- **AC-25. [H]** `version:1` ile kayıt başarılı olduktan sonra yine `version:1` ile gelen kayıt `409
  errorCode:"concurrency.lost"` döner ve ilk kaydın değerleri korunur.
- **AC-26. [H]** `version` anahtarı olmayan gövde `409 concurrency.lost` döner.
- **AC-27. [H]** Aynı alana `version:1` ile, bariyerle aynı anda iki farklı kayıt gönderilir. Tam biri
  `200`, öbürü `409` alır ve son sürüm `2` olur (`paralel-test-bariyer`).
- **AC-28. [H]** Tramerin sürümü parça haritasının kaydından etkilenmez: parça haritası kaydedildikten
  sonra tramer `version:1` ile kaydedilebilir.

### Vitrine yansıma (D8)

> AC-29–34 ilanı **yeniden yansıtmadan** ölçülür. Ayar uçtan değişir; ilan, araç ve yayın durumu
> arada dokunulmaz.

- **AC-29. [H]** Parça haritalı ve yayında bir ilanda harita Gizli yapıldıktan sonraki ilk detay
  okumasında `paintChangeMap` anahtarı yoktur.
- **AC-30. [H]** AC-29'dan sonra harita yeniden Görünür yapıldığında ilk detay okuması aynı 13 çifti C10
  sırasıyla taşır.
- **AC-31. [H]** Harita **Gizli iken** yayına alınan bir ilan, harita Görünür yapıldığında ilk detay
  okumasında haritayı taşır. Bugün bu durumda harita `null` kalıyor; ölçüm main'de kırmızı, head'de yeşil.
- **AC-32. [U]** `LocalizedText` tipli bir test alanı (Opsiyonel + Görünür) ilanın `attributes`'ında
  görünür. Alan veritabanında Gizli yapıldığında, yeniden yansıtmadan, sonraki detay okumasında o anahtarı
  taşıyan nitelik yoktur.
- **AC-33. [U]** AC-32'nin alanı Kapalı + Görünür'e çekildiğinde de nitelik yoktur. Yeniden Opsiyonel +
  Görünür yapıldığında, yeniden yansıtmadan, aynı metinle geri gelir.
- **AC-34. [U]** Ayar tablosunda satırı olmayan bir anahtarın okuma modelindeki değeri detay yanıtında
  bulunmaz.
- **AC-35. [A]** `src/` altında `UnfilteredOptionalValues` ve `UnfilteredPaintChangeMap` adları yalnız D8.4'ün üç
  yerinde geçer:
  - `Application/Projection/`;
  - `ShowcaseListingDetailQueries.cs`;
  - `ShowcaseListingConfiguration.cs`.

  Ham SQL'de `showcase_listing_optional_values` tablo adı ve tablo bağlamındaki `paint_change_map`
  kolonu da yalnız bu yerlerde ve migration'larda geçer. Yorum satırları sayılmaz.

  *(AP-08, Proje Yöneticisi kararı, 2026-11-29, plan turu:)* üyeleri **tanımlayan**
  `Infrastructure/ReadModel/ShowcaseListing.cs` dördüncü izinli yerdir, ama yalnız üye tanımı için: o dosyada
  iki adı okuyan bir ifade de ihlaldir. Negatif kanıt (AC-70'e ek): aynı dosyaya okuyan bir satır eklenince
  kapı kırmızı verir.
- **AC-36. [H]** Parça haritası Kapalı, Gizli ve Görünür hâllerinde herkese açık `field-settings`
  `body_type` için `isFilterable:true` döndürmeye devam eder ve `?bodyType=sedan` liste sonucu üç
  hâlde aynıdır.
- **AC-37. [H]** AC-36'nın üç hâlinde sitemap dizini ve dil başına sitemap'ler aynı adres kümesini
  döner.
- **AC-38. [H]** AC-29'un ilanında detay sayfasının sunucu tarafı başlığındaki JSON-LD, harita Görünür ve
  Gizli iken aynıdır ve `paint` dizesini hiçbir hâlde taşımaz.
- **AC-39. [H]** Tramer değeri olan bir ilan yansıtıldıktan sonra okuma modelinde ve detay yanıtında
  `damage_record_amount` yoktur (D8.1: taşınamaz tip inmez).
- **AC-40. [U]** Harita Gizli iken yansıtılan ilanın okuma modeli satırında harita **vardır**. Bilerek
  değişen davranış; tablo satırı 1.

### Panel formu ve yayın kapısı

- **AC-41. [H]** Parça haritası uçtan Kapalı yapıldıktan sonra `GET /api/admin/vehicle-fields` onu
  listelemez. Haritası kayıtlı aracın panel detayı haritayı taşımaz.
- **AC-42. [H]** AC-41'den sonra alan uçtan yeniden Opsiyonel yapıldığında panel detayı aynı 13 çifti
  döner. Kapatmak silmedi; R4.
- **AC-43. [H]** Parça haritası uçtan Zorunlu yapıldığında, haritası olmayan ve zaten **yayında** olan
  ilan yayında kalır ve detayı `200` döner.
- **AC-44. [H]** AC-43'ün aracı panel listesinde "eksik bilgi" işareti taşır.
- **AC-45. [H]** AC-43'ten sonra haritası olmayan **taslak** bir ilan yayına alınmak istendiğinde
  `PublishErrors.RequiredField` ile reddedilir ve `fields` `paint_change_map` taşır.

### Önbellek

- **AC-46. [H]** Herkese açık `field-settings`, ilan detayı ve panel `field-settings` yanıtları
  `Cache-Control: no-store` taşır. Hiçbiri `ETag` taşımaz.
- **AC-47. [H]** Vitrin liste yanıtının `Cache-Control` başlığı main ile aynıdır: bugün yok.

### Panel ekranı

- **AC-48. [V]** Yönetici oturumunda menüde "Araç alanları" bağlantısı vardır. Satış danışmanı ve
  içerik editörü oturumunda yoktur.
- **AC-49. [V]** Satış danışmanı `/admin/field-settings` adresini doğrudan açtığında `admin-no-access`
  görünür ve `field-settings` isteği hiç gitmez.
- **AC-50. [V]** Yükleniyor durumunda iki kart iskeleti görünür. Okuma hatasında `ErrorState` ve
  "Yeniden dene" görünür; "Yeniden dene" isteği tekrar gönderir.
- **AC-51. [V]** Her kartta iki `fieldset` vardır ve her biri adını `legend`'dan alır: "Araç formunda" ve
  "Vitrinde". Form durumu üç, görünürlük iki radyo taşır.
- **AC-52. [V]** `canBePublic:false` olan tramerin görünürlük radyoları devre dışıdır ve "Bu bilgi vitrinde
  gösterilemez." açıklaması `aria-describedby` ile gruba bağlıdır.
- **AC-53. [V]** Parça haritasında "Kapalı" seçildiğinde görünürlük radyoları devre dışı olur ve "Alan
  kapalıyken vitrinde görünmez." görünür. Seçili görünürlük değişmez. Kaydedilen gövde
  `publicVisibility:"visible"` taşır.
- **AC-54. [V]** Bilgi satırı `vehiclesWithValue` 0, 1 ve 2 için tr/en/ar'da ICU çoğuluyla doğru biçimi
  basar. Arapçada 2 için çift biçimi kullanılır.
- **AC-55. [V]** "Zorunlu" seçildiğinde zorunluluk notu görünür. Başka seçime geçince kaybolur.
- **AC-56. [V]** Seçim kayıtlı değerle aynıyken "Kaydet" devre dışıdır. Bir radyo değişince etkinleşir,
  geri alınınca yeniden devre dışı olur.
- **AC-57. [V]** Başarılı kayıttan sonra canlı bölgede "Kaydedildi" görünür. Aynı kartın ikinci kaydı
  yanıttaki yeni `version`'ı gönderir.
- **AC-58. [V]** `409` yanıtında kartta 409 metni ve "Yeniden yükle" görünür. "Yeniden yükle" listeyi
  yeniden okur ve seçimi sunucu değerine döndürür.
- **AC-59. [V]** `422 field_setting.public_unsupported`, `invalid_form_state` ve `request.invalid_body`
  her biri kartın genel hata satırında kendi çevirisiyle görünür. Bilinmeyen bir kod genel hata metnine
  düşer.
- **AC-60. [V]** Bir kartın hatası öbür kartta görünmez. Bir kartın kaydı öbür kartın seçimini
  sıfırlamaz.
- **AC-61. [E]** Gerçek yığında Yönetici parça haritasını panelden Gizli yapar. Vitrinde haritalı bir
  ilanın detay sayfası yenilendiğinde harita bölümü yoktur. Panelden Görünür yapılıp yenilendiğinde
  bölüm geri gelir. Arada ilan kaydedilmez.
- **AC-62. [E]** AC-61'in ekranı panel dili `ar` iken sağdan sola dizilir: kartın hesaplanan
  `direction` değeri `rtl`'dir ve radyo düğmesi etiketinin satır başı tarafındadır (Range ile ölçülür,
  `blok-kutu-hizayi-olcmez`). Görsel kanıt vardır.

  *(AP-08, Proje Yöneticisi kararı, 2026-11-29:)* yön ve yerleşim gerçek; dil belge etiketinden. e2e
  panel belgesinin `<html lang dir>`'ini `ar`/`rtl`'ye çevirir, gerçek Arapça hesap kurmaz. Etiketin
  sunucuda Arapça tercihli Yöneticiye `lang="ar" dir="rtl"` basıldığını Host testi ölçer
  (`AlanAyariZinciriTests.Basar_PanelBelgesi_PersonelinDiliyle`).

### İlk paket ve belgeler

- **AC-63. [Ö]** Vitrin ilk paketi (`0024` AC-55 tanımı) head'de main'e göre JS ve CSS gzip olarak
  **≤ +16 B** büyür. Ölçüm PR'da head commit'te alınır.
- **AC-64. [Ö]** Vitrin giriş JS dosyasında `/api/admin/catalog/field-settings` ve "Araç alanları"
  dizeleri 0 kez geçer.
- **AC-65. [A]** Yeni migration yalnız VehicleCatalog şemasına dokunur ve `version` kolonunu
  `DEFAULT 1` ile ekler. Var olan üç satır migration sonrası `version = 1` taşır.
  - Bu ölçüm **main'in şemasından** migrate edilmiş bir veritabanında yapılır: önce main'in migration'ları
    uygulanır, sonra yenisi. Sıfırdan kurulan veritabanı yetmez, çünkü orada değeri `HasData` yazar
    (CLARIFY B8).
  - `HasData` satırları da `Version = 1` taşır.
- **AC-66. [V]** Panel kataloğunda D13'ün anahtarları tr/en/ar üçünde de vardır; eksik anahtar
  kontrolü yeşildir.
- **AC-67. [A]** Vitrin kanalı kararı tek fonksiyondadır. `VitrinTipKapisiTests` ve yazma ucu aynı
  fonksiyonu çağırır; `VitrinTipKapisiTests` dosyasında `FieldValueKind.LocalizedText or` deseni
  geçmez.

### Ek şartlar (Proje Yöneticisi, 2026-11-29)

- **AC-68. [H]** **(a) Gizlilik, işaret değeriyle.**

  Kurulum yolu (CLARIFY B10):
  - Değerler **yazma modeline** yazılır: araç düzenleme komutu ya da `Vehicle.SetOptionalFieldValue`.
  - İlan projektörden geçerek yansıtılır. Okuma modeline doğrudan yazmak **yasaktır**; öyle kurulan bir
    test yansıtmanın sızdırdığını ölçemez.
  - Defterde `LocalizedText` tipli gerçek bir alan yok. Bu yüzden işaretler iki gerçek alanla kurulur:
    - parça haritası: `right_rear_door` = `replaced`, öbür 12 parça `original`; işaretler
      `right_rear_door` ve `paintChangeMap` dizeleri;
    - tramer tutarı: `987654`.
  - İlan yayında, favoriye ve karşılaştırmaya alınabilir.

  Parça haritası (i) Opsiyonel + Gizli ve (ii) Kapalı + Görünür hâllerinde işaretler şu yüzeylerin
  hiçbirinde geçmez:
  - detay JSON'u;
  - liste JSON'u, `GET /api/catalog/featured-listings` JSON'u ve `GET /api/catalog/showcase-brands`
    JSON'u;
  - ilan detayı, liste, ana sayfa, karşılaştırma (`?listing=` ile o ilan) ve favoriler belgelerinin
    sunucu HTML'i: başlık, açıklama, OG etiketleri, JSON-LD ve belgeye gömülü her `<script>`/`<meta>`;
  - sitemap dizini ve dil başına sitemap'ler.

  Ölçüm her yanıtın ham gövdesinde ordinal dize aramasıdır. Pozitif kontrol: parça haritası Opsiyonel +
  Görünür iken `right_rear_door` detay JSON'unda geçer (ölçüm işareti görebiliyor). Tramer işareti üç hâlde
  de hiçbir yüzeyde geçmez.
- **AC-69. [H]** AC-68'in negatif kanıtı: detay sorgusundaki görünürlük süzmesi (D8.2) geçici olarak
  kaldırılınca AC-68 (i) kırmızı verir. Sabotaj ve kırmızı çıktı PR'da.
- **AC-70. [A]** **(b)** AC-35'in negatif kanıtı: `src/` altında üçüncü bir dosyaya (ör.
  `ShowcaseListingQueries.cs`) `UnfilteredOptionalValues` okuyan geçici bir satır eklenince AC-35 kırmızı
  verir ve o dosyayı adıyla söyler. Aynı ölçüm `showcase_listing_optional_values` geçen geçici bir ham SQL
  satırıyla da yapılır. Aynı satır yorum içindeyken kapı yeşil kalır. Sabotaj, çıktı
  ve geri alındıktan sonraki yeşil koşu PR'da.
- **AC-71. [H]** **(c)** Parça haritası uçtan Zorunlu yapıldığında, haritası olmayan iki araç (biri
  yayında) panel listesinde `hasMissingRequiredInfo:true` taşır. Özetin `missingRequiredInfoCount` değeri
  değişiklikten önce okunan değerin **+ 2** fazlasıdır ve sayfa boyutu 1 iken de aynıdır. Ölçüm farkladır
  (CLARIFY B4).

  *(AP-08, Proje Yöneticisi kararı, 2026-11-29:)* senaryo kendi veritabanında koşar
  (`EksikBilgiZinciriTests`); B4'ün "ya fark ya yalıtılmış kurulum" seçeneğinin ikincisidir. Ortak
  veritabanında başka testlerin haritasız araçları da sayılır, fark ölçüsü gerekmez.
- **AC-72. [H]** AC-71'den sonra alan uçtan Opsiyonel yapıldığında iki araç `hasMissingRequiredInfo:false`
  taşır ve `missingRequiredInfoCount` AC-71'den önce okunan değere döner. Araçların hiçbiri kaydedilmez.
- **AC-73. [H]** AC-71'in hâlinde yayındaki ilanın detay JSON'u, liste JSON'u ve detay belgesinin sunucu
  HTML'i ayar Opsiyonel iken alınan yanıtlarla bayt bayt aynıdır. `missing`, `required` ve `eksik`
  dizeleri bu yanıtlarda geçmez.
- **AC-74. [V]** Panel listesi `missingRequiredInfoCount` 0, 1 ve 2 için tr/en/ar'da ICU çoğullu sayı
  satırını basar; 0 iken satır yoktur.
- **AC-75. [E]** Gerçek yığında Yönetici parça haritasını panelden Zorunlu yapar:
  - araç listesinde haritasız aracın satırında "eksik bilgi" rozeti ve sayı satırı görünür;
  - aynı aracın vitrin detay sayfasında "eksik" metni yoktur ve sayfa `200` açılır;
  - alan panelden Opsiyonel yapılınca rozet ve sayı satırı kalkar;
  - test sonunda ayar tohuma döner.
- **AC-76. [A]** **(d)** `tests/` altında `VehicleFieldSettings`'e ya da `vehicle_field_settings`'e yazan
  her test dosyası tohuma dönüşü bir `finally` bloğunda çağırır (`ResetSettingsAsync`) ya da kendi
  veritabanını kurar. Kapı dosyayı adıyla söyler. `ShowcaseDatabase.cs` muaftır.
- **AC-77. [U]** **(d) Ters sıra.** Aynı ortak veritabanında, tek bir test içinde, önce
  `KarsilastirmaAlanAyariTests`'in senaryosu (tohuma dönüşüyle) koşar, ardından `VitrinTipKapisiTests`'in
  denetimi (D3 fonksiyonu) çağrılır; denetim yeşildir. Negatif kanıt: senaryonun tohuma dönüşü
  kaldırılınca denetim `frontend_003_not`'u adıyla söyleyerek kırmızı verir. PR, `vitrin-veritabani`
  koleksiyonunun tam koşusunu da bir kez daha raporlar.

### CLARIFY (QA 1, 2026-11-29)

- **AC-78. [E]** **(B1)** Kestrel'li gerçek Host'ta (e2e yığını; `TestServer` değil)
  `PUT /api/admin/catalog/field-settings/a%00b` Yönetici oturumuyla `400` döner. Uygulama günlüğünde bu
  istek için işleyici kaydı ve `500` yoktur. Ayar satırları değişmez.
- **AC-79. [A]** **(B3)** `playwright.config.ts`'te D17'nin projesi vardır:
  - yalnız masaüstü cihazı;
  - `workers: 1`;
  - `dependencies` öbür projelerin hepsini sayar.

  AC-61, AC-62 ve AC-75'in dosyaları bu projenin `testMatch`'indedir ve öbür projelerin `testIgnore`'unda.
  Her dosyanın `afterAll`'ı ayarı uçtan tohuma döndürür. Ölçü: AC-61'in dosyası `afterAll`'dan önce
  bilerek patlatılır; sonraki koşuda uç tohum değerlerini döner.
- **AC-80. [H]** **(B5)** Defterde olmayan anahtar (`warranty_status`) ve bozuk gövde (`{` ya da
  `formState:42`) birlikte geldiğinde yanıt `422 errorCode:"request.invalid_body"`'dir, `404` değil.
- **AC-81. [U]** **(B5)** `CatalogProblems` `field_setting.not_found` için `404` döndürür. Birim testi kodu
  doğrudan eşler; varsayılan kol (`422`) bu kodu almaz.
- **AC-82. [H]** **(B9)** Parça haritası `version:1` ile kaydedildikten sonra (sürüm 2) kayıtlı değerlerin
  **aynısı** `version:1` ile gönderilir: `409 concurrency.lost` döner, `200` değil.
- **AC-83. [A]** **(B11)** `frontend/e2e/` altında alan ayarı yazan (`field-settings` ucuna `PUT` ya da
  `vehicle_field_settings`'e SQL) her dosya D17'nin projesinin `testMatch`'inde olmalıdır. Kapı dosyayı
  adıyla söyler. Negatif kanıt: yeni bir dosyaya `PUT` eklenip projeye alınmadığında kırmızı verir.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi. — 83/83; kriter → test tablosu #152 gövdesinde. AP-08 notları: AC-35 (tanımlayan dosya), AC-62, AC-71.
- [x] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0030-ac<n>.png`):
      ekran, devre dışı tramer, Kapalı hâli, 409, okuma hatası ve `ar` görüntüsü (AC-62). — `docs/evidence/0030-*.png`.
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil. Host testleri ortamı açıkça kurar (`0029` D9). — Host 958, VehicleCatalog 577; Arapça Yönetici panel belgesi Host testi (`Basar_PanelBelgesi_PersonelinDiliyle`).
- [x] <!-- DoD:T4 --> Mimari testler yeşil; AC-35 ve AC-67 dahil. — Architecture 130/130 (kapanış commit'inde yeniden koşuldu); Roslyn tabanlı AC-35, AC-76, AC-83 ve yeni `VitrinKanaliKapisiTests`.
- [x] <!-- DoD:T5 --> Yeni migration (`version` kolonu) yalnız VehicleCatalog şemasına dokunuyor (AC-65). — `AlanSurumuGocuTests` main şemasından migrate eder; `HasData` `Version = 1`.
- [x] <!-- DoD:T6 --> Çeviri anahtarları TR/AR/EN üçünde de eklendi; eksik anahtar kontrolü yeşil. — üç küme; anahtar kapısı yeşil.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok** (form durumu ve görünürlük `architecture.md` § 4'te tanımlı). — terim yok.
- [x] <!-- DoD:T8 --> `docs/architecture.md` § 4 ve § 7 Karar Defteri güncellendi (D14). — `architecture.md` § 4 ve § 7, `deploy.md` madde 7, `testing.md` § 3.
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). — `4d8f402`, run `46285204168` deneme 1: beş iş yeşil; `ortak-ayar`'ın 4 testi gerçekten koştu (✓ 647–650).
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). — QA 2, head `ef07164`: 4 gerçek bulgu (0/1/3) + 4 gürültü; dördü de kapı açığıydı, `4d8f402`'de düzeltildi.
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. — karşılanmayan kriter yok; tablo dışı değişen testler kurulum ya da ad değişikliği (Context tablosu).
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-11-29, `56a248f`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç) ve spec `specs/done/` klasörüne
      taşındı; ardından `tests/Architecture.Tests`in TAMAMI koşturuldu. — bu kapanış.
- [x] **Negatif kanıtlar** PR'da (önce `git diff` ile sabotajın uygulandığı doğrulanır,
      `negatif-kanit-sabotaj-uygulanmadi`):
      - AC-69: detay süzmesi kaldırılınca kırmızı;
      - AC-70: üçüncü bir okuyucu (yeni ad ve ham SQL) eklenince kırmızı;
      - AC-83: projeye alınmayan ayar yazan e2e eklenince kırmızı;
      - AC-77: tohuma dönüş kaldırılınca kırmızı. — #152 gövdesi § Negatif kanıtlar ve § QA 2 turu (13 ek sabotaj).
- [x] `docs/testing.md` § 3'e D17'nin kuralı yazıldı; `deploy.md`'de duman testi madde 8 (CLARIFY B3, B7). — yazıldı.
- [x] **D8 geçiş sayımı** (salt okunur, geliştirme yığınında ve PR'da raporlanır): araçta parça haritası
      değeri var ama yayındaki okuma modeli satırında `paint_change_map IS NULL` olan ilan sayısı.
      Beklenen 0. Sıfır değilse tek seferlik yeniden yansıtma Proje Yöneticisi kararıdır. — 5132 ve 5080'de 0 (salt okunur); yeniden yansıtma gerekmedi.
- [x] **AC-31 main/head ölçümü** PR'da: main'de kırmızı (harita `null`), head'de yeşil. — main `bf94430` kırmızı, head yeşil.
- [x] `docs/deploy.md` madde 7 ve `docs/conventions.md` § 5 hata kodları eklendi (D9, D14). — eklendi.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 56a248f^:specs/0030-alan-gorunurlugu.md` → var; #150 → `bf94430`. |
| **Kriter sayısı: önce → bugün** | 83 → 83 | Spec PR'ında 67 → 77 (PM şartları a–d) → 83 (CLARIFY); uygulamada sayı değişmedi. |
| **Spec revizyon sayısı** | 2 | CLARIFY turu (QA 1, 11 bulgu, 0/6/5 → AC-78–83, D17) + uygulama turunda AP-08 notları (AC-35 tanımlayan dosya, AC-62 dil etiketi, AC-71 yalıtılmış kurulum). QA 2 turunda kriter metni değişmedi. Plan turu (P1–P14) sayılmadı. |
| **Düzeltme turu sayısı** | 1 | QA 2 turu (BULGU-1…4). |
| **Dış bulgu (gerçek/gürültü)** | 4 / 4 | QA 2: 0 engelleyici / 1 önemli (AC-76 kapısı en olağan beş yazma biçimini görmüyordu — yalancı yeşil) / 3 küçük (AC-83 içe aktarma ve harf biçimleri; AC-35 dize içi ad, harfe duyarsız SQL, `*`; AC-67 desen kapısı yok). Ürün davranışında kusur yok. |
| **Uygulama içi bulgu** | 4 | AC-78'in eski yokluk ölçüsü hiç yazılmayan bir dizeyi arıyordu (yalancı yeşil) · var olan dil testi yalnız tr/ltr ölçüyordu (ar Host testi eklendi) · AC-35 kapısı tanımlayan dosyada kendini kırıyordu (dördüncü izinli yer, AP-08) · metin tabanlı kapı dize içi `;` ile ihlal kaçırırdı (Roslyn). |
| **Regresyon sayısı** | 0 | Tablo dışı değişen testler yalnız kurulum ya da ad; beklenti değişmedi. |
| **Kaçan hata** | **izleniyor** | Merge 2026-11-29 (`56a248f`). |

**Bu spec'ten çıkarılan ders:**

1. **Kapı yazan kart, kapıyı sabotaj kümesiyle doğrular; tek pozitif kontrol yetmez** (BULGU-1–3). Üç kapının
   her biri yazarın denediği tek biçimi yakaladı, ama en olağan biçimleri (`Where(...).ExecuteUpdateAsync`,
   uç PUT'u, dize içi üye adı, büyük harf SQL, `SELECT *`) görmedi. Kapı PR'ı, "bu kapı neyi görmez?"
   sorusunun cevabını sabotaj satırlarıyla (`KapiOrnekleriTests`) verir.
2. **Yokluk ölçüsü önce olumlu denetimle aynı süzgeçten geçmeli** (AC-78). Aranan dize hiç yazılmıyordu;
   "kayıt yok" her zaman doğruydu. Her "X yok" testi, aynı süzgeçle "X var" dediği bir eşe sahiptir.
3. **Okuma anında süzme, yeniden yansıtmanın yarışını hiç doğurmaz** (D8). Gizlilik okuma yolunda tek yerde
   uygulanınca hem frontend-003'ün "ayar değişince yeniden yansıt" tuzağı hem de AC-31'in eski kusuru kapandı.
4. **Global ayarı değiştiren e2e ayrı projede, en sonda** (D17). Bedel: bağımlı proje düşerse koşmaz; CI'da
   "gerçekten koştu" satırı merge şartı yapıldı.
