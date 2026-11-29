# 0031 — Personel açılış sayfası (Pano)

| | |
|---|---|
| **Durum** | Tamamlandı (2026-11-30) — kararlar ve kriterler #155 → `5866ebe`, uygulama #156 → `3d91092` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | Frontend: panel kabuğu `app/admin`, yeni Pano ekranı ve kutu kayıt defteri, panel rotası `shared/lib/route.ts`, `features/identity` içindeki giriş, ikinci adım ve parola ekranları, panel ekranlarının oturum hatası yolu · `VehicleCatalog`: yönetim özeti ucuna durum sayıları ve `no-store` · `docs/frontend.md` § 2 |
| **Bağımlı spec'ler** | `0006` (R7, R16, C19/AC-27, AC-24, AC-55) · `0008` (**AC-2**, **AC-3**, **AC-4**, AC-22) · `0010b` (D25 "son güncellenen" ekseni, AC-23 özet) · `0012b` (D19/**D35** arşiv evreni) · `0013` (D6, D13/D14, D20, D44, R7) · `0017` (D24/D25 İçerik rolleri, R5 dil başına yayın durumu) · `0020` (**D23**) · `0021` (AC-52) · `0022` (AC-28) · `0029` (D8, D9) · `0030` (**D16** eksik bilgi sayımı, D9 `no-store`, D5, AC-49) · `0024` (AC-55 ilk paket) |
| **Karar bekliyor** | yok — D1–D20 Proje Yöneticisi kararı (2026-11-29, dört ek şartla: (a)–(d)); SS1–SS6 sahip kararı (2026-11-29). |

> **Sahip kararı (2026-11-29):** "başla". Bu karttan sonra yalnız test bakımı kalıyor.
>
> **Sahibin cevapları (2026-11-29):**
> - **SS1: öneriden ayrıldı, PANO OLSUN.** Herkes girişte Pano'da başlar. Bu cevap SS2 ve SS3'ün
>   yerine geçer; Personel, İçerik ve Araçlar menüden açılır.
> - Pano'nun içeriği; sahip dördünü de seçti ve her kişi yalnız yetkisi olanı görür:
>   1. araç sayıları (yayında, taslak, satıldı, arşivde) ve "eksik bilgi" sayısı;
>   2. son eklenen ya da düzenlenen 5 araç, bağlantısıyla;
>   3. taslakta bekleyen sayfa ve SSS sayısı;
>   4. son gelen talepler ve bülten abone sayısı.
> - SS4: (a) kapalı ekran bağlantısında "erişim yok".
> - SS5: (a) oturum düşünce girişten sonra aynı ekrana dönülür; taslak saklanmaz.
>
> **Proje Yöneticisi kararı (2026-11-29), kapsam bölünmesi:**
> - 0031 = Pano, açılış, 1–3 numaralı kutular ve D5–D11'in dönüş kuralları.
> - 4 numara (talepler ve bülten) ayrı kart **0032**. Talepler bugün panelde hiç yok; kişisel veri
>   okuma yetkisi, KVKK ve liste ekranı kendi spec'ini ister.
> - 0031'de Pano'da talep kutusunun yeri ayrılmaz. 0032 kendi kutusunu ekler; Pano kutu eklemeye
>   açık tasarlanır (**D4**).
>
> **Sahip kararı, SS6 (2026-11-29):** (a) "Rezerve" ayrı, beşinci sayı. D'ler zaten buna göre yazılmıştı.
>
> **Proje Yöneticisi kararı (2026-11-29):** D1–D20 onaylandı.
> - D16'nın "var olan uçlar" gerekçesi kabul edildi.
> - D17'deki `0012b` D35 istisnası Karar Defteri'ne yazılır (D14).
> - Dört ek şart işlendi ve her biri bir kritere döndü:
>   - **(a)** durum ve arşiv sayıları tek gruplu sorgudan gelir; EF komut sayısı isteğin TraceId'siyle
>     ölçülür, yanıt `no-store`: D17 → **AC-68**, **AC-69**;
>   - **(b)** Pano'nun istekleri paralel gider; bir kutunun yavaşlığı öbürlerini geciktirmez:
>     D18 → **AC-70**, **AC-71**;
>   - **(c)** AC-11'in negatif kanıtı (içerik kutusu yüklemi gevşetilince danışman için kırmızı, istek
>     gider): **AC-72**;
>   - **(d)** son araçlar bağlantısı panel düzenleme adresine gider, arşivlenmiş araç listede yoktur:
>     **AC-73**, **AC-74**.
>
> Var olan numaralar değişmedi.
>
> **CLARIFY (QA 1, 2026-11-29):** 7 bulgu (0/2/5); Proje Yöneticisi kararıyla hepsi öneri yönünde
> işlendi:
> - B1: AC-68 ve AC-69 süzgeci TraceId ile `vehicle_catalog` şemasının komutları; ayar `finally`'de
>   tohuma döner (D17);
> - B2: kova anahtarı aracın bayrağından (D17, Context);
> - B3: Context'in `CrossOriginGuard` satırı (`403`), D8 ve **AC-75**;
> - B4: test tablosuna üç kanıt satırı;
> - B5: e2e yardımcıları adresi ölçer (D20, test tablosu);
> - B6: çıkış dönüş yardımcısını kullanmaz (D5);
> - B7: **AC-76**.
>
> **Revizyon 1'de değişenler:** D1–D4, D9, D12, D13 ve D15 yeniden yazıldı; D16–D20 eklendi.
> AC-1, AC-3 ve AC-6–AC-16 Pano'ya göre yeniden yazıldı (numaraları aynı); AC-34, AC-42 ve AC-43
> genişletildi; AC-45–AC-67 eklendi. SS2 ve SS3 SS1'in cevabıyla düştü; SS6 yeni. Test tablosu
> yeniden tarandı.

---

## Intent

Satış danışmanı ve içerik editörü panele giriş yaptığında ilk gördükleri şey "Bu ekran için yetkiniz
yok" yazısı. Sorun 2026-11-19'da gözlendi: panelin ilk ekranı Personel ekranı ve o ekran yalnız
Yöneticiye açık. Kişi bir hata yaptığını sanıyor ve menüden kendi ekranını bulmak zorunda kalıyor.

Bu iş bittiğinde herkes girişten sonra bir **Pano**da başlar. Pano, kişinin işini ilgilendiren
durumu tek bakışta gösterir:
- kaç araç yayında, taslakta ya da satılmış;
- kaçının bilgisi eksik;
- son hangi araçlara dokunulmuş;
- kaç sayfa ve SSS yayın bekliyor.

Herkes yalnız rolünün görebildiği kutuları görür. Biri panelden bir bağlantıyla geldiyse ya da
oturumu kapandıysa, giriş yaptıktan sonra kaldığı ekrana döner. Bağlantılar paneli başka bir siteye
götüremez.

---

## Requirements

- **R1.** Panelin kök adresi (`/admin`) **Pano**dur ve her rol için aynı ekrandır.
- **R2.** Pano kutulardan oluşur. Her kutu yalnız, verisini gösterdiği ekrana erişebilen rollere
  görünür. Hiçbir rol Pano'da "erişim yok" görmez.
- **R3.** Personel ekranının kendi adresi vardır (`/admin/staff`). Yönetici olmayan personel o adresi
  açtığında bugünkü gibi "erişim yok" görür (`0008` AC-2, AC-3 korunur).
- **R4.** Oturumu olmadan bir panel adresini açan kişi giriş ekranını görür. Giriş başarılı olunca
  **aynı adrese** döner. Bu, ikinci adım kodu, kurtarma kodu, zorunlu kurulum ve zorunlu parola
  değişikliğiyle biten girişler için de geçerlidir.
- **R5.** Dönüş adresi yalnız panelin kendi adresi olabilir. Panel dönüş adresini bir sorgu
  parametresinden okumaz (açık yönlendirme yok).
- **R6.** Dönüş adresi kişinin rolüne kapalı bir ekransa, giriş sonrası o ekranın "erişim yok" hâli
  görünür. Giriş ekranına geri dönülmez ve döngü oluşmaz.
- **R7.** Panelde çalışırken oturum düşerse, hangi ekranda olunursa olunsun, kişi giriş ekranına
  götürülür. Giriş yaptıktan sonra aynı ekrana döner.
- **R8.** Gezinmede o an açık olan ekranın bağlantısı işaretlidir. Pano'nun bağlantısı her rolün
  gezinmesinde ilk sıradadır.
- **R9.** Araç sayıları kutusu şunları gösterir:
  - yayında, rezerve (SS6), taslak, satıldı ve arşivdeki araç sayıları;
  - eksik bilgisi olan araç sayısı. Bu sayı araç listesindeki sayıyla **aynı kuralla** sayılır
    (`0030` D16).
- **R10.** Son araçlar kutusu en son güncellenen beş aracı gösterir. Her biri düzenleme ekranına
  bağlantıdır.
- **R11.** İçerik kutusu taslakta bekleyen sayfa ve SSS sayısını gösterir.
- **R12.** Her kutunun kendi yükleniyor, hata ve boş durumu vardır. Bir kutunun hatası öbür kutuları
  etkilemez.
- **R13.** Pano Arapçada sağdan sola ve 320 px genişlikte yatay kaydırmasız çalışır.

---

## Constraints

### Uyulması zorunlu

- **C1.** Sunucuda **yalnız** var olan araç yönetim özeti ucu değişir: durum sayıları eklenir ve
  `no-store` uygulanır (D16). Bunun dışında uç, politika ve şema değişmez. Ekranda gösterilen erişim
  durumu bir güvenlik sınırı değildir; sınır sunucudadır (`0006` C19).
- **C2.** Panel kodu vitrinin ilk paketine girmez. Pano, kutu kayıt defteri, dönüş yardımcısı ve
  oturum düştü yardımcısı panel parçasındadır (D12).
- **C3.** Panel dili sunucudan basılır (`0006` R16). Oturum durumunun değiştiği her geçiş tam
  gezinmedir: giriş, ikinci adım, kurulum, çıkış ve oturum düşmesi (`0013` D14). Tanınmayan alt
  yolun düzeltilmesi tam gezinme değildir (D3).
- **C4.** Açık yönlendirme yasak (R5, D6).
- **C5.** `401` ile `403` ayrımı korunur (`0006` C19, AC-27). `403` giriş ekranına götürmez. `401`
  yalnız "oturum yok" anlamına geldiğinde götürür (D8).
- **C6.** Pano'nun yeni metinleri TR, AR ve EN'de anahtarla eklenir (Yasak Listesi 24); durum adları
  var olan `vehicle.status.*` anahtarlarını kullanır. Sayılar `intlLocale` ile biçimlenir
  (`-u-nu-latn`, Arapçada da Latin rakam), tarihler `formatDateTime` ile.
- **C7.** Ziyaretçiye teknik ayrıntı gösterilmez (`docs/frontend.md` § 3.1).
- **C8.** RTL kuralları geçerli: fiziksel CSS yönü yok (Yasak Listesi 25).

### KAPSAM DIŞI

- **X1.** Talepler ve bülten kutusu — *neden:* Proje Yöneticisi kararı. Bu kutu **0032**'nin işi.
  Talepler panelde hiç yok; kişisel veri okuma yetkisi, KVKK ve liste ekranı kendi spec'ini ister.
  0031'de kutunun yeri ayrılmaz; D4 kutu eklemeyi tek kayıtla mümkün kılar.
- **X2.** Kaydedilmemiş form verisinin oturum düşmesinden sonra geri getirilmesi (taslak) —
  *neden:* SS5 (a).
- **X3.** Birden çok rol — *neden:* modelde personelin tek rolü var (D10).
- **X4.** Oturum sürerken rol değişmesi — *neden:* rol değişikliği oturumu düşürmüyor; Pano kutusu
  `403` alırsa yalnız gizlenir (D18). Öbür ekranlarda bugünkü davranış kalır.
- **X5.** "Erişim yok" ekranına "Pano'ya git" düğmesi — *neden:* gezinme o ekranda görünür ve ilk
  bağlantısı Pano.
- **X6.** Araç listesine durum süzgeci — *neden:* Pano'daki durum sayıları bağlantı değil. Kutunun
  tek bağlantısı araç listesine gider (D17). Durum süzgeci liste ekranının kendi işidir.
- **X7.** Sayıların canlı güncellenmesi (yoklama, anlık bildirim) — *neden:* Pano açıldığında okunur;
  tazelemek için sayfa yenilenir.
- **X8.** Kutuların sırasını ya da görünürlüğünü kişinin değiştirmesi — *neden:* istenmedi.

---

## Context

### Bugünkü durum (kodda doğrulandı, main @ `6b6ccf1`)

- **Giriş ekranı ayrı bir adres değil.** `AdminApp` oturum yoksa (`/me` → `401`) giriş formunu
  **bulunulan adreste** basar (`AdminApp.tsx:109-124`).
- **Girişten sonra adres kayboluyor.** `onSignedIn` her zaman `window.location.assign(adminPath())`
  yapıyor (`AdminApp.tsx:120`). Aynısı şu iki yerde de var:
  - kurulum kapısının `onEnrolled`'ı (`:136`);
  - zorunlu parola ekranının "Giriş ekranına dön" bağlantısı (`ForcePasswordChangePage.tsx:41`,
    elle yazılmış `href="/admin"`).
- **Kök = Personel.** `adminViewOf` kökü ve tanınmayan her alt yolu `'staff'`a çeviriyor
  (`route.ts:121-148`); `adminPath('staff')` = `/admin` (`route.ts:345`).
- **`0008` AC-2 bu yönlendirmeyi TANIMLAMIYOR.** AC-2 "Satış Danışmanı **bu ekrana gittiğinde**"
  diyor; girişten sonra nereye gidildiğini söylemiyor. Sorun, kök ile Personel ekranının aynı adres
  olmasından doğuyor (D1, D9).
- **Oturum düşmesi yalnız Personel ekranında ele alınıyor** (`StaffListPage.tsx:106-110`, `0008`
  AC-22). Öbür panel ekranları `401`'i genel "getirilemedi" hatası olarak gösteriyor.
- **`401` her zaman "oturum yok" demek değil.**
  - `POST /api/admin/me/two-factor/confirm` yanlış kodda oturum açıkken `401
    identity.two_factor_invalid` döner (`IdentityProblems.cs:34`).
  - Politika reddi gövdesiz `401` verir; istemci onu `api.unavailable` koduyla `ApiError`'a çevirir
    (`client.ts:178`).
  - Uçların kendi reddi `401 identity.no_session` (`AdminEndpoints.cs:155`,
    `TwoFactorEndpoints.cs:83…180`).
  - **`identity.no_session` her zaman `401` de değil:** kökenler arası durum değiştiren istek
    `CrossOriginGuard` tarafından **`403`** ve `identity.no_session` ile reddediliyor
    (`CrossOriginGuard.cs:30-38`). Oturum açık; bu bir oturum düşmesi değil (D8, AC-75).

### Roller ve ekranlar (kodda doğrulandı)

Roller: `manager`, `sales_advisor`, `content_editor` (`StaffRole.cs`). Her personelin **tek** rolü
var (`Staff.cs:69`, tek `ClaimTypes.Role`).

| Ekran (görünüm · adres) | Uç politikası | Yönetici | Satış Danışmanı | İçerik Editörü |
|---|---|---|---|---|
| **Pano** `dashboard` · `/admin` (yeni) | kutu başına (D2) | ✓ | ✓ | ✓ |
| Personel `staff` · **`/admin/staff`** | `ManagerPolicy` | ✓ | erişim yok | erişim yok |
| İki adımlı doğrulama `two-factor` | `AuthenticatedPolicy` | ✓ | ✓ | ✓ |
| Araçlar `vehicles`, `vehicle-new`, `vehicle-edit`, `vehicle-media` | `AuthenticatedPolicy` (bazı eylemler `ManagerPolicy`) | ✓ | ✓ | ✓ |
| İçerik `content`, `content-edit`, `content-home` | `ContentPolicy` | ✓ | erişim yok | ✓ |
| Galeri, Şubeler, Markalar, Araç alanları | `ManagerPolicy` | ✓ | erişim yok | erişim yok |
| Parola `password` | `AuthenticatedPolicy` | ✓ | ✓ | ✓ |

**Talepler panelde yok.** `Leads`'in tek ucu herkese açık `POST /api/leads` (`LeadEndpoints.cs:27`);
bu yüzden 4 numaralı kutu 0032'nin işi.

### Kutuların verisi bugün nerede

- **Araç özeti var:** `GET /api/admin/vehicles/summary?archived=` → `VehicleAdminSummaryDto(TotalCount,
  TranslationIncompleteCount, MissingRequiredInfoCount)` (`VehicleAdminContracts.cs:136`,
  `VehicleAdminQueries.cs:74-105`).
  - Politika `AuthenticatedPolicy`, `no-store` yok.
  - Üç sayı da `archived` bayrağının evrenini sayıyor (`0012b` D35).
  - "Eksik bilgi" `EksikBilgiVar` ile araç başına rozetle aynı kuraldan sayılıyor (`0030` D16).
  - Araç listesi ekranı özeti `archived=false` ile okuyor (`catalogAdmin.ts:71-82`).
- **Durum sayısı yok.** Yayın durumları: `Draft`, `Published`, `Reserved`, `Sold`, `Archived`
  (`ListingStatus.cs`).
  - Arşivleme ilanı `Archived` yapar ve aracı `IsArchived` işaretler; ikisi aynı komutta
    (`ListingTransitionCommands.cs:131-135`). Ama bunu veri düzeyinde zorlayan bir kısıt yok.
    Bayrağı arşivli ama ilanı başka durumda bir araç (eski veri, tohum, elle müdahale) mümkün.
    Arşiv evrenini bugün tanımlayan şey aracın bayrağı: `Evren(...)` = `!vehicle.IsArchived`
    (`VehicleAdminQueries.cs:247-248`).
  - Rezerve araç vitrinde görünür (`ShowcaseListingProjector.cs:34`).
- **Son araçlar için uç var:** `GET /api/admin/vehicles?sort=&page=&pageSize=&archived=`.
  - Varsayılan sıralama `LastUpdated`: `updated_at` azalan, eşitlikte kimlik
    (`VehicleAdminQueries.cs:44-49`).
  - Kayıtta `UpdatedAt = createdAt` (`Vehicle.cs:71`), yani yeni eklenen araç da bu sıranın başına
    gelir. "Son eklenen ya da düzenlenen" tek bir eksendir.
  - `pageSize` en çok `MaxPageSize` olabilir (`CatalogAdminPagingOptions.cs:28-30`). İstemcinin
    `fetchVehicles`'ı bugün `pageSize` geçmiyor.
- **İçerik listeleri tam ve sayfasız:** `GET /api/admin/content/pages` ve `/faq` (`ContentPolicy`)
  her kaydı dil satırlarıyla döndürüyor (`ContentAdminQueries.cs`). Yayın durumu **dil başına**
  (`draft`/`published`, `0017` R5). Kaydı olmayan dil `MissingLocales`'tadır.

### Oturum ömrü

`AccessLifetimeMinutes` 30, `RefreshLifetimeDays` 14; oturum sessizce yenileniyor (`0006` R4).
Oturum şu durumlarda düşer: çıkış, pasifleştirme, parola sıfırlama, kendi parola değişikliği, ikinci
adım sıfırlaması (`SecurityStamp`) ya da 14 gün kullanılmama. Rol değişikliği oturumu düşürmez.

### Tuzaklar

1. **Kök = Personel varsayımı testlere gömülü.**
   - Vitest: `<AdminApp />` `view` vermeden basılıyor; varsayılan `'staff'`.
   - e2e: 16 dosyada 36 yer girişten sonra Personel ekranını bekliyor (test tablosu).
   - D1 vitest varsayılanını korur; D20 e2e'yi iki yardımcıdan çözer.
2. **Gövdesiz `401`.** "Oturum düştü" yalnız `identity.no_session` diye tanımlanırsa politika reddi
   kaçar. Yalnız "her `401`" diye tanımlanırsa kurulumda yanlış kod girmek kişiyi giriş ekranına atar
   (D8).
3. **`replaceState` rota bileşenini yeniden çözmez.** Rota ilk açılışta adresten okunuyor
   (`App.tsx`); düzeltilen adresin görünümünü kabuk kendisi seçer (D3).
4. **jsdom'da `location.pathname` `/`'dir.** Dönüş adresi ölçen testler `pathname`'i açıkça kurar.
5. **Özetin evreni.** Bugünkü üç sayı `archived` bayrağına bağlı (D35). Durum sayıları bağlanırsa
   Pano "arşivde" sayısı için ikinci bir istek atmak zorunda kalır; "eksik bilgi" de arşivi sayıp
   araç listesinden ayrışır. D17 bunu çözer.
6. **Ortak veritabanı.** Host testleri ve e2e ortak veritabanında koşuyor; mutlak sayı ölçülmez,
   önce/sonra farkı ölçülür (`0030` CLARIFY B4).

### Verilen kararlar — plan turu (DEV, 2026-11-29)

R/C/AC'ye dokunmayan uygulama kararları. Bir kararı değiştiren her şey Proje Yöneticisine gider (AP-08).
Kod `main` @ `5866ebe` üzerinde okundu.

- **P1 — AC-68'in main ölçümü (yapıldı, `5866ebe`).** Geçici bir Host testi (commit'lenmedi)
  `GET /api/admin/vehicles/summary` isteğini `BaglamaOrtami.Izli` ile gönderdi; `Database.Command`
  kayıtları isteğin TraceId'siyle süzüldü.

  | Durum | `archived` | Tüm EF komutu | `identity` | `vehicle_catalog` | `Cache-Control` |
  |---|---|---|---|---|---|
  | zorunlu alan yok (tohum) | `false` / `true` | 5 / 5 | 2 / 2 | **3 / 3** | yok |
  | tramer `required` | `false` / `true` | 6 / 6 | 2 / 2 | **4 / 4** | yok |

  - `vehicle_catalog` komutları: `count(*)` (Evren), başlık/açıklama taraması, alan ayarı okuması,
    (zorunlu alan varken) araç taraması. D17'nin ≤ 4 / ≤ 3 sınırı main'le **aynı**; sınır
    düzeltmesi gerekmiyor.
  - Kimlik doğrulamanın komutu bugün **2** (`identity.sessions`, `identity.staff`); D17'nin "3"ü
    sayılmadığı için sonucu değiştirmiyor.
  - Bir günlük kaydının metni komutu iki kez taşıyabiliyor; ölçü **kayıt** sayar, eşleşme değil.
  - Head'de `count(*)` gruplu sayıma döner; beklenen head: 3 / 4, `GROUP BY` içeren tam bir komut.
- **P2 — Gruplu sayım (D17, AC-45–AC-48, AC-68, AC-76).**
  - `GetSummaryAsync`'te `Evren(...).CountAsync` kalkar. Yerine tek komut:
    `vehicles LEFT JOIN listings`, anahtar `(vehicle.IsArchived, listing.Status)`, `GROUP BY` +
    `COUNT`. Kovalar bellekte kurulur: `IsArchived` → `archived`; değilse `Status`.
  - `TotalCount` aynı satırlardan: `archived=false` → bayrağı `false` olan grupların toplamı,
    `archived=true` → bütün grupların toplamı. Bu, bugünkü `Evren(...)` sayımıyla birebir aynı.
  - **Komutla üretilemeyen iki tutarsız satır** (bayrak `false` iken ilanı `Archived` olan ya da
    ilanı hiç olmayan araç) `draft` kovasına düşer: vitrinde değil, arşivde değil. Böylece AC-47'nin
    toplamı her veride tutar. *(Proje Yöneticisi kararı, 2026-11-29.)* Sessiz kalmaz: özet bu satırları
    görünce günlüğe yalnız sayıyı taşıyan bir `Warning` yazar (kimlik yok). Host testi iki vakayı
    doğrudan veritabanına kurar ve `draft`'a düştüklerini ölçer.
  - `StatusCounts` sözleşmede ayrı kayıt: `VehicleStatusCountsDto(Draft, Published, Reserved, Sold)`;
    `VehicleAdminSummaryDto`'ya `StatusCounts` ve `ArchivedCount` sona eklenir. Belge yorumu D35
    istisnasını yazar.
  - Uç `WithNoStore()` alır (`0030` filtresi, aynı modül).
- **P3 — Host testleri (AC-41, AC-45–AC-50, AC-68, AC-69, AC-76).** Yeni sınıf
  `PanoOzetiZinciriTests`, kendi `BaglamaOrtami`'yla (kendi veritabanı); sayılar yine farkla ölçülür.
  - AC-68/69: P1'in ölçüsü kalıcı test olur. Süzgeç: TraceId + `vehicle_catalog.` geçen kayıt;
    pozitif kontrol (`> 0` ve `GROUP BY`'lı komut süzgeçte). Zorunlu alan `try`'da uçtan kurulur,
    `finally`'de `ResetSettingsAsync` (0030 AC-76 kapısı bu sınıfı da tarar).
  - AC-76: `is_archived = true`, ilan `Draft` doğrudan SQL'le kurulur.
  - AC-41: `/admin/staff` ve `/admin` oturumsuz; gövde, `Content-Type` ve `X-Robots-Tag` eşit.
  - Negatif kanıtlar: AC-68 (durum başına `CountAsync` geri gelince), AC-76 (anahtar `Status`).
- **P4 — Rota (D1, D3, D12).** `route.ts`'e yalnız `'dashboard'` görünümü, `'staff'` dalı ve
  `adminPath`'in kök dalı (`view === 'dashboard'`). Varsayılan argüman `'dashboard'` olur.
  `AdminApp`'in varsayılan prop'u `'staff'` kalır. D3'ün `replaceState`'i kabukta, oturum açıkken
  ve yalnız tanınmayan alt yolda (rota, "tanınmadı" bilgisini `adminPath(view) !== pathname` ile
  kabuğa verir; yeni alan eklenmez).
- **P5 — Panel yardımcıları (D5, D6, D8), panel parçasında.** `shared/lib/adminSession.ts`:
  - `returnTarget(location)`: D5/D6 denetimi; `/admin/password` → `/admin`; `#` atılır.
  - `isSessionLost(cause)`: `ApiError` ve `httpStatus === 401` ve kod `identity.no_session` ya da
    `api.unavailable`. Başka hiçbir şey.
  - `leaveIfSessionLost(cause): boolean`: doğruysa `location.assign(returnTarget())` ve `true`.
  - **Bağlantı ekran başına:** her panel ekranının yükleme ve eylem `catch`'i kendi hatasını
    basmadan önce `leaveIfSessionLost`'u çağırır (bugün 55 `catch` yeri). İstemci katmanına
    (`client.ts`) kanca konmaz: `client.ts` ilk pakette (+24 B'yi aşar) ve `/me`'nin `401`'i
    giriş formunu basmalı, gezinmemeli.
  - `StaffListPage`'in `signedOut` dalı ve pasifleştirme hedefi bu yardımcıya bağlanır (AC-36).
  - Çıkış `adminPath()` sabitinde kalır (D5, B6).
  - Yer `shared/lib`, çünkü `features/**` de kullanıyor. Dosya yalnız panelden içe aktarılır ve
    `shared/lib` bir dizin dosyasıyla dışa aktarılmaz; vitrin girişinde olmadığı AC-42'de manifestle
    ölçülür.
- **P6 — Erişim yüklemi (D2, D13, AC-11).** `shared/lib/adminAccess.ts`'te
  `canAccess(role, view)`. Kabuktaki `role === 'manager'` ve `canEditContent` dalları ona taşınır;
  davranış değişmez. Gezinme ilk bağlantısı Pano.
- **P7 — Pano (D4, D16–D19).** `features/dashboard/admin/`: `DashboardPage.tsx`, `registry.ts`
  (üç kayıt: `vehicle-counts`→`vehicles`, `recent-vehicles`→`vehicles`, `draft-content`→`content`),
  üç kutu bileşeni ve `draftCount.ts` (saf sayım). Her kutu kendi `useEffect`'iyle yükler; içerik
  kutusu `Promise.all([pages, faq])`. Pano `Promise.all` ile beklemez. `fetchVehicles`'a isteğe bağlı
  `pageSize`. Çeviriler `admin.dashboard.*`, TR/AR/EN. Pano tembel değil, `AdminApp` zaten panel
  parçası.
- **P8 — AC-28 kapısı ve sabotaj kümesi.** `Architecture.Tests`'te (zorunlu kapı yalnız Backend):
  panel kaynağında `get('returnUrl'|…)`, `searchParams.get`, `URLSearchParams(...).get` ve
  `location.search`'ün `split`/`match`/`URLSearchParams` ile ayrıştırılması. "Var" eşi: sabotaj
  klasörü (proje dışı) üç biçimle kırmızı; pozitif kontrol olarak kapı, kaynakta `location.search`'ün
  **taşındığı** `returnTarget` satırını görür ama okuma saymaz (AC-29).
- **P12 — Oturum düştü bağlantı kapısı (Proje Yöneticisi şartı, 2026-11-29).** P5'in 55 elle bağlanan
  yerinin unutulma riski bir kapıyla kapanır: panel ekranlarında admin uçlarını çağıran her
  `catch`/hata dalı `leaveIfSessionLost`'tan geçmeli. Kapının yeri, biçimi, sabotaj kümesi ve "var"
  eşi uygulama sırasında yazılır; yazılamazsa nedeni Proje Yöneticisine gider.
- **P9 — e2e (D20, AC-15, AC-16, AC-25, AC-32, AC-33, AC-39, AC-63–AC-66, AC-71, AC-73, AC-74).**
  - Yardımcılar ve 10 satır test tablosundaki gibi; `toHaveURL(/\/admin\/staff$/)` her dalda.
  - Yeni `e2e/pano.spec.ts` (masaüstü + mobil). AC-71: özet 3 sn gecikir; kutuların `ready` anı
    `performance.now()` ile, özet yanıtının geliş anı `page.waitForResponse` ile karşılaştırılır;
    ikinci koşu `500`.
  - Kanıt: `EVIDENCE_WRITE=1` yalnız `pano.spec.ts` ile. `0006-ac54`, `0006-ac55`, `0022-ac28`
    yeniden üretilmez.
  - Tam koşu: `masaustu` + `mobil` + `ortak-ayar`, koşular arası ≥ 40 sn; yığın 5133,
    `cargall-0031-*`.
- **P10 — İlk paket (AC-40, AC-42).** main ve head aynı komutla, head commit'inde (giriş JS +
  modulepreload + giriş CSS, zlib 9). Manifestte vitrin girişinin içe aktarım ağacında P5–P7
  modülleri yok.
- **P11 — Belgeler (D14).** `architecture.md` § 7 satırı, `frontend.md` § 2 "Panel adresleri ve
  oturum".

### Uygulama planı

1. Plan (bu bölüm).
2. Özet ucu, gruplu sayım, `no-store`; Host testleri ve negatif kanıtlar (P2, P3).
3. Rota, erişim yüklemi, dönüş/oturum yardımcıları ve ekran bağlantıları; vitest (P4–P6).
4. Pano, kutular, çeviriler; vitest ve negatif kanıtlar (P7).
5. Kapı ve sabotaj kümesi (P8).
6. e2e yardımcıları ve yeni e2e; kanıtlar; tam koşu (P9).
7. İlk paket ve manifest ölçümü (P10); belgeler (P11).

---

## Verilen kararlar

**D1 — Kök Pano'dur; Personel ekranı ayrılır.** `/admin` yeni `dashboard` görünümüne çözülür.
Personel ekranı `/admin/staff` adresine taşınır.
- `adminViewOf`: `'staff'` alt yolu → `staff`; kök ve tanınmayan alt yol → `dashboard`.
- `adminPath()` (argümansız) = `adminPath('dashboard')` = `/admin`, `adminPath('staff')` =
  `/admin/staff`.
- `AdminApp`'in varsayılan `view` prop'u `'staff'` kalır (tuzak 1). Gerçek uygulama görünümü her
  zaman rotadan verir.

*Gerekçe:* SS1. Ayırınca:
- `0008` AC-2/AC-3 anlamıyla korunur;
- Personel bağlantısının kendi adresi olur;
- kök her rolde aynı ekrandır.

*Bedel:* Personel ekranının adresi değişir ve Yönetici artık Personel'de başlamaz. Eski `/admin` yer
imleri Pano'yu açar.

*Elenen alternatif:* sunucu `/admin`'i role göre `302` ile yönlendirir. Rol → ekran bilgisi Host'a
taşınırdı (`architecture.md` § 2.F).

**D2 — Kutu görünürlüğü: verisinin ekranına erişen rol görür.**

| Kutu | Veri kaynağı (D16) | Görünür olduğu roller | Ölçüt |
|---|---|---|---|
| Araç sayıları | `GET /api/admin/vehicles/summary` | herkes | `canAccess(role, 'vehicles')` |
| Son araçlar | `GET /api/admin/vehicles?pageSize=5` | herkes | `canAccess(role, 'vehicles')` |
| Taslak içerik | `GET /api/admin/content/pages` + `/faq` | Yönetici, İçerik Editörü | `canAccess(role, 'content')` |

- Görünürlük kutunun kendisinde yazılmaz. Kutu, verisinin geldiği ekranın adını taşır ve görünürlük
  kabuğun erişim yükleminden okunur. Bugün dağınık olan `role === 'manager'` ve `canEditContent`
  yüklemlerinin tek bir `canAccess(role, view)` fonksiyonunda toplanması önerilir. AC-11 iki listeyi
  karşılaştırır.
- Görünmeyen kutunun isteği **gitmez**.

*Gerekçe:* R2. Görünürlük ayrı bir listede yaşarsa ilk yeni rolde gezinmeyle ayrışır.

**D3 — Tanınmayan alt yol.** Oturum açıkken `/admin/yok` gibi tanınmayan bir alt yol Pano'yu basar
ve adres `history.replaceState` ile `/admin`'e düzeltilir. Geçmişe kayıt eklenmez ve tam gezinme
yapılmaz; oturum durumu değişmedi (C3). Kökün kendisinde düzeltme yoktur. Sorgu dizesi ve `#`
parçası Pano'yu değiştirmez. Oturum yoksa adres düzeltilmez; giriş sonrası dönüş D5'e göredir.

**D4 — Pano bir kutu kayıt defteridir; 0032'ye açıktır.**
- Pano bileşeni kutuları bilmez; panel parçasındaki **sıralı bir kayıt defterini** okur.
- Her kayıt şunları taşır: bir anahtar, verisinin ait olduğu ekran (`AdminView`, D2'nin ölçütü) ve
  kendi verisini çeken, kendi dört durumunu basan bir bileşen.
- 0032 talep kutusunu kayıt defterine **bir kayıt ekleyerek** ekler; Pano bileşeni ve öbür kutular
  değişmez.
- 0031'in kayıt defteri tam üç kayıt taşır. Talep kutusu için yer tutucu, boş kayıt ya da çeviri
  anahtarı **yoktur** (Proje Yöneticisi kararı).
- Pano bileşeni kayıt defterini bir argüman olarak da alabilir; böylece test kendi kaydını verebilir
  (AC-61).

*Gerekçe:* Proje Yöneticisi şartı. Tek kayıtla eklenebilmesi, 0032'nin Pano'yu yeniden yazmamasının
ölçüsüdür.

*Elenen alternatif:* kutuları Pano bileşenine tek tek yazmak. 0032'nin her kutusu Pano'nun gövdesini
değiştirirdi ve kutular arası hata yalıtımı her seferinde yeniden yazılırdı.

**D5 — Dönüş adresi = bulunulan adres.** Giriş formu zaten bulunulan adreste basıldığı için dönüş,
"aynı adrese tam gezinme"dir.
- Tek bir yardımcı (`returnTarget()` benzeri) hedefi `location.pathname + location.search`'ten
  üretir; `#` parçası atılır.
- Bulunulan adres `/admin/password` ise hedef Pano'dur (`/admin`): parola değişince oturumlar
  kapanıyor.
- Yardımcı şu dört yerde kullanılır:
  - giriş ekranının `onSignedIn`'i (D11);
  - kurulum kapısının `onEnrolled`'ı;
  - zorunlu parola ekranının "Giriş ekranına dön" bağlantısı (elle yazılmış `/admin` kalkar);
  - oturum düştü yolu (D8).
- **Çıkış dönüş yardımcısını kullanmaz** (CLARIFY B6). Bugünkü `adminPath()` (= `/admin`) sabit
  hedefi kalır. Çıkan kişi bir sonraki kişiye kendi ekranını bırakmaz.

*Elenen alternatif:* `?returnUrl=` parametresi. Açık yönlendirme yüzeyi açar ve bir şey
kazandırmaz.

**D6 — Açık yönlendirme yok.**
- Panel kodu hiçbir sorgu parametresinden gezinme hedefi okumaz: `returnUrl`, `returnTo`, `next`,
  `redirect`, `continue`, `from`.
- Hedef, bulunulan belgenin kendi adresinden üretilir. Yardımcı şunları denetler: köken aynı olmalı
  (`new URL(hedef, location.origin)`); ilk yol parçası `admin` olmalı; yol `//` ya da `/\` ile
  başlamamalı. Biri tutmazsa hedef `/admin`'dir.
- Sorgu dizesi dönüşte taşınır ama yorumlanmaz.

**D7 — Yetkisiz dönüş adresi (SS4 (a)).**
- Giriş sonrası dönülen adres kişinin rolüne kapalıysa o ekranın bugünkü "erişim yok" hâli basılır
  (`0020` D23, `admin-no-access`). Gezinme görünür; ekranın isteği gitmez.
- Giriş ekranına dönülmez (oturum var, `/me` `200`). Sessizce Pano'ya da yönlendirilmez.

**D8 — "Oturum düştü"nün tanımı ve tek yolu.**
- Oturum düşmüştür: panel isteği `401` aldıysa ve kod `identity.no_session` ya da gövdesiz `401`'in
  kodu (`api.unavailable`) ise.
- `identity.two_factor_invalid`, `identity.two_factor_pending_expired` ve
  `identity.invalid_credentials` taşıyan `401` oturum düşmesi **değildir** (tuzak 2).
- Karar durum koduna **ve** hata koduna bakar. `403 identity.no_session` (`CrossOriginGuard`) oturum
  düşmesi değildir ve gezinme yapmaz (CLARIFY B3, AC-75).
- Oturum düştüğünde hangi panel ekranında ya da Pano kutusunda olunursa olunsun, kişi D5'in hedefine
  tam gezinmeyle götürülür; giriş sonrası aynı ekrana döner.
- Karar tek bir panel yardımcısında yaşar. Her panel ekranının ve her Pano kutusunun yükleme ve
  eylem hata yolu, kendi hatasını göstermeden önce bu yardımcıya sorar.
- `StaffListPage`'in `signedOut` dalı bu yardımcıya bağlanır.

*Bedel:* kaydedilmemiş form verisi kaybolur (SS5 (a)). Personel listesinin yükleme `401`'i artık
"getirilemedi" göstermez (test tablosu).

**D9 — `0008` AC-2, AC-3 ve AC-4 korunur; ölçüm adresi `/admin/staff`.**
- Kriterlerin metinleri değişmez.
- D20 sayesinde e2e yardımcıları girişi `/admin/staff`'ta yapar ve dönüş oraya olur. Böylece
  `admin.spec.ts:151`, `evidence-0008.spec.ts:279` ve `evidence-0006.spec.ts:169` danışmanı yine
  Personel ekranının "erişim yok" hâlinde bulur.
- `0006` AC-55'in kanıtı (`0006-ac55.png`) yeniden üretilmez (test tablosu, CLARIFY B4).

**D10 — Çoklu rol.** Model tek rol taşıyor (X3). Kutu görünürlüğü tek rolden okunur. Çoklu rol
gelirse `canAccess` "rollerden biri erişiyorsa" diye genişler; Pano'nun kendisi değişmez.

**D11 — İkinci adım ve kurtarma kodu.** `LoginPage` bütün başarılı sonları tek bir `onSignedIn`
geri çağrısına bağlıyor:
- `completed`;
- `two_factor_setup_required`;
- `TwoFactorPhase.onVerified`: zamana bağlı kodda da kurtarma kodunda da aynı çağrı.

D5 bu çağrıya uygulanır. Kapılı oturumda kurulum bitince `onEnrolled` da D5'e gider. Zorunlu parola
değişikliği önce gelir (`0013` D6 sırası); oradan "Giriş ekranına dön" yine D5'tir.

**D12 — İlk paket.**
- `route.ts` ilk pakette. Değişikliği `dashboard` görünümü, `staff` alt yolu ve `adminPath`'in kök
  dalıyla sınırlıdır.
- Pano, kayıt defteri, kutular ve yardımcılar panel parçasındadır. Vitrin girişi hiçbirini içe
  aktarmaz; panel bileşenleri `shared/ui` dizin dosyasından dışa aktarılmaz (`barrel-girise-ceker`).
- Sınır: ilk paket ≤ **+24 B** gzip. Yeniden hesaplandı: Pano'nun hiçbir parçası ilk pakete girmediği
  için bütçe yalnız `route.ts`'in değişikliğini kapsar. main ve head aynı komutla derlenir.
- Panel parçasının büyümesi raporlanır ama sınırı yoktur.

**D13 — Gezinme.**
- Her rolün gezinmesinde ilk bağlantı **Pano** (`/admin`); `dashboard` görünümünde
  `aria-current="page"` taşır.
- Öbür bağlantılar ve görünürlükleri bugünkü gibi kalır; Personel bağlantısının `href`'i
  `/admin/staff` olur.
- "Erişim yok" ekranında, bağlantısı gezinmede olmayan bir ekran için hiçbir öğe işaretli değildir.

**D14 — Belgeler.** `docs/architecture.md` § 7 Karar Defteri'ne bir satır eklenir (Proje Yöneticisi
şartı). Satır şunu yazar: araç yönetim özetinin durum sayıları ve arşiv sayısı `archived` bayrağından
bağımsızdır; bu, `0012b` D35'e bilinçli bir istisnadır ve gerekçesi D17'dedir.

`docs/frontend.md` § 2'ye "Panel adresleri ve oturum" alt bölümü eklenir.
Beş kural yazar:
- kök = Pano;
- dönüş = bulunulan adres, parametre yok;
- "oturum düştü"nün D8 tanımı;
- yeni panel ekranı ve Pano kutusu bu yardımcıya bağlanır;
- Pano kutusu kayıt defterine eklenir (D4).

**D15 — Sunucunun panel kabuğu dokunulmaz, `/admin/staff` ölçülür.** `AdminShellRenderer` `/admin`
önekli her yolu panel kabuğu olarak basıyor (`LocalePrefixMiddleware.cs:44`), `SeoPage` onu `Admin`
sayıyor (`SeoPage.cs:36`). Yeni adres için kod değişmez; bir Host testi ölçer (AC-41).

**D16 — Veri kaynağı: var olan uçlar ve özetin genişlemesi; yeni Pano ucu yok.**
- **Araç sayıları:** var olan `GET /api/admin/vehicles/summary` genişler.
  `VehicleAdminSummaryDto`'ya iki alan eklenir:
  - `StatusCounts`: `{ draft, published, reserved, sold }`;
  - `ArchivedCount`.
  Var olan üç alanın adı, anlamı ve bayrağa bağlılığı **değişmez**.
- **Son araçlar:** var olan liste ucu `page=1&sort=last-updated&pageSize=5&archived=false`.
  İstemcinin `fetchVehicles`'ına isteğe bağlı bir `pageSize` argümanı eklenir; var olan çağrılar
  değişmez.
- **Taslak içerik:** var olan iki içerik listesi. Sayım panel parçasındaki saf bir fonksiyonla yapılır
  (D17).
- **`no-store`:** özet ucu `WithNoStore()` alır (`0030` D9 filtresi). Pano'nun sayıları bir sonraki
  açılışta taze olmalı. Liste ve içerik uçlarına dokunulmaz.
- **`0029` kuralları:** özet ucu gövde almıyor. Tek parametresi `archived` bugünkü gibi bir ipucudur
  (`"true"` dışındaki her değer `false`, `VehicleAdminEndpoints.cs:248`); 422 yolu yok. Yeni parametre
  eklenmez.

*Gerekçe:*
- Her kutu kendi modülünün politikasından geçer: içerik kutusunun yetkisi `ContentPolicy`'dir. Kutu
  başına yetki sunucuda zaten var ve yeniden yazılmaz.
- Bir kutunun hatası öbürlerini düşürmez (R12).
- 0032 kendi ucunu kendi politikasıyla getirir.

*Bedel:* Pano açılışı dört istek. Galeri ölçeğinde sorun değil; özet zaten bir tam tarama
(`VehicleAdminQueries.cs:67-72`) ve araç listesi ekranı da aynı ucu okuyor.

*Elenen alternatif:* tek `GET /api/admin/dashboard` özet ucu (Host'ta birleştirme). Şu sorunları
getirirdi:
- Kutu başına yetkiyi ucun içinde yeniden yazmak gerekirdi; rol → kutu kuralı sunucuda ikinci bir
  yerde yaşardı.
- Bir modülün hatası bütün Pano'yu düşürürdü.
- Uç her yeni kutuda (0032) değişirdi.

**D17 — Sayıların tanımı.**
- **Durum sayıları ve arşiv sayısı `archived` bayrağından bağımsızdır.**
  - `StatusCounts` arşivde olmayan araçları durumlarına göre sayar; `ArchivedCount` arşivdeki
    araçları sayar.
  - Bu, `0012b` D35'in "liste ve sayaç aynı evreni sayar" kuralına bilinçli bir istisnadır: bu iki
    alan liste ekranında gösterilmez, envanterin tamamını anlatır. Alanların belge yorumu bunu
    yazar.
  - **Kova anahtarı aracın bayrağından gelir (CLARIFY B2):** `vehicle.IsArchived ? archived :
    listing.Status`. Bir araç tam olarak bir kovaya düşer. Arşiv evreninin bugünkü tanımı
    (`Evren(...)`) bayrak olduğu için kova ondan ayrışmaz. Bayrağı arşivli ama ilanı `Draft` olan
    araç `archived` kovasına düşer, `draft`'a düşmez (AC-76).
  - Tutarlılık: `draft + published + reserved + sold` = `archived=false` yanıtının `TotalCount`'u.
  - *AP-08 notu (Proje Yöneticisi kararı, 2026-11-29):* komutla üretilemeyen tutarsız satır `draft`
    sayılır. Bayrağı `false` iken ilanı `Archived` olan ya da ilanı hiç olmayan araç bu kovaya
    düşer, toplam her veride tutar; özet bunu günlüğe yalnız sayıyla `Warning` olarak yazar.
    Bu toplam ile `ArchivedCount`'un toplamı `archived=true` yanıtının `TotalCount`'udur.
  - Tutarlılığın aynı yanıtta kırılmaması için `TotalCount` aynı gruplu sorgudan türetilir.
  - **Tek gruplu sorgu (şart (a)):**
    - Dört durum sayısı, arşiv sayısı ve `TotalCount` **tek bir** EF komutundan gelir: `vehicles ⋈
      listings`, yukarıdaki kova anahtarına göre `GROUP BY`.
    - Durum başına ayrı `COUNT` yoktur; `TotalCount` için ayrı bir `COUNT` de yoktur.
    - `TotalCount(archived=false)` arşiv dışı dört kovanın toplamıdır. `TotalCount(archived=true)`
      beş kovanın toplamıdır.
    - İkisi de bugünkü `Evren(...)` sayımıyla birebir aynıdır, bu yüzden `0012b` D35 testleri
      değişmez.
    - Bugünkü `CountAsync` (`VehicleAdminQueries.cs:80`) bu sorguya katılır.
  - **Komut sınırı:** sayılan komutlar yalnız bu isteğin TraceId'sini taşıyan **`vehicle_catalog`
    şemasındaki** EF komutlarıdır (`AlanAyariZinciriTests.cs:651` `AyarKomutu` deseni). Kimlik
    doğrulamanın oturum komutları (Identity şeması, bugün 3) sayılmaz. VehicleCatalog komutu, zorunlu
    alan varken ≤ **4**:
    1. gruplu sayım;
    2. çeviri taraması;
    3. alan ayarı okuması;
    4. eksik bilgi taraması.
    Zorunlu alan yokken ≤ **3**. Bu, kodun okunmasıyla çıkarıldı (bugün aynı istek: `CountAsync` +
    tarama + ayar + araçlar = 4). Uygulama planı main'de aynı isteği ölçer ve sayıyı PR'a yazar.
    Ölçüm farklıysa sınır Proje Yöneticisi kararıyla düzeltilir.
  - **Ayar kurulumu:** "zorunlu alan varken" ölçümü global alan ayarını değiştirir. Bu yüzden `0030`
    AC-76 kapısına tabidir: ayar `try`'da kurulur, `finally`'de `ResetSettingsAsync` ile tohuma
    döner.
- **"Eksik bilgi" sayısı `0030` D16 ile aynıdır.** Pano özeti **`archived=false`** ile okur: araç
  listesi ekranının varsayılan görünümüyle aynı çağrı, aynı `EksikBilgiVar` kuralı, aynı evren.
  Pano ikinci bir eksik bilgi kuralı yazmaz.
- **Son araçlar:** arşivde olmayanlar; `updated_at` azalan, eşitlikte kimlik (`0010b` D25). Kutu en
  çok beş satır basar, sunucu fazlasını dönse bile.
- **Taslakta bekleyen sayfa:** en az bir dilinin **kayıtlı** satırı `draft` olan sayfa.
  - Kaydı olmayan dil sayılmaz; o "eksik dil"dir ve içerik ekranında ayrı gösteriliyor.
  - Sistem sayfaları da sayılır.
  - **Taslakta bekleyen SSS** aynı kuralla sayılır.
  - Kural saf bir fonksiyondur ve testi dil satırı tablosundan koşar.

**D18 — Kutu durumları.**
- **Yükleniyor:** her kutu kendi iskeletini basar; Pano başlığı ve gezinme beklemeden görünür.
- **Paralellik (şart (b)):**
  - Kutuların istekleri **aynı anda** başlar. Hiçbir kutu isteğini başka bir kutunun yanıtına,
    `/me` dışında bir isteğe ya da bir `await` zincirine bağlamaz.
  - İçerik kutusunun iki isteği (`pages`, `faq`) kendi içinde de paraleldir (`Promise.all`).
  - Her kutu kendi yanıtı gelince basılır. Pano bütün kutuları bekleyen bir `Promise.all` ile
    basılmaz; bir kutunun yavaşlığı ya da hatası öbürlerini geciktirmez.
- **Hata:**
  - `500` ya da ağ hatasında kutu kendi hata metnini ve "Tekrar dene"yi gösterir. "Tekrar dene"
    yalnız o kutunun isteğini yineler; öbür kutular etkilenmez.
  - `401` D8'e gider.
  - `403` kutuyu gizler: hata ya da giriş ekranı gösterilmez (X4).
- **Boş:**
  - Araç sayıları kutusu, hiç araç yoksa (`TotalCount` 0 ve `ArchivedCount` 0) "Henüz araç yok"
    der ve "Araç ekle" bağlantısı verir (`/admin/vehicle-new`).
  - Son araçlar kutusu boşsa "Henüz araç yok" der.
  - İçerik kutusu, iki sayı da 0 ise "Taslakta bekleyen içerik yok" der.
  - Sıfırdan farklı bir sayı varken sıfır olan sayılar `0` olarak gösterilir.
- **Hiç kutu yok:** rolün görebildiği kutu yoksa Pano bir boş durum basar ("Pano'da gösterilecek
  bilgi yok. Menüdeki ekranları kullanabilirsiniz.") ve hiçbir istek atmaz. Bugünkü rollerde
  oluşmuyor (Araçlar herkese açık); D4 kayıt defterinin argümanıyla ölçülür.
- Her kutunun tek bağlantısı vardır:
  - araç sayıları → `/admin/vehicles`;
  - son araçlar → satır başına düzenleme ekranı ve "Tüm araçlar" → `/admin/vehicles`;
  - içerik → `/admin/content`.

**D19 — Arapça ve 320 px.**
- Kutu ızgarası `repeat(auto-fill, minmax(min(100%, 18rem), 1fr))` benzeri bir kuralla diziliyor:
  320 px'te tek sütun, yatay kaydırma yok.
- Yalnız mantıksal CSS özellikleri (C8). Araç model adı `dir="auto"`. Sayılar Latin rakam (C6).
  Tarih `formatDateTime`.
- Arapça panelde etiket ile sayı aynı satırda kalır; sayı ayrı bir öğedir.

**D20 — e2e yardımcılarının giriş adresi `/admin/staff`.**
- `girisYap` (`giris.ts:137`) ve `yoneticiOlarakGirAsync` (`giris.ts:256`) `goto('/admin')` yerine
  `goto('/admin/staff')` yapar. Dönüş D5'e göre oraya olur, yani bu yardımcıları kullanan 26 yer
  bugünkü gibi Personel ekranında devam eder.
- İki yardımcı, **her dalda** dönmeden önce `toHaveURL(/\/admin\/staff$/)` ölçer (CLARIFY B5):
  çerezle giriş dalında, gerçek giriş dalında ve ikinci adım dalında. Dönüş kuralı kırılırsa
  yardımcı kendi satırında düşer; kusur, Personel öğesini bulamayan testlere dağılmaz.
- `oturumuBirakAsync` (`giris.ts:386`) kökte kalır; oturumsuz kök giriş formunu basıyor.
- Açıkça `goto('/admin')` yapıp Personel öğesi bekleyen 10 satır `goto('/admin/staff')` olur (test
  tablosu).
- Pano'yu ölçen yeni e2e'ler kökü açıkça açar.

*Gerekçe:* 36 yerin 26'sı iki yardımcıdan geçiyor. Yardımcının adresi, testin ölçtüğü kriteri
değiştirmiyor; bu testler Personel ekranını ölçüyor, açılışı değil.

*Bedel:* yardımcılar artık girişin dönüş kuralına da bağlı. D5 kırılırsa birçok e2e birlikte
kırılır. Bu kabul edilebilir: kural kırıldığında sinyal yüksek olur.

---

## Sahibe sorular

> Sade dille, öneriyle. Cevaplanana kadar öneri geçerli sayılır.

**SS1–SS5:** cevaplandı (başlıktaki not). SS2 ve SS3 SS1'in cevabıyla düştü.

**SS6 — Rezerve araçlar Pano'da nasıl sayılsın?**

Seçtiğiniz dört sayı (yayında, taslak, satıldı, arşivde) rezerve araçları içermiyor. Rezerve araç
vitrinde "rezerve" etiketiyle görünüyor.
- **(a) Öneri:** beşinci bir sayı olarak "Rezerve" de gösterilsin. Sayıların toplamı araç sayısını
  verir ve kaybolan araç olmaz.
- (b) Rezerve araçlar "yayında" sayısına katılsın. Dört sayı kalır, ama "yayında" ile vitrindeki
  "rezerve" etiketi karışabilir.

---

## Bilerek değişecek eski testler

> Revizyon 1'de yeniden tarandı:
> - `frontend/src`: `'/admin'`, `adminPath()`, `adminPath('staff')`, `view: 'staff'`,
>   `admin-no-access`, `401`, `no_session`, `password-changed`, `VehicleAdminSummary`,
>   `fetchVehicleSummary`, `fetchVehicles(`;
> - `frontend/e2e`: `goto('/admin')`, `admin-no-access`, `toHaveURL`, `page.url()` ve kısa bir betik.
>   Betik `yoneticiOlarakGirAsync`/`girisYap`/`goto('/admin')`'dan sonra, araya başka bir `goto`
>   girmeden kullanılan Personel öğelerini (`Ad soyad`, `staff-*`, `confirm-*`, `deactivate-*`,
>   `admin-no-access`) satır satır listeledi;
> - `tests/`: `VehicleAdminSummaryDto`, `summary`, `Status401`, `/admin`.
>
> Her vitest ve Host satırı için e2e ikizi arandı.

| Test | Bugün | 0031'den sonra | Neden | e2e ikizi |
|---|---|---|---|---|
| `route.test.ts:75-77` | `parseRoute('/admin')` → `view: 'staff'` | → `view: 'dashboard'`. Assert değişir, ad aynı. | D1 | — |
| `StaffListPage.test.tsx:121-134` `AC-59` | Liste yükleme `401 identity.no_session` → `staff-error` | Taklit `500` olur. Teknik ayrıntı iddiası aynı. | D8 | yok |
| `VehicleListPage.test.tsx:239` `0010b/AC-23` ve özet taklidi kuran öbür vitest'ler | Özet taklidi `{totalCount, translationIncompleteCount, missingRequiredInfoCount}` | Taklide `statusCounts` ve `archivedCount` eklenir (tip zorunlu). Assert aynı. | D16 | — |
| `YonetimListesiTests.cs:238, 245` · `YonetimListesiArsivTests.cs:75` (`0010b`/AC-23, `0012b` D35) | Özetin üç alanı, bayrağa bağlı | **Değişmez**: üç alanın anlamı ve bayrağa bağlılığı aynı (D17). Yanıta iki alan eklenir. | D16, D17 | `arac-duzenleme.spec.ts` özeti saymıyor |
| `e2e/giris.ts:137` (`girisYap`), `:256` (`yoneticiOlarakGirAsync`) | `goto('/admin')` | `goto('/admin/staff')` | D20 | — |
| **Yardımcı değişir:** `e2e/giris.ts` `girisYap` (`:131-160`) ve `yoneticiOlarakGirAsync` (`:250-271`), her dönüş dalı | Yalnız `admin-shell` ya da son ekranı bekliyor | Dönmeden önce `toHaveURL(/\/admin\/staff$/)` ölçer: çerez dalı, gerçek giriş dalı, ikinci adım dalı. Zorunlu parola ve kurulum ekranında da adres `/admin/staff`'tır, çünkü giriş formu orada basıldı. | D20 (CLARIFY B5) | — |
| Kanıt: `0006-ac54.png`, `0006-ac55.png` (`evidence-0006.spec.ts`) · `0022-ac28.png` (`evidence-0022.spec.ts:636-640`) | Panel kabuğu ya da gezinme görüntüsü | **Yeniden üretilmez.** Testler yeşil kalır. Görüntüde Pano bağlantısı olmaması bilinçlidir: eski kanıt kendi kartının anını belgeler. `EVIDENCE_WRITE` yalnız 0031'in spec dosyalarıyla koşar (`evidence-write-tam-kosu`). | D9, D13 (CLARIFY B4) | — |
| Yardımcıyla giren ve Personel öğesi bekleyen 26 yer: `admin.spec` 81, 101, 118, 142 · `evidence-0006` 107, 126, 143, 163, 180 · `evidence-0008` 67, 79, 95, 107, 128, 148, 172, 200, 242, 257, 277, 286 · `evidence-0010a` 200, 248 · `evidence-0010b` 229, 275 · `evidence-0013` 199 | Kökte Personel | **Değişmez** (D20 yardımcıları `/admin/staff`'a taşıyor). `admin.spec:151`, `evidence-0008:279` ve `evidence-0006:169`'un "erişim yok" iddiaları da değişmez (D9). | D20 | — |
| Açık `goto('/admin')` + Personel öğesi, 10 satır: `evidence-0008:319` · `evidence-0012a:413` · `evidence-0012b:320` · `evidence-0012c:235` · `evidence-0013:242` · `evidence-frontend-002:231` · `giris.ts:327` · `icerik.spec:579` · `iki-adimli.spec:199` · `parca-haritasi.spec:139` | Kökte Personel ekleme formu ya da tablo | `goto('/admin/staff')` | D1, D20 | — |
| Öbür `goto('/admin')` satırları: `admin.spec` 69, 163 · `evidence-0006` 48, 56, 90 · `evidence-0013` 54, 123 · `iki-adimli` 51, 62, 72, 101, 143, 182 · `giris.ts:386` | Oturumsuz kökte giriş formu ya da yalnız `admin-shell` | **Değişmez**: oturumsuz kök giriş formunu basıyor, `admin-shell` Pano'da da var | D3 | — |
| `AdminApp.test.tsx:58-176` `AC-24`, `AC-27`, `0008/AC-2`, `AC-3`, `AC-4` | `<AdminApp />` varsayılan `staff` | **Değişmez** (D1 varsayılanı korur) | D1 | yukarıdaki üç e2e |
| `AdminApp.test.tsx:232-287` `0013/R7` | `assign(adminPath())` | **Değişmez**: jsdom `pathname` `/`, yardımcı `/admin`'e düşer, `adminPath()` = `/admin` | D5 | `evidence-0013` |
| `AdminApp.test.tsx` gezinme iddiaları | Bağlantılar tam liste olarak sayılmıyor (doğrulandı) | **Değişmez**; Pano bağlantısı eklenir | D13 | `evidence-0020:769`, `evidence-0021:690` gezinmede belirli bağlantıları arıyor, değişmez |
| `LoginPage.test.tsx`, `StaffRowActions.test.tsx`, `staffActionState` | Geri çağrı ve bayrak | **Değişmez** | D8, D11 | `iki-adimli.spec.ts` |
| Panel ekranı vitest'leri (`MarkaPaneli`, `GaleriPaneli`, `AracAlanlariPaneli`, `GaleriLogosuPaneli`, `IcerikPaneli`, `AnaSayfaMetinleriPaneli`) | `view` açıkça veriliyor | **Değişmez** | — | — |
| `evidence-0020`, `0021`, `0022` ve `AracAlanlariPaneli:126` açık adreste `admin-no-access` | — | **Değişmez** (D7) | — | — |
| Host `OturumBoruHattiTests`, `*ZinciriTests` (`401`) | Uç `401` | **Değişmez** | — | — |
| `IcerikPaneli.test.tsx:165` `0017/AC-111` — **tablo dışı, Proje Yöneticisi onaylı (2026-11-29, AP-08)** | İçerik Editörü gezinmesi tam liste: `['İki adımlı doğrulama', 'Araçlar']` | Başına `'Pano'` eklenir | D13 | Tarama: panel gezinmesini tam liste sayan başka vitest ya da e2e yok (`getAllByRole('link')`, `nav-link`, `toHaveCount` tarandı; `HomePage`, `kabuk.spec` vitrin) |

---

## Acceptance Criteria

> Test türü köşeli parantezde: **[V]** vitest, **[E]** e2e, **[H]** Host testi (ortam açıkça kurulur,
> `0029` D9; ortak veritabanında fark ölçülür), **[Ö]** ölçüm (PR'da). `[görsel]` görsel kanıt ister.

### Adresler (D1, D3)

- **AC-1.** [V] `parseRoute('/admin')` → `{ kind: 'admin', view: 'dashboard' }`.
- **AC-2.** [V] `parseRoute('/admin/staff')` → `{ kind: 'admin', view: 'staff' }`.
- **AC-3.** [V] Tanınmayan panel alt yolu (`/admin/yok`, `/admin/staffx`) `dashboard`'a çözülür,
  `staff`'a çözülmez.
- **AC-4.** [V] `adminPath()` = `adminPath('dashboard')` = `/admin`; `adminPath('staff')` =
  `/admin/staff`. Öbür görünümlerin adresleri değişmez.
- **AC-5.** [V] Yönetici gezinmesindeki Personel bağlantısının `href`'i `/admin/staff`'tır.

### Pano ve görünürlük (D2, D3, D13)

- **AC-6.** [V] Oturumu olan Yönetici kökte Pano'yu görür: araç sayıları, son araçlar ve taslak
  içerik kutuları. Adres `/admin` kalır.
- **AC-7.** [V] Oturumu olan Satış Danışmanı kökte Pano'yu görür: araç sayıları ve son araçlar
  kutuları. İçerik kutusu yoktur, `/api/admin/content/*` isteği gitmez ve `admin-no-access` yoktur.
- **AC-8.** [V] Oturumu olan İçerik Editörü kökte Pano'yu görür; üç kutu da vardır.
- **AC-9.** [V] Tanınmayan bir rol kodu (`'auditor'`) kökte Pano'yu görür; yalnız araç kutuları
  vardır.
- **AC-10.** [V] Tanınmayan alt yolda (`/admin/yok?x=1#y`) Pano basılır. Adres
  `history.replaceState` ile `/admin`'e düzeltilir: `pushState` ve `location.assign` çağrılmaz,
  `history.length` artmaz.
- **AC-11.** [V] Her rol için (`manager`, `sales_advisor`, `content_editor`, tanınmayan) bir kutu
  yalnız, D2'deki ekranı o role erişim yüklemine göre açıksa görünür. Test kayıt defterini ve
  yüklemi aynı kaynaktan okur, rolleri elle saymaz.
- **AC-12.** [V] Her rolün gezinmesinde ilk bağlantı Pano'dur (`href="/admin"`). Pano'da tam olarak
  bir bağlantı `aria-current="page"` taşır: Pano.
- **AC-13.** [V] Kökteki sorgu dizesi Pano'yu değiştirmez: `/admin?returnUrl=https://evil.example`
  Pano'yu basar ve hiçbir gezinme yapmaz.
- **AC-14.** [V] Oturum yokken kök giriş formunu basar ve adres `/admin` kalır.
- **AC-15.** [E] `[görsel]` Gerçek girişle yeni bir Satış Danışmanı (ilk parola değişikliğinden
  sonra) `/admin`'de Pano'yu görür. Araç kutuları vardır, içerik kutusu ve `admin-no-access` yoktur.
  Kanıt: `0031-ac15.png`.
- **AC-16.** [E] `[görsel]` Gerçek girişle yeni bir İçerik Editörü `/admin`'de üç kutulu Pano'yu
  görür. Kanıt: `0031-ac16.png`.

### Dönüş adresi (D5, D11)

- **AC-17.** [V] Oturumsuz `/admin/vehicles/abc?x=1` adresinde parola fazıyla tamamlanan giriş
  `location.assign('/admin/vehicles/abc?x=1')` yapar.
- **AC-18.** [V] Aynı adreste ikinci adım **kodu** ile tamamlanan giriş aynı hedefe gider.
- **AC-19.** [V] Aynı adreste **kurtarma kodu** ile tamamlanan giriş aynı hedefe gider.
- **AC-20.** [V] Kapılı oturumda kurulumu biten personelin "Devam et"i bulunulan adrese
  (`/admin/content/home`) tam gezinme yapar. Kurulum ekranı zaten yapılmış kurulum bulursa da aynı
  hedefe gider.
- **AC-21.** [V] Zorunlu parola değişikliği bittiğinde "Giriş ekranına dön" bağlantısının `href`'i
  bulunulan adrestir (`/admin/vehicles/abc`). Elle yazılmış `/admin` yoktur.
- **AC-22.** [V] Bulunulan adres `/admin/password` iken "Giriş ekranına dön" ve giriş dönüşü
  `/admin` olur.
- **AC-23.** [V] `#` parçası dönüşte atılır: `/admin/vehicles#ust` → `/admin/vehicles`.
- **AC-24.** [V] Çıkış her adreste `/admin`'e tam gezinme yapar.
- **AC-25.** [E] Oturumsuz `/admin/vehicles/{id}` açılır. Giriş formu o adreste basılır, gerçek
  giriş yapılır ve kişi aynı aracın düzenleme ekranındadır. Ölçüm ikinci adımı olmayan bir rolle
  yapılır (`e2e-ardisik-kosu-kilitler`).

### Açık yönlendirme (D6)

- **AC-26.** [V] Dönüş yardımcısı şu girdilerin her birinde `/admin` döndürür:
  - `//evil.example/admin`;
  - `/\evil.example`;
  - `https://evil.example/admin`;
  - `javascript:alert(1)`;
  - `/tr/cars`;
  - boş yol.
  Panel içi bir yolda (`/admin/brands/x?y=1`) o yolu döndürür.
- **AC-27.** [V] Oturumsuz `/admin?returnUrl=https://evil.example&next=//evil.example&redirect=https://evil.example`
  adresinde giriş sonrası hedef aynı kökenli `/admin?returnUrl=…` adresidir. `location.assign`'a
  verilen değer `/` ile başlar ve `//` ile başlamaz.
- **AC-28.** [V] Panel kaynağında (`src/app/admin/**`, `src/features/**/admin/**`,
  `src/features/identity/**`, panel yardımcıları) `returnUrl`, `returnTo`, `next`, `redirect`,
  `continue` ya da `from` adlı bir sorgu parametresinin okunması yoktur. Kapı `searchParams.get`,
  `URLSearchParams(...).get` ve `location.search` ayrıştırmasını tarar.
- **AC-29.** [Ö] AC-28'in negatif kanıtı PR'da. Kapı, panel dışı bir sabotaj klasörüne konan
  `new URLSearchParams(location.search).get('next')` satırında kırmızı verir ve satır kaldırılınca
  yeşile döner. Pozitif kontrolle koşulur (`kapi-sabotaj-kumesiyle-dogrulanir`).
  *AP-08 notu (Proje Yöneticisi, 2026-11-29, QA 2 turu):* kapı artık bütün `src`'yi tarıyor; "panel dışı
  sabotaj klasörü" yerine sabotaj satırı gerçek bir panel dosyasına (`AdminApp.tsx`) konur ve kırmızı
  görülür. QA 2'nin kaçak biçimleri `panelKapilari.test.ts`'te QA'nın dosya yollarıyla katalog
  satırıdır.

### Yetkisiz dönüş adresi (D7, D9)

- **AC-30.** [V] Oturumsuz `/admin/branches` adresinde giriş yapan Satış Danışmanı, sayfa yeniden
  açılınca `admin-no-access` görür. `login-form` yoktur ve şube isteği gitmez.
- **AC-31.** [V] Oturumsuz `/admin/staff` adresinde giriş yapan İçerik Editörü `admin-no-access`
  görür. `staff-table` yoktur ve personel isteği gitmez.
- **AC-32.** [E] Satış Danışmanı gerçek girişten sonra `/admin/staff`'ı açar. `admin-no-access`
  vardır; `staff-table`, `add-staff-form` ve `deactivate-*` yoktur (`0008` AC-2/AC-4 yeni adreste).
- **AC-33.** [E] AC-32'nin danışmanı `/admin/staff`'ta giriş ekranına yönlendirilmez. Sayfa
  yenilendikten sonra da `admin-no-access` görünür ve `login-form` yoktur (döngü yok).

### Oturum düştü (D8)

- **AC-34.** [V] Aşağıdaki panel görünümlerinin ve üç Pano kutusunun her birinde ilk yükleme isteği
  gövdesiz `401` (`ApiError('api.unavailable', null, 401)`) aldığında kabuk bulunulan adrese
  `location.assign` yapar; "getirilemedi" basılmaz.
  - `staff`, `vehicles`, `vehicle-new`, `vehicle-edit`, `vehicle-media`, `two-factor`;
  - `content`, `content-edit`, `content-home`;
  - `gallery`, `branches`, `branch-edit`;
  - `brands`, `brand-edit`;
  - `field-settings`.

  Test tek bir görünüm ve kutu listesinden koşar. `branch-new` ve `password` yükleme isteği
  yapmadığı için listede yok (`BranchEditPage.tsx:127` yalnız kimlikle yükler); onların eylem
  `401`'i AC-36'nın kapsamındadır.
- **AC-35.** [V] AC-34 `identity.no_session` koduyla gelen `401` için de geçerlidir. Bu, en az iki
  görünümde ve bir Pano kutusunda ölçülür.
- **AC-36.** [V] Bir **eylem** isteğinin `401`'i aynı yolu izler. Ölçüm araç düzenleme kaydetmesi ve
  personel pasifleştirmesiyle yapılır. Pasifleştirmenin hedefi artık `adminPath()` değil, bulunulan
  adres (`/admin/staff`).
- **AC-37.** [V] İkinci adım kurulumunda yanlış onay kodu (`401 identity.two_factor_invalid`) gezinme
  **yapmaz**; ekran kendi hatasını gösterir ve `location.assign` çağrılmaz.
- **AC-38.** [V] Yükleme isteğinin `403`'ü gezinme yapmaz (`0006` AC-27); `500` de yapmaz.
- **AC-39.** [E] Yönetici bir aracın düzenleme ekranını açar, ardından oturum çerezi silinir ve
  kaydetme düğmesine basılır. Giriş formu aynı adreste görünür. Kriter paylaşılan oturumu bozmayacak
  biçimde kurulur: ya `yoneticiOlarakGirAsync` çerezi yeniden yazar ya da ikinci adımı olmayan bir
  rol kullanılır.

### İlk paket ve belgeler (D12, D14, D15)

- **AC-40.** [Ö] İlk paket (gzip) main'e göre ≤ **+24 B**. main ve head aynı komutla derlenir;
  sayılar ve panel parçasının büyümesi PR'da tabloyla verilir.
- **AC-41.** [H] `GET /admin/staff` (oturumsuz) `GET /admin` ile aynı panel belgesini, aynı
  `Content-Type` ve aynı `noindex` başlığıyla döndürür.
- **AC-42.** [Ö] Vitrin girişinin derleme çıktısında şu modüller yoktur: Pano, kutu kayıt defteri,
  kutular, dönüş yardımcısı ve oturum düştü yardımcısı. Ölçüm Vite manifestinden ya da kaynak
  haritasından yapılır.
- **AC-43.** [V] Pano'nun yeni anahtarları TR, AR ve EN'de var; eksik anahtar ve elle yazılmış metin
  kapıları yeşil. Talep ya da bülten kutusuna ait anahtar yoktur (D4).
- **AC-44.** `docs/frontend.md` § 2 D14'ün beş kuralını taşır.

### Özet ucu (D16, D17)

- **AC-45.** [H] `GET /api/admin/vehicles/summary` yanıtı `statusCounts` (`draft`, `published`,
  `reserved`, `sold`) ve `archivedCount` taşır. `totalCount`, `translationIncompleteCount` ve
  `missingRequiredInfoCount` aynı adlarla kalır.
- **AC-46.** [H] Farkla ölçülür:
  - yeni bir taslak araç `draft`'ı ve `archived=false` `totalCount`'unu 1 artırır;
  - yayına alınca `draft` 1 azalır, `published` 1 artar;
  - rezerve, satış ve arşivleme aynı biçimde tek kovadan ötekine geçirir;
  - arşivleme `archivedCount`'u 1 artırır ve `archived=false` `totalCount`'unu 1 azaltır.
- **AC-47.** [H] Aynı yanıtta `draft + published + reserved + sold` = `totalCount`
  (`archived=false`).
- **AC-48.** [H] `statusCounts` ve `archivedCount` `archived=true` ve `archived=false` isteklerinde
  aynıdır. `missingRequiredInfoCount` ve `translationIncompleteCount` bugünkü gibi bayrağa bağlıdır;
  `0012b` D35 ve `0030` D16 testleri değişmeden yeşil.
- **AC-49.** [H] Özet yanıtı `Cache-Control: no-store` taşır.
- **AC-50.** [H] Özet ucu üç rolün oturumunda `200`, oturumsuz `401` döner.

### Pano kutuları (D2, D16–D19)

- **AC-51.** [V] Araç sayıları kutusu beş sayıyı `vehicle.status.*` etiketleriyle gösterir: yayında,
  rezerve, taslak, satıldı, arşiv. Eksik bilgi sayısını `missingRequiredInfoCount`'tan gösterir.
  Özet `archived=false` ile istenir; casus bayrağı ölçer.
- **AC-52.** [V] Aynı özet taklidinde Pano'nun eksik bilgi sayısı, araç listesi ekranının varsayılan
  görünümündeki sayıyla aynıdır (`0030` D16).
- **AC-53.** [V] Son araçlar kutusu listeyi `page=1`, `sort=last-updated`, `pageSize=5`,
  `archived=false` ile ister.
  - Sunucu altı kayıt dönse de en çok beş satır basar.
  - Her satır model adını (`dir="auto"`), yılı, durum etiketini ve `formatDateTime` ile güncelleme
    zamanını gösterir.
  - Satır `vehicleEditPath(id)`'e bağlantıdır.
- **AC-54.** [V] Taslak sayımı bir dil satırı tablosundan koşar:
  - Bir sayfanın kayıtlı tek dili `draft` ise sayfa sayılır.
  - Tüm kayıtlı dilleri `published` ise sayılmaz; bir dili hiç kayıtlı değilse bu tek başına
    saydırmaz.
  - SSS için aynı tablo geçerlidir.
- **AC-55.** [V] Her kutu kendi yükleniyor hâlini basar. Pano başlığı ve gezinme kutuların yanıtını
  beklemeden görünür.
- **AC-56.** [V] Bir kutunun isteği `500` dönünce yalnız o kutu hata metnini ve "Tekrar dene"yi
  gösterir; öbür kutular hazır hâldedir. "Tekrar dene" yalnız o kutunun isteğini yineler.
- **AC-57.** [V] Bir kutunun isteği `403` dönünce o kutu basılmaz. Hata metni, `login-form` ve
  gezinme yoktur.
- **AC-58.** [V] Hiç araç yokken araç sayıları kutusu "Henüz araç yok" der ve `/admin/vehicle-new`'e
  bağlantı verir. Son araçlar kutusu da "Henüz araç yok" der.
- **AC-59.** [V] İki taslak sayısı da 0 iken içerik kutusu "Taslakta bekleyen içerik yok" der.
  Sayılardan biri sıfırdan farklıyken öbürü `0` olarak gösterilir.
- **AC-60.** [V] Pano'ya rolün göremeyeceği kutulardan oluşan bir kayıt defteri verildiğinde Pano
  boş durumunu (`dashboard-empty`) basar ve hiçbir istek gitmez.
- **AC-61.** [V] Kayıt defteri genişletilebilir:
  - Pano'ya dördüncü bir test kutusu eklenmiş bir kayıt defteri verilince kutu sırasıyla basılır;
    Pano bileşeninin kaynağı değişmez.
  - Uygulamanın kayıt defteri tam üç kayıt taşır.
  - Talep ya da bülten kaydı yoktur.
- **AC-62.** [V] Kutu hatalarında HTTP durum kodu, hata kodu, `traceId`, uç yolu ve istisna metni
  görünmez.
- **AC-63.** [E] `[görsel]` Arapça tercih eden personelin Pano'su `dir="rtl"`. Sayılar Latin rakam,
  etiketler Arapça; hiçbir kutuda ham anahtar görünmez. Veriler taklit edilir. Kanıt:
  `0031-ac63-ar.png`.
- **AC-64.** [E] `[görsel]` 320 px genişlikte kutular tek sütundur ve yatay kaydırma yoktur
  (`document.documentElement.scrollWidth ≤ clientWidth`). Kanıt: `0031-ac64.png`.
- **AC-65.** [E] Yönetici paylaşılan oturumla `/admin`'i açar ve üç kutuyu görür. Son araçlar
  kutusundaki bir satıra tıklayınca o aracın düzenleme ekranı açılır. Ortak veritabanında sayılar
  mutlak değerle ölçülmez.
- **AC-66.** [E] Pano ve kutular masaüstü ve mobil projelerinde ölçülür. Pano alan ayarını
  değiştirmediği için `ortak-ayar` projesine girmez (`0030` D17).
- **AC-67.** [V] Kutuların bağlantıları D18'deki hedeflere gider. Kutu sayıları bağlantı
  değildir (X6).

### Ek şartlar (Proje Yöneticisi, 2026-11-29)

- **AC-68.** [H] (a) `GET /api/admin/vehicles/summary?archived=false` isteğinin EF komutları **o
  isteğin TraceId'siyle ve `vehicle_catalog` şemasıyla** süzülür (`AlanAyariZinciriTests.cs:133` ve
  `:651` desenleri; zaman penceresi değil). Kimlik doğrulamanın komutları sayılmaz.
  - VehicleCatalog komutu, zorunlu alan varken ≤ **4**, zorunlu alan yokken ≤ **3**.
  - main'deki ölçüm PR'a yazılır.
  - Zorunlu alan kurulumu `finally` + `ResetSettingsAsync` ile tohuma döner (`0030` AC-76 kapısı).
  - Durum ya da arşiv sayımı yapan komutlardan tam olarak biri `GROUP BY` içerir.
  - `listing` tablosunu sayan ikinci bir `COUNT` komutu yoktur.
  - Ölçüm `archived=true` için de tekrarlanır.
- **AC-69.** [H] (a) **Aynı süzgeçle** (TraceId + `vehicle_catalog`) AC-68'in ölçümünde komut sayısı
  sıfırdan büyüktür ve gruplu sayım komutu süzgeçte görünür. Bu bir pozitif kontrol: süzgeç boş bir kümeyi saymaz
  (`kapi-sabotaj-kumesiyle-dogrulanir`). Yanıt `Cache-Control: no-store` taşır (AC-49 ile aynı
  istekte).
- **AC-70.** [V] (b) Dört kutu isteğinin taklitleri **hiç çözülmeyen** sözlerle kurulur
  (`summary`, `vehicles`, `pages`, `faq`). Pano basıldıktan sonra dört çağrı da yapılmıştır; hiçbiri
  bir başkasının çözülmesini beklemez.
- **AC-71.** [E] (b) `page.route` ile `GET /api/admin/vehicles/summary` 3 sn geciktirilir.
  - Son araçlar ve içerik kutuları, özet yanıtı gelmeden **önce** hazır hâlde görünür; araç sayıları
    kutusu o sırada yükleniyordur.
  - Ölçüm, kutunun görünme anını özet yanıtının geliş anıyla karşılaştırır.
  - Aynı test özet ucunu `500` ile de çevirir: öbür iki kutu yine hazır basılır.
- **AC-72.** [Ö] (c) AC-11'in negatif kanıtı PR'da. İçerik kutusunun kaydındaki ekran `content`'ten
  herkese açık bir ekrana (`vehicles`) çevrilir. Satış Danışmanı için AC-11 ve AC-7 kırmızı verir,
  çünkü içerik kutusu basılır ve `/api/admin/content/pages` isteği gider. Geri alınınca ikisi de
  yeşile döner. Önce `git diff` ile sabotajın uygulandığı doğrulanır.
- **AC-73.** [V] (d) Son araçlar kutusundaki her bağlantının `href`'i `vehicleEditPath(id)`'dir:
  `^/admin/vehicles/[^/]+$` kalıbına uyar. Hiçbiri vitrin adresi (`/{locale}/cars/…`) ya da slug
  taşımaz. [E] ikizi: Pano'daki her satırın `href`'i aynı kalıba uyar ve tıklanınca
  `vehicle-edit` ekranı açılır.
- **AC-74.** [E] (d) Yeni bir araç oluşturulur ve arşivlenir; arşivleme `updated_at`'i güncelleyip
  güncellemediğinden bağımsız ölçülür. Pano açılınca o aracın kimliği son araçlar kutusunun hiçbir
  bağlantısında yoktur. [V] ikizi: kutu listeyi `archived=false` ile ister (AC-53) ve taklit
  arşivli bir kayıt dönse bile durumu `archived` olan satırı basmaz.

### CLARIFY (QA 1, 2026-11-29)

- **AC-75.** [V] (B3) Bir panel ekranının ya da Pano kutusunun isteği `403 identity.no_session`
  (kökenler arası red, `CrossOriginGuard`) alınca gezinme **yapmaz**. `location.assign` çağrılmaz;
  ekran ya da kutu kendi `403` davranışını gösterir (D18: kutu gizlenir).
- **AC-76.** [H] (B7) Bayrağı arşivli (`is_archived = true`) ama ilanı `Draft` olan bir araç
  kurulur. Kurulum doğrudan veritabanına yazılabilir, çünkü bu durum komutla üretilemiyor.
  - `archivedCount` 1 artar; `draft` artmaz; `archived=false` `totalCount`'u artmaz (farkla
    ölçülür).
  - Negatif kanıt PR'da: kova anahtarı `listing.Status`'a çevrilince kırmızı.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi. — 76/76; kriter → test tablosu #156 gövdesinde. AP-08: AC-29 metni, D17 tutarsız satır, AC-111.
- [x] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0031-ac<n>.png`):
      AC-15, AC-16, AC-63 (Arapça) ve AC-64 (320 px); kutu yükleniyor, hata ve boş durumları dâhil. — `docs/evidence/0031-*.png` (ac15, ac16, ac63-ar, ac64, boş, hata, yükleniyor); 0006-ac54/55 ve 0022-ac28 yeniden üretilmedi.
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (AC-41, AC-45–AC-50); Host testleri ortamı açıkça
      kurar ve ortak veritabanında fark ölçer. — Host 965 (`PanoOzetiZinciriTests` kendi DB'siyle); AC-68 vehicle_catalog komutu 3/4, main ile aynı.
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok. — Architecture 130/130 (kapanış commit'inde yeniden koşuldu).
- [x] <!-- DoD:T5 --> Yeni migration **yok**. — migration yok.
- [x] <!-- DoD:T6 --> Pano'nun çeviri anahtarları TR/AR/EN üçünde de eklendi; eksik anahtar kontrolü yeşil. — üç küme; anahtar kapısı yeşil.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok** ("Pano" bir panel ekranı adıdır). — terim yok.
- [x] <!-- DoD:T8 --> `docs/architecture.md` § 7 Karar Defteri'ne D17'nin `0012b` D35 istisnası yazıldı;
      `docs/frontend.md` § 2 güncellendi (D14). — Karar Defteri satırı eklendi.
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). — `9c631ac`, run `46310479726` + C3 `46310479790`: beş iş yeşil; ortak-ayar 4 test gerçekten koştu (✓ 669–672).
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2, head `fb16781`: 5 gerçek bulgu (1/1/3) + 4 gürültü; beşi `9c631ac`'a kadar düzeltildi.
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. — karşılanmayan kriter yok.
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-11-30, `3d91092`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç) ve spec `specs/done/` klasörüne
      taşındı; ardından `tests/Architecture.Tests`in TAMAMI koşturuldu. — bu kapanış.
- [x] "Bilerek değişecek eski testler" tablosu dışında değişen bir test varsa PR'da gerekçesiyle
      listelendi. — AC-111 (`IcerikPaneli.test:165`, PM onaylı), YonetimListesi sorgu seçicisi, dört NullLogger; gerekçeleri #156'da.
- [x] **Negatif kanıtlar** PR'da. Önce `git diff` ile sabotajın uygulandığı doğrulanır
      (`negatif-kanit-sabotaj-uygulanmadi`):
      - AC-29: parametre okuyan satır eklenince kırmızı;
      - AC-11: içerik kutusunun ekranı `vehicles` yapılınca kırmızı;
      - AC-37: oturum düştü tanımına `two_factor_invalid` eklenince kırmızı;
      - AC-34: listeden bir görünümün ya da kutunun yardımcıya bağlantısı kaldırılınca kırmızı;
      - AC-52: Pano özeti `archived=true` ile isteyince kırmızı;
      - AC-68: durum başına ayrı `COUNT` (ya da ayrı `TotalCount` sayımı) geri gelince kırmızı;
      - AC-70/AC-71: kutular sıralı `await`'e ya da ortak `Promise.all` basımına bağlanınca kırmızı;
      - AC-72: içerik kutusunun yüklemi gevşetilince kırmızı;
      - AC-73: son araçlar bağlantısı vitrin adresine çevrilince kırmızı;
      - AC-76: kova anahtarı `listing.Status`'a çevrilince kırmızı. — #156 § Negatif kanıtlar (12; AC-70'inki QA 2'nin sabotajı) ve kapı katalogları (P12 17, AC-28 18 satır).

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 3d91092^:specs/0031-personel-acilis.md` → var; #155 → `5866ebe`. |
| **Kriter sayısı: önce → bugün** | 76 → 76 | Spec PR'ında 44 → 67 (sahip: Pano) → 74 (PM şartları a–d) → 76 (CLARIFY); uygulamada sayı değişmedi. |
| **Spec revizyon sayısı** | 2 | CLARIFY turu (QA 1, 7 bulgu, 0/2/5 → AC-75, AC-76) + uygulamada AP-08 notları (D17 tutarsız satır, AC-29 sabotaj yeri, AC-111). Sahibin Pano kararıyla yapılan spec-PR içi yeniden yazım merge öncesi, sayılmadı. |
| **Düzeltme turu sayısı** | 1 | QA 2 turu (BULGU-1…5). |
| **Dış bulgu (gerçek/gürültü)** | 5 / 4 | QA 2: 1 engelleyici (Prettier, CI Frontend kırmızı) / 1 önemli (P12 ve AC-28 kapıları 18 olağan biçimi görmüyordu) / 3 küçük (`/admin/password` eş biçimleri, ölü yorum, çift import). |
| **Uygulama içi bulgu** | 4 | AC-68 main ölçümü: identity 2 komut (spec 3 diyordu) · IcerikPaneli.test:165 gezinmeyi tam sayıyordu (tablo kaçırmış) · tutarsız satır (bayrak/durum) kovası tanımsızdı (PM: draft + Warning) · CI'nin `lint:css` ve `format:check` adımları yerel listede yoktu. |
| **Regresyon sayısı** | 0 | Tablo dışı değişenler PM onaylı ya da kurulum. |
| **Kaçan hata** | **izleniyor** | Merge 2026-11-30 (`3d91092`). |

**Bu spec'ten çıkarılan ders:**

1. **Kapı dersi ikinci kez ödendi** (BULGU-2; 0030 BULGU-1–3'ün aynısı). DEV kapıyı kendi denediği birkaç
   biçimle doğruladı, QA 2 18 olağan biçimle deldi. Kapı yazan kartın brifine "önce sen 15–20 olağan biçimle
   dene; QA 2 deneyecek" maddesi girer; yapısal kural (ilk deyim, doğru argüman, tüm src) dize aramasından önce gelir.
2. **Yerel doğrulama CI'nin adım listesinin aynısıdır** (BULGU-1, plan 0031/7). `format:check` ve `lint:css`
   yerel listede yoktu; iki CI turu boşa gitti. DEV artık CI Frontend adımlarını aynı sırayla koşuyor.
3. **"Kurulamaz" denen negatif kanıt çoğu zaman iki satırdır** (AC-70). Gerekçe yazmadan önce sabotajı
   bir kez daha dene.
4. **Sahibin kapsam kararı spec PR'ında değişirse kartı böl** — talepler (kişisel veri, yetki) 0032'ye ayrıldı;
   0031 Pano'yu kayıt defteriyle genişlemeye açık bıraktı.
