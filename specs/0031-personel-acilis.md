# 0031 — Personel açılış sayfası

| | |
|---|---|
| **Durum** | Taslak |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | Frontend (panel kabuğu `app/admin`, panel rotası `shared/lib/route.ts`, giriş/ikinci adım/parola ekranları `features/identity`, panel ekranlarının oturum hatası yolu) · `docs/frontend.md` § 2. **Sunucu kodu değişmez.** |
| **Bağımlı spec'ler** | `0006` (R7 korumalı kabuk, R16 panel dili sunucudan, C19/AC-27 `401`↔`403` ayrımı, AC-24, AC-55) · `0008` (**AC-2**, **AC-3**, **AC-4**, AC-22) · `0013` (D13/D14 kapılı oturum ve tam gezinme, D20, D44, R7) · `0017` (D24/D25 İçerik rolleri) · `0020` (**D23** erişim yok ekranı, AC-64/65) · `0021` (AC-52) · `0022` (AC-28) · `0030` (D5, AC-49) · `0024` (AC-55 ilk paket tanımı) |
| **Karar bekliyor** | D1–D15 için Proje Yöneticisi onayı · SS1–SS5 için sahibin cevabı (cevap gelene kadar öneriler geçerli sayılır ve D'ler onlara göre yazıldı) |

> **Sahip kararı (2026-11-29):** "başla". Bu karttan sonra yalnız test bakımı kalıyor.

---

## Intent

Satış danışmanı ve içerik editörü panele giriş yaptığında ilk gördükleri şey "Bu ekran için yetkiniz
yok" yazısı. Sorun 2026-11-19'da gözlendi: panelin ilk ekranı Personel ekranı ve o ekran yalnız
Yöneticiye açık. Kişi bir hata yaptığını sanıyor ve menüden kendi ekranını bulmak zorunda kalıyor.

Bu iş bittiğinde her personel girişten sonra doğrudan kendi işinin ekranında başlar: danışman
araçlarda, editör içerikte, Yönetici bugün olduğu gibi personel listesinde. Biri panelden bir
bağlantıyla geldiyse ya da oturumu kapandıysa, giriş yaptıktan sonra kaldığı ekrana döner.
Gidemeyeceği bir ekrana yönlendiren bağlantılar paneli başka bir siteye götüremez. Böyle bir
bağlantıyla gelen kişi panelin dışına çıkmaz; ekranda "erişim yok" yazar.

---

## Requirements

- **R1.** Panelin kök adresi (`/admin`) bir ekran değil, **açılış** adresidir. Oturumu olan personel
  orada kendi rolünün açılış ekranını görür.
- **R2.** Her rolün açılış ekranı, o rolün erişebildiği bir ekrandır. Hiçbir rolün açılışı
  "erişim yok" göstermez.
- **R3.** Personel ekranının kendi adresi vardır. Yönetici olmayan personel o adresi açtığında bugünkü
  gibi "erişim yok" görür (`0008` AC-2, AC-3 korunur).
- **R4.** Oturumu olmadan bir panel adresini açan kişi giriş ekranını görür. Giriş başarılı olunca
  **aynı adrese** döner. Bu, ikinci adım kodu, kurtarma kodu, zorunlu kurulum ve zorunlu parola
  değişikliğiyle biten girişler için de geçerlidir.
- **R5.** Dönüş adresi yalnız panelin kendi adresi olabilir. Panel dönüş adresini bir sorgu
  parametresinden okumaz (açık yönlendirme yok).
- **R6.** Dönüş adresi kişinin rolüne kapalı bir ekransa, giriş sonrası o ekranın "erişim yok" hâli
  görünür. Giriş ekranına geri dönülmez ve döngü oluşmaz.
- **R7.** Panelde çalışırken oturum düşerse, hangi ekranda olunursa olunsun, kişi giriş ekranına
  götürülür. Giriş yaptıktan sonra aynı ekrana döner.
- **R8.** Gezinmede o an açık olan ekranın bağlantısı işaretlidir; açılışta bu, açılış ekranının
  bağlantısıdır.

---

## Constraints

### Uyulması zorunlu

- **C1.** Sunucu kodu, uçlar, politikalar ve şema **değişmez**. Sınır sunucudadır (`0006` C19). Bu
  kart yalnız ekranın nereye gittiğini düzeltir; ekranda gösterilen erişim durumu bir güvenlik
  sınırı değildir.
- **C2.** Panel kodu vitrinin ilk paketine girmez. Açılış tablosu, dönüş adresi yardımcısı ve oturum
  düştü yardımcısı panel parçasındadır (D12).
- **C3.** Panel dili sunucudan basılır (`0006` R16). Oturum durumunun değiştiği her geçiş tam
  gezinmedir: giriş, ikinci adım, kurulum, çıkış ve oturum düşmesi (`0013` D14). Oturum durumu
  değişmeyen açılış düzeltmesi tam gezinme değildir (D3).
- **C4.** Açık yönlendirme yasak (R5, D6).
- **C5.** `401` ile `403` ayrımı korunur (`0006` C19, AC-27). `403` giriş ekranına götürmez. `401`
  yalnız "oturum yok" anlamına geldiğinde götürür (D8).
- **C6.** Yeni çeviri anahtarı **yok**. Açılışın ve oturum düşmesinin kendi metni yok. "Erişim yok"
  metni ve "Giriş ekranına dön" bugünkü anahtarlarıdır.
- **C7.** Ziyaretçiye teknik ayrıntı gösterilmez (`docs/frontend.md` § 3.1).

### KAPSAM DIŞI

- **X1.** Pano (özet ekranı) — *neden:* SS1. Panoda gösterilecek her sayı bugün zaten başka bir
  ekranda. Talepler panelde hiç yok; bildirim e-postayla gidiyor (`0009`). Pano, birkaç modülden
  sayı toplayan yeni bir uç ister ve kendi kartını hak eder.
- **X2.** Kaydedilmemiş form verisinin oturum düşmesinden sonra geri getirilmesi (taslak) —
  *neden:* SS5. Her formda ayrı saklama gerekir. Oturum yalnız güvenlik işlemleriyle (parola
  sıfırlama, pasifleştirme, ikinci adım sıfırlama, çıkış) ya da 14 gün kullanılmayınca düşüyor.
- **X3.** Birden çok rol — *neden:* modelde personelin tek rolü var (`Staff.Role`, oturumda tek
  rol bilgisi). Açılış kuralı tek bir fonksiyon olduğu için çoklu rol gelirse orada çözülür
  (D10).
- **X4.** Oturum sürerken rol değişmesi (`403`): ekranda o an gösterilen hata bugünkü gibi kalır —
  *neden:* rol değişikliği oturumu düşürmüyor (`SecurityStamp` dönmüyor). Bir sonraki sayfa
  açılışında kabuk yeni rolü `/me`'den okuyor. Ayrı bir davranış tanımlamak bu kartın sorununu
  çözmez.
- **X5.** "Erişim yok" ekranına "açılışa git" düğmesi — *neden:* gezinme o ekranda görünür ve rolün
  bütün ekranlarını taşır. Düğme aynı bağlantının bir kopyası olurdu.
- **X6.** Panel adreslerinin yeniden adlandırılması (Personel dışında) — *neden:* gerek yok.

---

## Context

### Bugünkü durum (kodda doğrulandı, main @ `6b6ccf1`)

- **Giriş ekranı ayrı bir adres değil.** `AdminApp` oturum yoksa (`/me` → `401`) giriş formunu
  **bulunulan adreste** basar (`AdminApp.tsx:109-124`). Yani `/admin/vehicles/{id}` adresini
  oturumsuz açan kişi giriş formunu o adreste görür.
- **Girişten sonra adres kayboluyor.** `onSignedIn` her zaman `window.location.assign(adminPath())`
  yapıyor (`AdminApp.tsx:120`). `adminPath()` = `/admin`, yani derin bağlantı kayboluyor. Aynısı
  şu iki yerde de var:
  - kurulum kapısının `onEnrolled`'ı (`:136`);
  - zorunlu parola ekranının "Giriş ekranına dön" bağlantısı (`ForcePasswordChangePage.tsx:41`,
    elle yazılmış `href="/admin"`).
- **Kök = Personel.** `adminViewOf` tanınmayan her alt yolu ve kökü `'staff'`a çeviriyor
  (`route.ts:121-148`). `adminPath('staff')` = `/admin` (`route.ts:345`). Sonuç: Yönetici olmayan
  personel girişten sonra Personel ekranının "erişim yok" hâline düşüyor (`AdminApp.tsx:333-341`).
- **`0008` AC-2 bu yönlendirmeyi TANIMLAMIYOR.** AC-2 "Satış Danışmanı **bu ekrana gittiğinde**
  erişim yok görür ve giriş ekranına yönlendirilmez" diyor. Girişten sonra nereye gidildiğini
  söylemiyor. Sorun, kökün ve Personel ekranının aynı adres olmasından doğuyor. D1 bu ikisini
  ayırır; AC-2'nin metni ve anlamı korunur, ölçüldüğü adres değişir (D9).
- **Oturum düşmesi yalnız Personel ekranında ele alınıyor.** Yalnız `StaffListPage` bir eylemin
  `401`'inde tam gezinme yapıyor (`StaffListPage.tsx:106-110`, `0008` AC-22). Hedefi yine
  `adminPath()`. Öbür panel ekranları `401`'i genel "getirilemedi" hatası olarak gösteriyor.
  Personel listesinin **yükleme** `401`'i de öyle (`StaffListPage.test.tsx:121-134`).
- **`401` her zaman "oturum yok" demek değil.** Oturum açıkken de `401` dönen panel uçları var:
  - `POST /api/admin/me/two-factor/confirm` yanlış kodda `identity.two_factor_invalid`
    (`IdentityProblems.cs:34`, `TwoFactorEndpoints.cs:54-57`);
  - giriş uçları `identity.invalid_credentials` ve `identity.two_factor_pending_expired`.
  Politika reddi (`RequireAuthenticatedUser`) gövdesiz `401` veriyor; istemci onu
  `api.unavailable` koduyla `ApiError`'a çeviriyor (`client.ts:178`). Uçların kendi oturum reddi
  ise `identity.no_session` (`AdminEndpoints.cs:155`, `TwoFactorEndpoints.cs:83…180`,
  `CrossOriginGuard.cs:37`).

### Roller ve ekranlar (kodda doğrulandı)

Roller: `manager`, `sales_advisor`, `content_editor` (`StaffRole.cs`). Her personelin **tek** rolü
var (`Staff.cs:69`, tek `ClaimTypes.Role`). Politikalar (`IdentityModule.cs:198-219`):
- `AuthenticatedPolicy`: oturum yeter;
- `ManagerPolicy`: Yönetici;
- `ContentPolicy`: Yönetici + İçerik Editörü.

| Ekran (görünüm · adres) | Uç politikası | Yönetici | Satış Danışmanı | İçerik Editörü | Gezinmede |
|---|---|---|---|---|---|
| Personel `staff` · `/admin` → **`/admin/staff`** (D1) | `ManagerPolicy` (`AdminEndpoints.cs:52-74`) | ✓ | erişim yok | erişim yok | yalnız Yönetici |
| İki adımlı doğrulama `two-factor` · `/admin/two-factor` | `AuthenticatedPolicy` (bir uç `ManagerPolicy`, `TwoFactorEndpoints.cs:71`) | ✓ | ✓ | ✓ | herkes |
| Araçlar `vehicles`, `vehicle-new`, `vehicle-edit`, `vehicle-media` | `AuthenticatedPolicy` (bazı eylemler `ManagerPolicy`, `VehicleAdminEndpoints.cs:91,102`) | ✓ | ✓ | ✓ | herkes |
| İçerik `content`, `content-edit`, `content-home` | `ContentPolicy` (`ContentEndpoints.cs:29`) | ✓ | erişim yok | ✓ | Yönetici, Editör |
| Galeri, Şubeler `gallery`, `branch*` | `ManagerPolicy` (`DealershipAdminEndpoints.cs:30`) | ✓ | erişim yok | erişim yok | yalnız Yönetici |
| Markalar `brands`, `brand-edit` | `ManagerPolicy` (`ReferenceAdminEndpoints.cs:31`) | ✓ | erişim yok | erişim yok | yalnız Yönetici |
| Araç alanları `field-settings` | `ManagerPolicy` (`FieldSettingsEndpoints.cs:30`) | ✓ | erişim yok | erişim yok | yalnız Yönetici |
| Parola `password` · `/admin/password` | `AuthenticatedPolicy` | ✓ | ✓ | ✓ | yok |

**Talepler panelde yok.** `Leads` modülünün tek ucu herkese açık `POST /api/leads`
(`LeadEndpoints.cs:27`); talepler şube e-postasına bildirim olarak gidiyor (`0009`). Danışmanın
erişebildiği anlamlı tek iş ekranı Araçlar.

### Ön yüzün erişim yüklemleri bugün dağınık

`AdminApp.tsx`'te `role === 'manager'` beş yerde, `canEditContent` dört yerde geçiyor. Açılış tablosu
bu yüklemlerle aynı cevabı vermek zorunda (R2). D2 açılış tablosunu bu yüklemlerin yanına koyar ve
bir test her rol için ikisini karşılaştırır.

### Oturum ömrü

`AccessLifetimeMinutes` 30, `RefreshLifetimeDays` 14 (`appsettings.json:28-29`); oturum sessizce
yenileniyor (`0006` R4). Oturum şu durumlarda düşer: çıkış, pasifleştirme, Yöneticinin parola
sıfırlaması, kendi parola değişikliği, ikinci adım sıfırlaması (`SecurityStamp`,
`Staff.cs:156,171,188,200`) ya da 14 gün kullanılmama. **Rol değişikliği oturumu düşürmez.**

### Tuzaklar

1. **Kök = Personel varsayımı testlere gömülü.** Personel ekranı testleri `<AdminApp />`'i `view`
   vermeden basıyor; varsayılan `'staff'`. D1 bu varsayılanı korur, yoksa `AdminApp.test.tsx`'in
   `0008` testlerinin anlamı sessizce kayar.
2. **Gövdesiz `401`.** "Oturum düştü" yalnız `identity.no_session` diye tanımlanırsa politika reddi
   (asıl yol) kaçar. Yalnız "her `401`" diye tanımlanırsa ikinci adım kurulumunda yanlış kod girmek
   kişiyi giriş ekranına atar (D8).
3. **`replaceState` rota bileşenini yeniden çözmez.** Uygulama rotayı ilk açılışta adresten okuyor
   (`App.tsx`). Açılış düzeltmesi adresi değiştirir; basılan görünümü kabuk kendisi seçmek
   zorundadır (D3).
4. **jsdom'da `location.pathname` `/`'dir.** `0013`/R7 testleri `assign` casusuyla
   `adminPath()`'i bekliyor. Dönüş yardımcısı panel dışı bir yolda köke düştüğü için bu testler
   değişmeden yeşil kalır. Bu, yardımcının kurallarından biri değil; bir sonuçtur. Dönüş adresi
   ölçen yeni testler `pathname`'i açıkça kurar.

---

## Verilen kararlar

**D1 — Kök ile Personel ekranı ayrılır.** `/admin` açılış adresidir ve yeni `landing` görünümüne
çözülür. Personel ekranı `/admin/staff` adresine taşınır.
- `adminViewOf`: `'staff'` alt yolu → `staff`; kök ve tanınmayan alt yol → `landing`. Bugün
  ikisi de `staff`'a gidiyor.
- `adminPath()` (argümansız) = `/admin`, `adminPath('staff')` = `/admin/staff`.
- `AdminApp`'in varsayılan `view` prop'u `'staff'` kalır (tuzak 1). Gerçek uygulama görünümü her
  zaman rotadan verir.

*Gerekçe:* sorunun kökü, bir adresin iki anlamı olması. Ayırınca:
- `0008` AC-2/AC-3 anlamıyla korunur;
- gezinmede Personel bağlantısının kendi adresi olur;
- "tanınmayan alt yol daha temel olana düşer" geleneği (`0001`) sürer, daha temel olan artık
  açılıştır.

*Bedel:* Personel ekranının adresi değişir. Eski `/admin` yer imleri çalışmaya devam eder; Yönetici
için açılış zaten Personel (SS2).

*Elenen alternatifler:*
- **Kök role göre farklı ekran basar, adres `/admin` kalır.** Yönetici olmayan için Personel
  ekranının adresi yok olur; AC-2/AC-3 ölçülemez hâle gelir. "Hangi bağlantı açık" sorusu da
  adrese değil role bağlanır.
- **Sunucu `/admin`'i role göre `302` ile yönlendirir.** Rol → ekran bilgisi Host'a taşınır
  (`architecture.md` § 2.F: Host iş kuralı yazmaz) ve ekran adlarının tek kaynağı (`route.ts`)
  ikiye bölünür. Ayrıca yanıt oturuma göre değişeceği için önbellek tarafı da düşünülmek zorunda
  kalır.

**D2 — Açılış tablosu (rol → ekran), tek yerde.**

| Rol | Açılış ekranı | Kaynak |
|---|---|---|
| `manager` | Personel (`/admin/staff`) | SS2 (a) |
| `sales_advisor` | Araçlar (`/admin/vehicles`) | tabloda erişebildiği tek iş ekranı |
| `content_editor` | İçerik (`/admin/content`) | SS3 (a) |
| tanınmayan rol kodu | Araçlar | her oturumlu role açık (`AuthenticatedPolicy`) |

Tablo panel parçasında, `AdminApp`'in erişim yüklemleriyle (`canEditContent`, Yönetici denetimi)
aynı modüldedir. Açılış tablosu bir rol için hangi ekranı söylerse söylesin, o ekran yüklemlere göre
o role açık olmalıdır. Yüklemlerin tek bir `canAccess(role, view)` fonksiyonunda toplanması önerilir;
nasıl toplanacağı uygulama planının işidir. *Gerekçe:* R2 iki ayrı listenin aynı cevabı vermesine
bağlı. Ayrı yaşarlarsa ilk yeni rolde ayrışırlar.

**D3 — Açılışın biçimi.** Oturum açık ve görünüm `landing` ise kabuk `/me`'nin rolünden hedefi
çözer, adresi `history.replaceState` ile hedefin adresine düzeltir ve **aynı belgede** hedef ekranı
basar.
- Tam gezinme yapılmaz: oturum durumu değişmedi ve dil zaten oturumdan basıldı (C3).
- `replaceState` geçmişe kayıt eklemez; geri tuşu köke dönüp yeniden yönlendirilen bir döngüye
  girmez.
- Kökteki sorgu dizesi ve `#` parçası atılır.
- `/me` yanıtı gelene kadar bugünkü `admin-loading` görünür; kök için ayrı bir yükleniyor hâli yok.

Oturum yoksa kök bugünkü gibi giriş formunu basar; adres düzeltilmez.

**D4 — Pano yok (SS1 (a)).** Kart yalnız yönlendirmeyi düzeltir (X1).

**D5 — Dönüş adresi = bulunulan adres.** Giriş formu zaten bulunulan adreste basıldığı için dönüş
için parametre gerekmiyor: dönüş, "aynı adrese tam gezinme"dir.
- Tek bir yardımcı (`returnTarget()` benzeri) hedefi `location.pathname + location.search`'ten
  üretir; `#` parçası atılır.
- Bulunulan adres `/admin/password` ise hedef köktür. Parola değişince oturumlar kapanıyor
  (`password.changed.body`); aynı ekrana dönmek kişiyi bir daha parola ekranına sokardı.
- Yardımcı şu beş yerde kullanılır:
  - giriş ekranının `onSignedIn`'i (parola, ikinci adım kodu, kurtarma kodu, kapılı kurulum
    oturumu; D11);
  - kurulum kapısının `onEnrolled`'ı;
  - zorunlu parola ekranının "Giriş ekranına dön" bağlantısı (elle yazılmış `/admin` kalkar);
  - çıkış;
  - oturum düştü yolu (D8).
- Çıkışta hedef köktür, bulunulan adres değil. Çıkan kişi bir sonraki kişiye kendi ekranını
  bırakmaz.

*Elenen alternatif:* `?returnUrl=` parametresi. Açık yönlendirme yüzeyi açar (D6) ve giriş formu
ayrı bir adreste olmadığı için bir şey kazandırmaz.

**D6 — Açık yönlendirme yok.**
- Panel kodu hiçbir sorgu parametresinden gezinme hedefi okumaz: `returnUrl`, `returnTo`, `next`,
  `redirect`, `continue`, `from`.
- Hedef, bulunulan belgenin kendi adresinden üretilir ve yardımcı şunları denetler:
  `new URL(hedef, location.origin)` ile kökeni aynı olmalı; ilk yol parçası `admin` olmalı; yol
  `//` ya da `/\` ile başlamamalı. Biri tutmazsa hedef köktür.
- Bugün bu denetimlerin hiçbiri tetiklenemez, çünkü `AdminApp` yalnız `/admin` altında basılıyor.
  Denetim, yardımcının ileride başka bir yerden çağrılmasına karşı.
- Sorgu dizesi dönüşte **taşınır** ama yorumlanmaz (`/admin?returnUrl=https://…` → aynı adres).

**D7 — Yetkisiz dönüş adresi (SS4 (a)).**
- Giriş sonrası dönülen adres kişinin rolüne kapalıysa o ekranın bugünkü "erişim yok" hâli basılır
  (`0020` D23 deseni, `admin-no-access`). Gezinme görünür; ekranın isteği gitmez.
- Giriş ekranına dönülmez: oturum var ve `/me` `200` döner, yani döngü kurulamaz.
- Sessizce açılışa yönlendirilmez: kişi neden o ekrana gidemediğini öğrenmeli
  (`docs/frontend.md` § 3 boş durumun nedenini söyler).

**D8 — "Oturum düştü"nün tanımı ve tek yolu.**
- Bir panel isteği `401` aldıysa ve hata kodu `identity.no_session` ya da gövdesiz `401`'in kodu
  (`api.unavailable`) ise, oturum düşmüştür.
- `identity.two_factor_invalid`, `identity.two_factor_pending_expired` ve
  `identity.invalid_credentials` taşıyan `401` oturum düşmesi **değildir**: bunlar yanlış kod ve
  yanlış parola (tuzak 2).
- Oturum düştüğünde hangi panel ekranında olunursa olunsun, yüklemede ya da eylemde, kişi D5'in
  hedefine tam gezinmeyle götürülür. Sunucu o adreste giriş formunu basar (oturum yok ve dil
  kurulum varsayılanı); giriş sonrası aynı ekrana dönülür.
- Karar tek bir panel yardımcısında yaşar. Her panel ekranının yükleme ve eylem hata yolu, kendi
  hatasını göstermeden önce bu yardımcıya sorar.
- `StaffListPage`'in bugünkü `signedOut` dalı bu yardımcıya bağlanır; hedefi `adminPath()` yerine
  D5 olur.

*Bedel:*
- Kaydedilmemiş form verisi kaybolur (SS5 (a), X2).
- Personel listesinin yükleme `401`'i artık "getirilemedi" göstermez (test tablosu).

*Elenen alternatif:* ekranda "oturumunuz kapandı" bildirimi ve düğme. İki davranış olurdu (Personel
ekranı `0008` AC-22'den beri tam gezinme yapıyor) ve on altı ekranda ayrı ayrı yazılması gerekirdi.

**D9 — `0008` AC-2, AC-3 ve AC-4 korunur; ölçüm adresi değişir.**
- Metinleri değişmez.
- "Bu ekran" artık `/admin/staff`'tır. Girişten sonra Personel'e düşen e2e'ler danışmanı açılışta
  (Araçlar) bulur; erişim yok iddiası `/admin/staff` açıldıktan sonra yapılır.
- `0006` AC-55'in kanıtı (`0006-ac55.png`) danışmanın Arapça panelini artık Araçlar ekranında
  gösterir. Kriter dil ve yön içindir, ekran için değil; kanıt yeniden üretilir. Yalnız bu kartın
  spec'leriyle `EVIDENCE_WRITE` (bkz. `evidence-write-tam-kosu`).

**D10 — Çoklu rol.** Model tek rol taşıyor (X3). Açılış tablosu tek rolden tek ekran döndüren bir
fonksiyondur. Fonksiyonun yorumunda bir öneri bırakılır: çoklu rol gelirse öncelik `manager` >
`content_editor` > `sales_advisor` sırasıyla verilir. Bu kart o sırayı uygulamaz.

**D11 — İkinci adım ve kurtarma kodu.** Bugün `LoginPage` bütün başarılı sonları tek bir
`onSignedIn` geri çağrısına bağlıyor. O sonlar şunlar:
- `completed`;
- `two_factor_setup_required` (kapılı oturum);
- `TwoFactorPhase.onVerified`: zamana bağlı kodda da kurtarma kodunda da aynı çağrı.

D5 bu tek çağrıya uygulanır, böylece dört yol aynı kuralı kullanır. Kapılı oturumda kurulum bitince
`onEnrolled` da D5'e gider, yani zorunlu kurulumdan sonra da kişi geldiği adrese döner. Zorunlu
parola değişikliği önce gelir (`0013` D6 sırası); oradan "Giriş ekranına dön" yine D5'tir.

**D12 — İlk paket.**
- `route.ts` ilk pakette. Değişikliği `landing` görünümü, `staff` alt yolu ve `adminPath`'in kök
  dalıyla sınırlıdır.
- Açılış tablosu, dönüş yardımcısı ve oturum düştü yardımcısı panel parçasındadır; vitrin girişi
  hiçbirini içe aktarmaz.
- Sınır: ilk paket ≤ **+24 B** gzip. main ve head aynı komutla derlenir; ölçüm head'in kendi
  derlemesindendir (`pr-olcumu-ara-committe-kaliyor`).
- Panel modülleri `shared/ui` dizin dosyası üzerinden dışa aktarılmaz (`barrel-girise-ceker`).

**D13 — Gezinmede aktif öğe.**
- Açılışta görünüm hedefe çözüldüğü için `aria-current="page"` bugünkü kurallarla hedefin bağlantısına
  düşer: Yönetici → Personel, danışman → Araçlar, editör → İçerik.
- "Erişim yok" ekranında bağlantısı gezinmede olmayan bir ekran için hiçbir öğe işaretli değildir
  (bugünkü hâl).
- Yönetici olmayan rolün gezinmesinde Personel bağlantısı yoktur (`0008` AC-4).

**D14 — Belgeler.** `docs/frontend.md` § 2'ye kısa bir "Panel adresleri ve oturum" alt bölümü
eklenir. Dört kural yazar:
- kök = açılış;
- dönüş = bulunulan adres, parametre yok;
- "oturum düştü"nün D8 tanımı;
- yeni panel ekranının bu yardımcıya bağlanma zorunluluğu.

**D15 — Sunucu dokunulmaz, ama `/admin/staff` ölçülür.** `AdminShellRenderer` `/admin` önekli
her yolu panel kabuğu olarak basıyor (`LocalePrefixMiddleware.cs:44`); `SeoPage` onu `Admin`
sayıyor (`SeoPage.cs:36`). Yeni adres için kod değişmez. Bir Host testi `/admin/staff`'ın aynı
belgeyi aynı başlıklarla döndüğünü ölçer (AC-41).

---

## Sahibe sorular

> Sade dille, her birinde öneri var. Cevaplanana kadar öneri geçerli sayılır ve D'ler ona göre yazıldı.

**SS1 — Panele girişte bir "özet" ekranı (pano) olsun mu, yoksa herkes doğrudan kendi ekranına mı gitsin?**

- **(a) Öneri:** doğrudan kendi ekranına. Danışman araçlara, editör içeriğe gider. Panoda
  gösterilebilecek sayıların hepsi bugün zaten bir ekranda var; örneğin araç sayısı ve eksik
  bilgisi olan araçlar araç listesinin üstünde. Talepler panelde yok, e-postayla geliyor. Pano
  istenirse ne göstereceği konuşulup ayrı bir iş olarak yapılır.
- (b) Bu işte bir pano da yapılsın. Ne göstereceğine karar vermek gerekir ve iş yaklaşık iki katına
  çıkar.

**SS2 — Yönetici girişte hangi ekranı görsün?**

- **(a) Öneri:** bugünkü gibi Personel ekranını. Yöneticinin bugün bir şikâyeti yok ve alışkanlığı
  değişmez.
- (b) Araçlar ekranını. Günlük iş araçlardaysa daha kullanışlı olabilir. Bugün çalışan yirmiden
  fazla otomatik test de değişir.

**SS3 — İçerik editörü girişte hangi ekranı görsün?**

- **(a) Öneri:** İçerik ekranını (sayfalar, SSS, ana sayfa metinleri). Editörün işi orada.
- (b) Araçlar ekranını. Editör araçlara da girebiliyor.

**SS4 — Biri rolüne kapalı bir ekranın bağlantısını açarsa ne olsun? Örneğin bir danışmana
"Şubeler" ekranının bağlantısı gönderilirse.**

- **(a) Öneri:** giriş yaptıktan sonra "Bu ekran için yetkiniz yok" yazısını görsün. Bugün de böyle.
  Menü görünür; kendi ekranlarına oradan geçer. Neden açılmadığını anlamış olur.
- (b) Sessizce kendi açılış ekranına götürülsün. Kişi bağlantının bozuk olduğunu sanabilir.

**SS5 — Panelde çalışırken oturum kapanırsa ne olsun? Örneğin Yönetici o kişinin parolasını
sıfırlarsa.**

- **(a) Öneri:** kişi giriş ekranına gider ve giriş yapınca kaldığı ekrana döner. Kaydetmediği
  değişiklikler kaybolur. Oturum yalnız güvenlik işlemlerinde ya da 14 gün hiç girilmeyince
  kapandığı için bu seyrek olur.
- (b) Yarım kalan form da saklansın ve girişten sonra geri gelsin. Her form için ayrı iş; ayrı kart
  olarak önerilir.

---

## Bilerek değişecek eski testler

> Kod taranarak çıkarıldı:
> - `frontend/src`: `grep "'/admin'"`, `adminPath()`, `adminPath('staff')`, `view: 'staff'`,
>   `admin-no-access`, `401`, `no_session`, `password-changed`;
> - `frontend/e2e`: `admin-no-access`, `goto('/admin')`, `toHaveURL`, `page.url()`,
>   `yoneticiOlarakGirAsync`/`girisYap` sonrası Personel öğeleri (kısa betikle sayıldı);
> - `tests/`: `Status401`, `/admin`.
>
> Her vitest satırı için e2e ikizi arandı.

| Test | Bugün | 0031'den sonra | Neden | e2e ikizi |
|---|---|---|---|---|
| `route.test.ts:75-77` "panel kökü locale öneki TAŞIMAZ" | `parseRoute('/admin')` → `view: 'staff'` | → `view: 'landing'`. Assert değişir; test adı aynı. | D1 | — |
| `StaffListPage.test.tsx:121-134` `AC-59` | Liste yükleme `401 identity.no_session` → `staff-error`, teknik ayrıntı yok | Taklit `500` olur (`401` artık gezinme). Teknik ayrıntı iddiası aynı. | D8 | yok |
| `e2e/admin.spec.ts:~120-154` (`0006` AC-25/26'nın uç karşılığı, Arapça danışman) | Girişten sonra `/admin`'de `admin-no-access` | Girişten sonra açılış Araçlar ve RTL iddiası orada. `admin-no-access`, `staff-error` ve `add-staff-form` iddiaları `goto('/admin/staff')`'tan sonra. | D1, D2, D9 | — |
| `e2e/evidence-0008.spec.ts:253-283` `0008/AC-4` | Girişten sonra `admin-no-access` | Aynı değişiklik: iddialar `goto('/admin/staff')`'tan sonra; kriter metni aynı | D9 | — |
| `e2e/evidence-0006.spec.ts:~140-172` `0006/AC-55` | `admin-no-access` + `0006-ac55.png` kabukta | `admin-no-access` iddiası kalkar. RTL ve `lang` iddiaları aynı; kanıt Araçlar ekranında yeniden üretilir. | D9 | — |
| `AdminApp.test.tsx:58-176` `AC-24`, `AC-27`, `0008/AC-2`, `AC-3`, `AC-4` | `<AdminApp />` varsayılan `staff` | **Değişmez** (D1 varsayılanı korur). AC-4'ün `adminPath('staff')` süzgeci yeni adresi otomatik izler. | D1 | admin.spec, evidence-0008 (yukarıda) |
| `AdminApp.test.tsx:232-287` `0013/R7` (iki test) | `assign(adminPath())` | **Değişmez**: jsdom `pathname` `/`, yardımcı köke düşer (tuzak 4). Dönüş adresini yeni AC-17–19 ölçer. | D5 | `evidence-0013` değişmez |
| `LoginPage.test.tsx:172-176` ve ikinci adım testleri | `onSignedIn` çağrılır | **Değişmez**: geri çağrı soyut; hedefi kabuk verir | D11 | `iki-adimli.spec.ts` değişmez (sonlar `admin-shell`) |
| `StaffRowActions.test.tsx`, `staffActionState` | `signedOut: true` bayrağı | **Değişmez**: bayrak aynı, hedefi `StaffListPage` verir | D8 | — |
| Panel ekranı vitest'leri (`MarkaPaneli`, `GaleriPaneli`, `AracAlanlariPaneli`, `GaleriLogosuPaneli`, `IcerikPaneli`, `AnaSayfaMetinleriPaneli`) | `view` açıkça veriliyor; `pathname: '/admin'` yalnız `location` casusu | **Değişmez** (doğrulandı: `<AdminApp view=…>`) | — | — |
| `e2e/giris.ts` `girisYap`, `yoneticiOlarakGirAsync`, `oturumuBirakAsync` (`goto('/admin')`) | Kök giriş formu ya da kabuk | **Değişmez**: kök oturumsuzken giriş formu, Yöneticide açılış Personel (SS2 (a)) | D3 | — |
| `yoneticiOlarakGirAsync`/`girisYap` sonrası doğrudan Personel öğesi kullanan 23 yer (`admin` 4, `evidence-0006` 4, `evidence-0008` 9, `evidence-0010a` 2, `evidence-0010b` 2, `evidence-0013` 1, `evidence-frontend-002` 1) | Yönetici kökte Personel | **Değişmez** (SS2 (a)). SS2 (b) seçilirse 23'ü de değişir. | SS2 | — |
| `evidence-0020.spec.ts:769-787`, `evidence-0021.spec.ts:690-697`, `evidence-0022.spec.ts:630-640`, vitest `AracAlanlariPaneli:126` | Açık adreste `admin-no-access` | **Değişmez** (D7) | — | — |
| `iletisim.spec.ts:939` `0028/AC-69` "panelde yok" | Panel kabuğunda iletişim bağlantısı yok | **Değişmez** | — | — |
| Host: `OturumBoruHattiTests`, `*ZinciriTests` (`401`) | Uç `401` | **Değişmez** (C1) | — | — |

---

## Acceptance Criteria

> Test türü köşeli parantezde: **[V]** vitest, **[E]** e2e, **[H]** Host testi, **[Ö]** ölçüm (PR'da).
> `[görsel]` işaretli kriterler görsel kanıt ister (`docs/testing.md` § 3).

### Adresler (D1)

- **AC-1.** [V] `parseRoute('/admin')` → `{ kind: 'admin', view: 'landing' }`.
- **AC-2.** [V] `parseRoute('/admin/staff')` → `{ kind: 'admin', view: 'staff' }`.
- **AC-3.** [V] Tanınmayan panel alt yolu (`/admin/yok`, `/admin/staffx`) `landing`'e çözülür.
  `staff`'a çözülmez.
- **AC-4.** [V] `adminPath()` = `/admin`, `adminPath('staff')` = `/admin/staff`. Öbür görünümlerin
  adresleri değişmez; bugünkü `adminPath` testleri yeşil kalır.
- **AC-5.** [V] Yönetici gezinmesindeki Personel bağlantısının `href`'i `/admin/staff`'tır.

### Açılış (D2, D3, D13)

- **AC-6.** [V] Oturumu olan Yönetici kökte Personel ekranını görür; adres `/admin/staff` olur.
- **AC-7.** [V] Oturumu olan Satış Danışmanı kökte Araçlar ekranını görür; adres `/admin/vehicles`
  olur; `admin-no-access` yoktur.
- **AC-8.** [V] Oturumu olan İçerik Editörü kökte İçerik ekranını görür; adres `/admin/content`
  olur; `admin-no-access` yoktur.
- **AC-9.** [V] Tanınmayan bir rol kodu (`'auditor'`) kökte Araçlar ekranını görür;
  `admin-no-access` yoktur.
- **AC-10.** [V] Açılış adresi `history.replaceState` ile düzeltilir: `pushState` çağrılmaz,
  `location.assign` çağrılmaz, `history.length` artmaz.
- **AC-11.** [V] Her rol için (`manager`, `sales_advisor`, `content_editor`, tanınmayan) açılış
  tablosunun ekranı erişim yüklemlerine göre o role açıktır. Test tablo ve yüklemleri aynı
  kaynaktan okur; rolleri elle saymaz.
- **AC-12.** [V] Açılışta gezinmede tam olarak bir bağlantı `aria-current="page"` taşır:
  - Yönetici → Personel;
  - danışman → Araçlar;
  - editör → İçerik.
- **AC-13.** [V] Kökte sorgu dizesi ve `#` parçası atılır: `/admin?x=1#y` → danışmanda
  `/admin/vehicles`.
- **AC-14.** [V] Oturum yokken kök giriş formunu basar ve adres `/admin` kalır.
- **AC-15.** [E] `[görsel]` Gerçek girişle yeni bir Satış Danışmanı (ilk parola değişikliğinden
  sonra) `/admin/vehicles`'ta, Araçlar ekranında ve Araçlar bağlantısı işaretli olarak başlar.
  `admin-no-access` yoktur. Kanıt: `0031-ac15.png`.
- **AC-16.** [E] `[görsel]` Gerçek girişle yeni bir İçerik Editörü `/admin/content`'te, İçerik
  ekranında başlar. Kanıt: `0031-ac16.png`.

### Dönüş adresi (D5, D11)

- **AC-17.** [V] Oturumsuz `/admin/vehicles/abc?x=1` adresinde parola fazıyla tamamlanan giriş
  `location.assign('/admin/vehicles/abc?x=1')` yapar.
- **AC-18.** [V] Aynı adreste ikinci adım **kodu** ile tamamlanan giriş aynı hedefe gider.
- **AC-19.** [V] Aynı adreste **kurtarma kodu** ile tamamlanan giriş aynı hedefe gider.
- **AC-20.** [V] Kapılı oturumda (`two_factor_setup_required`) kurulumu biten personelin "Devam et"i
  bulunulan adrese (`/admin/content/home`) tam gezinme yapar. Kurulum ekranı zaten yapılmış kurulum
  bulursa da aynı hedefe gider.
- **AC-21.** [V] Zorunlu parola değişikliği bittiğinde "Giriş ekranına dön" bağlantısının `href`'i
  bulunulan adrestir (`/admin/vehicles/abc`). Elle yazılmış `/admin` yoktur.
- **AC-22.** [V] Bulunulan adres `/admin/password` iken "Giriş ekranına dön" ve giriş dönüşü kök
  (`/admin`) olur.
- **AC-23.** [V] `#` parçası dönüşte atılır: `/admin/vehicles#ust` → `/admin/vehicles`.
- **AC-24.** [V] Çıkış her adreste köke (`/admin`) tam gezinme yapar.
- **AC-25.** [E] Oturumsuz `/admin/vehicles/{id}` açılır, giriş formu o adreste basılır, gerçek giriş
  yapılır ve kişi aynı aracın düzenleme ekranındadır. Bunu, ikinci adımı olmayan bir rolle yapılan
  bir giriş ölçer (`e2e-ardisik-kosu-kilitler`).

### Açık yönlendirme (D6)

- **AC-26.** [V] Dönüş yardımcısı şu girdilerin her birinde kök (`/admin`) döndürür:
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

### Yetkisiz dönüş adresi (D7, D9)

- **AC-30.** [V] Oturumsuz `/admin/branches` adresinde giriş yapan Satış Danışmanı, sayfa yeniden
  açılınca `admin-no-access` görür. `login-form` yoktur; şube isteği gitmez.
- **AC-31.** [V] Oturumsuz `/admin/staff` adresinde giriş yapan İçerik Editörü `admin-no-access` görür;
  `staff-table` yoktur ve personel isteği gitmez.
- **AC-32.** [E] Satış Danışmanı gerçek girişten sonra `/admin/staff`'ı açar. Ekranda
  `admin-no-access` vardır; `staff-table`, `add-staff-form` ve `deactivate-*` yoktur (`0008`
  AC-2/AC-4'ün yeni adresteki ölçümü).
- **AC-33.** [E] AC-32'nin danışmanı `/admin/staff`'ta giriş ekranına yönlendirilmez. Bir sayfa
  yenilemesinden sonra da `admin-no-access` görünür ve `login-form` yoktur (döngü yok).

### Oturum düştü (D8)

- **AC-34.** [V] Şu panel görünümlerinin her birinde ilk yükleme isteği gövdesiz `401`
  (`ApiError('api.unavailable', null, 401)`) aldığında kabuk, bulunulan adrese `location.assign`
  yapar; ekranda "getirilemedi" hatası basılmaz:
  - `staff`, `vehicles`, `vehicle-new`, `vehicle-edit`, `vehicle-media`, `two-factor`;
  - `content`, `content-edit`, `content-home`;
  - `gallery`, `branches`, `branch-edit`;
  - `brands`, `brand-edit`;
  - `field-settings`.
  Test tek bir görünüm listesinden koşar. `branch-new` ve `password` listede yok, çünkü yükleme
  isteği yapmıyorlar (`BranchEditPage.tsx:127` yalnız kimlikle yükler). Onların eylem `401`'i
  AC-36'nın kapsamındadır.
- **AC-35.** [V] AC-34 `identity.no_session` koduyla gelen `401` için de geçerlidir. Bu, en az iki
  görünümde ölçülür.
- **AC-36.** [V] Bir **eylem** isteğinin `401`'i aynı yolu izler. Ölçüm araç düzenleme kaydetmesi ve
  personel pasifleştirmesiyle yapılır. Pasifleştirmenin hedefi artık `adminPath()` değil, bulunulan
  adres (`/admin/staff`) olur.
- **AC-37.** [V] İkinci adım kurulumunda yanlış onay kodu (`401 identity.two_factor_invalid`) gezinme
  **yapmaz**; ekran kendi hatasını gösterir ve `location.assign` çağrılmaz.
- **AC-38.** [V] Yükleme isteğinin `403`'ü gezinme yapmaz (`0006` AC-27 korunur). `500` de gezinme
  yapmaz; ekran kendi hata durumunu gösterir.
- **AC-39.** [E] Yönetici paylaşılan oturumla bir aracın düzenleme ekranını açar, ardından oturum
  çerezi silinir ve kaydetme düğmesine basılır. Giriş formu aynı adreste görünür. Bu kriter
  oturumu gerçekten silen bir test olduğu için paylaşılan oturumu bozmayacak biçimde kurulur
  (`yoneticiOlarakGirAsync` çerezi yeniden yazar; ya da ikinci adımı olmayan bir rol kullanılır).

### İlk paket ve belgeler (D12, D14, D15)

- **AC-40.** [Ö] İlk paket (gzip) main'e göre ≤ **+24 B**. main ve head aynı komutla derlenir;
  sayılar PR'da tabloyla verilir.
- **AC-41.** [H] `GET /admin/staff` (oturumsuz), `GET /admin` ile aynı panel belgesini aynı
  `Content-Type` ve aynı `noindex` başlığıyla döndürür. Ortam açıkça kurulur (`0029` D9).
- **AC-42.** [Ö] Vitrin girişinin derleme çıktısında açılış tablosu, dönüş yardımcısı ve oturum
  düştü yardımcısının modülleri yoktur. Ölçüm Vite manifestinden ya da kaynak haritasından yapılır.
- **AC-43.** [V] Mevcut eksik anahtar ve elle yazılmış metin kapıları yeşil. Yeni çeviri anahtarı
  eklenmemiştir (C6).
- **AC-44.** `docs/frontend.md` § 2 D14'ün dört kuralını taşır.

---

## Definition of Done

- [ ] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi.
- [ ] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0031-ac<n>.png`):
      AC-15 ve AC-16. `0006-ac55.png` yalnız bu kartın spec'leriyle yeniden üretildi (D9). RTL
      kriteri yok; `0006` AC-55'in kanıtı Arapça.
- [ ] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil. Tek yeni Host testi AC-41; ortam açıkça
      kurulur. Sunucu kodu değişmedi (C1).
- [ ] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok.
- [ ] <!-- DoD:T5 --> Yeni migration **yok**.
- [ ] <!-- DoD:T6 --> Çeviri anahtarları: yeni anahtar **yok** (C6); eksik anahtar kontrolü yeşil.
- [ ] <!-- DoD:T7 --> Yeni domain terimi **yok** ("açılış" bir ekran adresidir, domain terimi değil).
- [ ] <!-- DoD:T8 --> Mimari karar **yok** (Karar Defteri değişmez); `docs/frontend.md` § 2 güncellendi (D14).
- [ ] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4).
- [ ] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez.
- [ ] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı.
- [ ] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi.
- [ ] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç) ve spec `specs/done/` klasörüne
      taşındı; ardından `tests/Architecture.Tests`in TAMAMI koşturuldu.
- [ ] "Bilerek değişecek eski testler" tablosu dışında değişen bir test varsa PR'da gerekçesiyle
      listelendi.
- [ ] **Negatif kanıtlar** PR'da (önce `git diff` ile sabotajın uygulandığı doğrulanır,
      `negatif-kanit-sabotaj-uygulanmadi`):
      - AC-29: parametre okuyan satır eklenince kırmızı;
      - AC-11: açılış tablosunda danışmana `gallery` verilince kırmızı;
      - AC-37: oturum düştü tanımına `two_factor_invalid` eklenince kırmızı;
      - AC-34: listeden bir görünümün yardımcıya bağlantısı kaldırılınca kırmızı.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | | |
| **Kriter sayısı: önce → bugün** | → | |
| **Spec revizyon sayısı** | | |
| **Düzeltme turu sayısı** | | |
| **Dış bulgu (gerçek/gürültü)** | / | |
| **Uygulama içi bulgu** | | |
| **Regresyon sayısı** | | |
| **Kaçan hata** | | |

**Bu spec'ten çıkarılan ders:**
