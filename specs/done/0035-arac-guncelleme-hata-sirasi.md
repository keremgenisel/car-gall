# 0035 — Araç yazmada hata sırası: gövde kuralları bulunamadıdan önce

| | |
|---|---|
| **Durum** | Tamamlandı (2026-12-01) — kararlar ve kriterler #167 → `903731e`, uygulama #168 → `3d2e993` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `VehicleCatalog` (araç düzenleme, araç kaydı, araç medyası komutları; `Vehicle` agregatının iki doğrulayıcısı dışa açılır) · `Identity` (rol kodu, iki satır) · `Host.Tests`, `VehicleCatalog.Tests`, `Identity.Tests` · bir vitest sahtesi · `docs/conventions.md` § 5 |
| **Bağımlı spec'ler** | `0010a` (AC-5), `0010b` (AC-4, AC-5, AC-8, AC-9, AC-11, AC-12), `0012a` (AC-8, AC-9), `0016a` (AC-13, AC-15), `0008` (AC-10), `0020` (D14), `0021` (D23), `0029` (B7/P4, D5), `0030` (D6), `0034` (SS1, X1) |
| **Karar bekliyor** | yok — D1–D9 Proje Yöneticisi kararı (2026-12-01); D7 → `0036`, D6 bu kartta; şartlar (a)–(d) AC-24–AC-31'de. Sahibe soru yok. |

> **Kaynak:** sahip kararı (2026-12-01), `0034` SS1 (a): `0034`'ün 10. adayı ayrı küçük bir hata
> kartına gider. Aday `0029` PR #148'den geldi. Proje Yöneticisi iki iş istedi. Birincisi bütün
> `/api/admin/vehicles` yazma uçlarını ve aynı biçimdeki öbür yönetim yazma uçlarını taramak. İkincisi
> bugünkü davranışı kararlardan önce kodda ve gerçek isteklerle ölçmek. Ölçüm `d22ebb9` üzerinde
> yapıldı. Host'un tamamı (`WebApplicationFactory`, PostgreSQL 17 konteyneri) ve oturum açmış bir
> Yönetici kullanıldı. 61 istek gönderildi. Ölçüm testi geçiciydi ve commit edilmedi; sonuç tablosu
> § Context'te.
>
> **Onay (Proje Yöneticisi kararı, 2026-12-01):** D1–D9 onaylandı.
> - **D7:** ayrı kart `0036`. § 5'te altı uç ölçülen bugünkü sırasıyla ve "`0036`'da kapanır" notuyla
>   bilinen istisna olarak listelenir. Gövde ↔ sürüm sorusu `0036`'ya gider.
> - **D6:** bu kartta kalır. Var olan personele `404 staff_not_found` yanıltıcı bir yanıttır, gerçek
>   bir kusur.
> - **Şartlar:**
>   - (a) `422` gövdesi ve günlük reddedilen değeri yansıtmaz → AC-24, AC-25.
>   - (b) "komut sayısı 0" ölçüsünün aynı düzenekte ">0" var eşi → AC-26.
>   - (c) birden çok bellek içi hatada sonuç belirlenimli ve yazılı → R9, AC-27, AC-28.
>   - (d) `identity.invalid_role`'da panelin ne gösterdiği ve arayüzden ulaşılabilirlik → AC-29–AC-31.
> - **CLARIFY (QA 1 @`cd80330`, 0/3/5; Proje Yöneticisi kararı 2026-12-01, hepsi uygulanır):**
>   - B1: sayaç mekanizması günlük yolu, sınıflanamayan satır kırmızı; `dealership` > 0 var eşi (D5, AC-26).
>   - B2: `media` şeması (R5, AC-14–16).
>   - B3: R9'un her ardışık çifti, iki girdi içi satır (AC-27, AC-28).
>   - B4: personel ekleme sırası R9'da, AC-20 satırı, S34.
>   - B5: AC-18 iki parçalı, S35.
>   - B6: S23 ve S28 belirlenimli.
>   - B7: grep ve dokunulan liste.
>   - B8: AC-24 cümlesi ölçülen isteklerle sınırlı, AC-12'ye `vehicle_catalog`.
> - *(c) için not:* bu uçların gövdesinde `errors[]` listesi yok. `CatalogProblems` ve `IdentityProblems`
>   tek `errorCode` + `field` döndürüyor ve komutlar ilk hatada duruyor (`d22ebb9`). Bu yüzden şart
>   "listenin sırası" olarak değil, "hangi tek hatanın döndüğü yazılı kural sırasıyla belirlenir"
>   olarak yazıldı (R9). Liste döndüren biçime geçmek davranış değişikliği olur ve kapsam dışıdır (X6).

---

## Intent

Personel bir aracı düzenlerken formda bir hata yaparsa sistem ona önce o hatayı söylemeli. Bugün
bazı durumlarda önce başka bir şey söyleniyor. Örnek: araç bu arada silinmişse personel formdaki
yanlış değeri hiç öğrenmiyor, "araç bulunamadı" görüyor. Bir başka örnek: şase numarası da yanlışsa
yalnız şaseyi öğreniyor. Düzeltip yeniden gönderdiğinde ikinci hatayla karşılaşıyor. Kural
`0029`'da zaten yazıldı: formun kendi içindeki hatalar, kayda ya da veritabanına bakılmadan önce
söylenir. Bu kart kuralı araç kaydı, araç düzenleme ve fotoğraf sırası ekranlarında tutturuyor. Bir
de personel rolü değiştirilirken tanınmayan rolün "personel bulunamadı" diye bildirilmesini
düzeltiyor. İş bittiğinde aynı yanlış form her zaman aynı hatayı alır; aracın var olup olmaması bunu
değiştirmez.

---

## Requirements

- **R1.** Araç düzenleme (`PUT /api/admin/vehicles/{id}`), gövdenin **yalnız kendisine bakarak**
  verilebilen bütün hataları araç okunmadan önce verir. Bu hatalar bellek içi hatalardır ve sırayla
  şunlardır:
  - bağlama;
  - renk;
  - dört tip kodunun biçimi;
  - fiyat;
  - ilan başlığı ve açıklaması;
  - eksik çekirdek alan;
  - model yılı aralığı ve eksi kilometre;
  - boş şube kimliği;
  - boş model kimliği;
  - opsiyonel değerlerin bellek içi kuralları: defterde olmayan anahtar, harita biçimi, tip uyuşmazlığı,
    ayrıştırma ve metin kuralı.
- **R2.** Hedef aracın **kendisine** ya da veritabanına bağlı hatalar bulunamadıdan **sonra** gelir:
  - şase değişmezliği (saklanan şaseyle karşılaştırılır);
  - model ve tip kodlarının varlığı (pasif modelde aracın kayıtlı modeli muaftır);
  - şubenin varlığı ve kapalılığı (kayıtlı şube muaftır);
  - opsiyonel alanın kapalı olması (alan ayarı okunur).

  Bu dördünün birbirine göre sırası bugünküyle aynı kalır.
- **R3.** Araç kaydı (`POST /api/admin/vehicles`) aynı kuralı izler. Model yılı aralığı, eksi kilometre,
  boş şube ve boş model kimliği, model, tip kodu ve şube aramalarından önce koşar. Kayıtta bulunamadı
  yoktur. Değişen tek şey hangi `422`'nin önce geldiğidir.
- **R4.** Araç medyası (`PUT /api/admin/vehicles/{id}/media`) yinelenen kimliği araç okunmadan ve
  varlıklar aranmadan önce reddeder. Var olmayan varlık ve logo türü veritabanı denetimidir; aracın
  bulunamadısından sonra gelir.
- **R5.** Bellek içi bir kuraldan düşen istek, kimlik doğrulama dışında **hiçbir** veritabanı
  komutu çalıştırmaz. Kapsam `vehicle_catalog`, `vehicle_reference`, `dealership` ve *(CLARIFY B2)*
  `media` şemalarıdır. Bu, `0029` P4'ün ölçülebilir hâlidir.
- **R6.** Personel eklerken ya da rol değiştirirken tanınmayan rol kodu `422` `identity.invalid_role`
  (`field: "role"`) ile reddedilir. Bugün `404` `identity.staff_not_found` dönüyor (D6). Panel bu kodu
  bugünkü gibi genel hata satırında gösterir.
- **R7.** Hata kodları, alan adları ve yanıt gövdesinin biçimi değişmez. Değişen yalnız aynı istekte
  iki hata olduğunda hangisinin döndüğüdür. Tek istisna R6'nın yeni kodudur.
- **R9.** *(Şart (c).)* Yanıt **tek** hata taşır. Birden çok bellek içi hata varsa dönen hata şu
  sırayla belirlenir; bu sıra `docs/conventions.md` § 5'e değil, bu spec'e ve komutun yorumuna yazılır:
  - **Düzenleme:** renk → tip kodu biçimi (kasa, yakıt, vites, çekiş, donanım) → fiyat → ilan başlığı →
    ilan açıklaması → eksik km → eksik yıl → eksi km → yıl aralığı → boş şube → boş model → opsiyonel
    değerler.
  - **Opsiyonel değerlerde** gövdedeki dizi sırası geçerlidir. İlk bozuk girdinin hatası döner. Girdi
    içinde sıra: defter → biçim (harita/tip) → ayrıştırma → metin kuralı.
  - **Kayıt:** şase → renk → tip kodu biçimi → fiyat → eksi km → yıl aralığı → boş şube → boş model.
  - *(CLARIFY B4)* **Personel ekleme** (`StaffCommands.AddAsync`, bugünkü sıra korunur): görünen ad →
    giriş kimliği biçimi → giriş kimliği metin kuralı → **rol** → parola → tercih edilen dil → *(veritabanı)*
    şube varlığı → giriş kimliği tekilliği. **Rol değiştirme:** rol → *(veritabanı)* personel.
  - **Eksi km ile yıl aralığı** arasındaki sıra `Vehicle.ValidateCore`'un bugünkü sırasıdır (önce km,
    `Vehicle.cs:234-241`); D2 onu değiştirmez.
- **R8.** Sıra kuralı `docs/conventions.md` § 5'e yazılır. Kuralı bugün tutmayan uçlar orada adıyla
  "bilinen istisna" olarak listelenir (D7, D8).

---

## Constraints

### Uyulması zorunlu

- **C1.** Tek kaynak: model yılı/kilometre kuralı `Vehicle`'da, yinelenen medya kuralı
  `Vehicle.ReplaceMediaAssets`'te kalır. Komut bu kuralların **aynı** doğrulayıcısını erken çağırır
  ve kuralı kopyalamaz. Agregatın yazma metotları kendi denetimini sürdürür; bu çift denetim değil,
  invariantın bekçisidir (D2).
- **C2.** Uç gövdeleri ince kalır (`docs/conventions.md` § 3). Sıra komut katmanında kurulur, uca
  "önce var mı bak" sorgusu eklenmez.
- **C3.** Yeni migration, yeni çeviri anahtarı ve yeni domain terimi **yok**. Arayüz değişmez,
  `docs/evidence/` değişmez.
  - *AP-08 (PM onayı, 2026-12-01):* tek istisna personel ekleme formu (AC-22): formda yeri olmayan bir alanın hatası
    (rol, dil, şube, bilinmeyen alan) bugün hiçbir yerde görünmüyordu; artık genel hata kutusunda
    (`add-staff-error`) basılır. Yerli alanlar formun kendisinden türetilir. Çeviri anahtarı eklenmez.
- **C4.** Reddedilen istek araca dokunmaz. Bugünkü "reddedilen istek alanları değiştirmez"
  ölçüleri (`0010b` AC-8, AC-5) yeşil kalır.
- **C5.** `0010b` AC-4 bozulmaz. Geçerli gövdeyle var olmayan araç bugünkü gibi `404`
  `vehicle.not_found` döner.

### KAPSAM DIŞI

- **X1.** Marka, model, şube, galeri ve içerik (sayfa, SSS) yazma uçları. *Neden:* aynı kusur
  ölçüldü, ama bu uçların sırası iki soruya bağlı (D7). Birincisi gövde ile bulunamadının sırası.
  İkincisi gövde ile **sürüm çakışmasının** (`409`) sırası; bugün sürüm gövdeden önce. `0030` alan
  ayarında gövdeyi sürümden önce koydu. İkinci soru bu kartın tohumunda yok. Önerilen: ayrı kart
  `0036` (D7).
- **X2.** Şase metin kuralı. Düzenlemede şase saklananla karşılaştırılıyor ve yasak karakterli şase
  `vehicle.vin_immutable` (`422`) alıyor. *Neden:* değişmez alan "yeni değer" değildir. Kod `422`
  kalıyor ve kullanıcının yapacağı şey aynı: şaseye dokunmamak. `0029`'un listesinde şase kayıtta
  var, düzenlemede yok.
- **X3.** Sıfır medya kimliği (`00000000-…`). Bugün `vehicle.media_asset_not_found` alıyor. *Neden:*
  kimliğin varlığı `Media`'nın bilgisi. Sıfır kimliği bellek içi saymak, aynı kodu iki ayrı
  yerden üretirdi.
- **X4.** Toplu eylem, durum geçişleri ve satışı geri alma. *Neden:* ölçüldü ve kurala zaten
  uyuyorlar. Toplu eylemde rota kimliği yok. Geçişlerde gövde yok. Satışı geri alma gerekçeyi ve hedef
  durumu aracı okumadan önce denetliyor: var olmayan araç ve boş gerekçe birlikte gelince `422`.
- **X6.** *(Şart (c).)* Birden çok hatayı liste olarak döndürmek. *Neden:* araç ve kimlik uçları
  bugün tek hata döndürüyor. Liste biçimi istemci sözleşmesini değiştirir; bu kartın konusu yalnız
  sıradır.
- **X5.** Personel parola sıfırlama, ikinci adım sıfırlama, alan ayarı, alternatif metin, galeri
  logosu ve talep silme. *Neden:* tarandı ve kurala zaten uyuyorlar (§ Context).

---

## Context

### Ölçüm: araç uçları (`d22ebb9`, gerçek istek)

`YOK` = var olmayan araç kimliği, `VAR` = az önce oluşturulmuş araç. Gövdenin geri kalanı geçerli.
"Sonra" sütunu bu kartın hedefidir.

| # | Uç | Hedef | Gövdedeki sorun(lar) | Bugün | Sonra |
|---|---|---|---|---|---|
| 1 | PUT | YOK | yok (geçerli) | `404 vehicle.not_found` | aynı |
| 2 | PUT | YOK | tramer `"1000\u0085"` (NEL, metin kuralı) | `404 vehicle.not_found` | `422 text.invalid_characters` `damage_record_amount` |
| 3 | PUT | YOK | tramer `"abc"` | `404` | `422 vehicle.invalid_field_value` |
| 4 | PUT | YOK | tanımsız anahtar `yok_alan` | `404` | `422 vehicle.field_not_declared` |
| 5 | PUT | YOK | `paint_change_map` `partMap: null` | `404` | `422 vehicle.invalid_field_value` |
| 6 | PUT | YOK | `branchId` boş | `404` | `422 vehicle.branch_required` |
| 7 | PUT | YOK | `vehicleModelId` boş | `404` | `422 vehicle.reference_not_found` `vehicleModelId` |
| 8 | PUT | YOK | `modelYear` 1800 | `404` | `422 vehicle.implausible_model_year` |
| 9 | PUT | YOK | km −1 | `404` | `422 vehicle.negative_mileage` |
| 10 | PUT | YOK | renk NUL | `422 text.invalid_characters` `color` | aynı |
| 11 | PUT | YOK | km eksik | `422 vehicle.core_field_missing` | aynı |
| 12 | PUT | YOK | `modelYear: "x"` (bağlama) | `422 request.invalid_body` | aynı |
| 13 | PUT | YOK | bilinmeyen model + yıl 1800 | `404` | `422 vehicle.implausible_model_year` |
| 14 | PUT | YOK | bilinmeyen kasa + km −1 | `404` | `422 vehicle.negative_mileage` |
| 15 | PUT | YOK | şase değişik + NEL | `404` | `422 text.invalid_characters` |
| 16 | PUT | YOK | şase değişik + km −1 | `404` | `422 vehicle.negative_mileage` |
| 17 | PUT | YOK | şase değişik + şube boş | `404` | `422 vehicle.branch_required` |
| 18 | PUT | YOK | bilinmeyen şube + NEL | `404` | `422 text.invalid_characters` |
| 19 | PUT | VAR | geçerli | `204` | aynı |
| 20 | PUT | VAR | 2–11 tek tek | her biri kendi `422`'si | aynı |
| 21 | PUT | VAR | bilinmeyen model + yıl 1800 | `422 vehicle.reference_not_found` | `422 vehicle.implausible_model_year` |
| 22 | PUT | VAR | bilinmeyen kasa + km −1 | `422 vehicle.reference_not_found` `bodyType` | `422 vehicle.negative_mileage` |
| 23 | PUT | VAR | şase değişik + NEL | `422 vehicle.vin_immutable` | `422 text.invalid_characters` |
| 24 | PUT | VAR | şase değişik + km −1 | `422 vehicle.vin_immutable` | `422 vehicle.negative_mileage` |
| 25 | PUT | VAR | şase değişik + şube boş | `422 vehicle.vin_immutable` | `422 vehicle.branch_required` |
| 26 | PUT | VAR | bilinmeyen şube + NEL | `422 vehicle.branch_not_found` | `422 text.invalid_characters` |
| 27 | media | YOK | yinelenen (var olmayan) kimlik ×2 | `404 vehicle.not_found` | `422 vehicle.duplicate_media_asset` |
| 28 | media | VAR | yinelenen (var olmayan) kimlik ×2 | `422 vehicle.media_asset_not_found` | `422 vehicle.duplicate_media_asset` |
| 29 | revert-sale | YOK | boş gerekçe | `422 …reason_required` | aynı (X4) |
| 30 | POST | — | bilinmeyen model + yıl 1800 | `422 vehicle.reference_not_found` | `422 vehicle.implausible_model_year` |
| 31 | POST | — | bilinmeyen şube + km −1 | `422 vehicle.branch_not_found` | `422 vehicle.negative_mileage` |

Satır 2 ve 23 tohumun iki cümlesidir; ikisi de ölçüldü ve doğrulandı.

**Neden NEL?** Tramer tutar tipli. Ayrıştırıcı değeri kırpıyor (`OptionalFieldValue.cs:130`) ve NEL
.NET'te boşluk sayılıyor. Bu yüzden `"1000\u0085"` ayrıştırıcıdan geçiyor, ardından metin kuralı onu
kenarda da yasaklıyor (`0029` AC-1). `\u0001` ayrıştırıcıda düşer ve `invalid_field_value` alır;
metin kuralını ölçmez.

### Kod: bugünkü sıra

`UpdateVehicleCommand.ExecuteAsync`:

- `:76-131`: bellek içi denetimler. Sırayla renk, tip kodu biçimi, fiyat, başlık, açıklama, eksik
  km/yıl.
- `:134-141`: araç okunur ve bulunamazsa `404` döner.
- `:145`: şase değişmezliği.
- `:150-158`: ilan.
- `:160`: referanslar. Boş model kimliği burada veritabanına soruluyor
  (`VehicleWriteRules.cs:184`).
- `:175`: şube. Boş şube denetimi `VehicleWriteRules.cs:231`'de, yani okumadan sonra.
- `:182`: opsiyonel değerler. Alan ayarı okunuyor (`:288`), ardından anahtar başına sırayla
  defter → kapalı → harita/tip/ayrıştırma/metin kuralı.
- `:193`: `ChangeCoreDetails`. Model yılı ve km aralığı burada (`Vehicle.cs:232-241`), yazmadan
  hemen önce.

`CreateVehicleCommand` (`:61-171`):

- Şase → renk → tip → fiyat, bellek içi.
- Referanslar `:102`, şube `:116`.
- Model yılı ve km aralığı `Vehicle.Create` içinde, referans ve şube aramalarından sonra.

`UpdateVehicleMediaCommand`:

- Araç `:23-29`.
- Varlık araması `:36-58`, logo türü `:63-84`.
- Yinelenen kimlik `Vehicle.ReplaceMediaAssets` (`Vehicle.cs:274`) içinde, en sonda.

### Ölçüm ve iz: öbür yönetim yazma uçları

Kodda tarandı (`d22ebb9`). Yıldızlı satırlar gerçek istekle de ölçüldü. Sorun hep `"…\u0000…"` ad
ve `version: 999`.

| Uç | Bugünkü sıra | YOK + bozuk | VAR + bozuk + bayat sürüm |
|---|---|---|---|
| `PUT /reference/brands/{id}` * | 404 → 409 → 422 | `404 brand.not_found` | `409 concurrency.lost` |
| `POST /reference/brands/{id}/models` * | 404 → 422 | `404 brand.not_found` | — |
| `PUT /reference/models/{id}` * | 404 → 422 `brandId` → 409 → 422 ad | `404 vehicle_model.not_found` | `409 concurrency.lost` |
| `PUT /branches/{id}` * | 404 → 409 → 409 kapalı → 422 | `404 branch.not_found` | `409 concurrency.lost` |
| `PUT /gallery` * | 404 → 409 → 422 | — | `409 concurrency.lost` |
| `PUT /content/pages/{id}` * | 404 → 409 → 422 | `404 content.page_not_found` | `409 concurrency.lost` |
| `PUT /content/faq/{id}` | 404 → 409 → 422 (`ContentCommands.cs:194-215`) | — | — |
| `POST /staff`, `POST /staff/{id}/role` * | rol 422'si 404 kılığında (D6) | `404 identity.staff_not_found` `field=role` | VAR'da da aynı `404` |
| `POST /staff/{id}/password-reset` | 422 → 404 ✔ | — | — |
| `PUT /media/assets/{id}/alt-text` * | 422 → 404 ✔ | `422 text.invalid_characters` | sürüm yok |
| `PUT /gallery/logo` | 422 (boş kimlik) → 404 ✔ | — | — |
| `PUT /catalog/field-settings/{key}` | bağlama → defter 404 (bellek) → 422 → DB 404 → 409 ✔ (`0030` D6) | — | — |
| `POST /leads/{id}/anonymize` | sorgu 422 → 404 → 409 ✔ | — | — |

Sürüm taşıyan uçlarda iki ayrı soru var: gövde mi bulunamadı mı, gövde mi sürüm mü. `0030` ikincisinde
gövdeyi öne aldı (alan ayarı, `AlanAyariZinciriTests.cs:271-277`). Öbür beş uç sürümü öne alıyor.
Birini değiştirmek bayat sekmedeki personelin gördüğü sırayı da değiştirir. Bayat sekmede bugün
`409` alan ve sayfayı tazeleyen personel, kuralı değiştirdikten sonra önce alan hatasını alır,
düzeltir, ardından `409` alır ve düzelttiğini kaybeder. Bu bir ürün tasarımı sorusu; tohumda yok.
Bkz. D7.

### Rol hatası (`StaffCommands.cs:73-76` ve `:132-135`)

Tanınmayan rol `Error.With(IdentityErrors.StaffNotFound, "field", "role")` döndürüyor ve bu `404`'e
eşleniyor (`IdentityProblems.cs:50`). Personel var olsa da aynı. Ölçüldü:
`POST /staff/{var-olan}/role {role:"uzayli"}` → `404 identity.staff_not_found field=role`.

- Backend testi yok (`tests/`'te `staff_not_found` hiç geçmiyor).
- Panel bu durumu genel mesaja düşürüyor (`0008` AC-10). Vitest sahtesi bugünkü yanlış yanıtı
  kopyalıyor (`StaffRowActions.test.tsx:226`).
- Kodun anlamı "personel yok"; rol için kullanılması `docs/conventions.md` § 5'in "kod bir kez
  yayınlandıktan sonra anlamı değişmez" kuralına aykırı.

---

## Verilen kararlar

**D1 — Araç düzenlemede iki aşamalı doğrulama.** `UpdateVehicleCommand` üç aşamaya bölünür:

1. **Bellek içi:** R1'in listesi. Bugünkü `:76-131` sırası korunur, ardına şunlar eklenir:
   - (a) model yılı ve km aralığı (D2);
   - (b) boş şube → `vehicle.branch_required`;
   - (c) boş model → `vehicle.reference_not_found` `vehicleModelId`;
   - (d) opsiyonel değerlerin bellek içi geçişi. Her girdi için sırayla: defterde mi
     (`VehicleFieldDefinitions`), harita mı tip mi, ayrıştırma, metin kuralı.
2. **Varlık:** araç ve ilan okunur → `404 vehicle.not_found`.
3. **Hedefe ve veritabanına bağlı:** şase değişmezliği → referanslar → şube → opsiyonel alanların
   kapalılığı. Kapalılık için alan ayarı okunur.

- **Opsiyonel değerler iki geçişte çözülür.** Birinci geçiş (bellek içi) değeri üretir. İkinci geçiş
  yalnız kapalılığı sorar. Kapalı alan + bozuk değer bugün `vehicle.field_closed` alıyor; sonra bozuk
  değerin kodunu alır. Bu R1'in doğal sonucu: bozuk değer hangi alana gelirse gelsin bozuktur.
- `ValidateBranchAsync` boş şube denetimini **kaybetmez**; boş kimlik oraya hiç ulaşmaz ama denetim
  savunma olarak kalır. *AP-08 (PM onayı, 2026-12-01):* `ValidateReferencesAsync`'te boş model için ayrı bir denetim
  bugün de yok: boş model kimliği veritabanına sorulur ve bulunamaz; değişmedi. Erken denetim ayrı ve
  küçük bir statik yöntemdir: `VehicleWriteRules.ValidateIds(branchId, modelId)`. Aynı kodları üretir.
- *Gerekçe:* `0029` B7/P4 ("bellek içi önce, veritabanı sonra") ve PM'in hedefi (gövde `422`'si
  bulunamadıdan önce). Hedefe bağlı kurallar (şase, kayıtlı model/şube muafiyeti) aracı okumadan
  koşamaz. Bu yüzden onlar `404`'ten sonra gelir. Bu sıra `0030` D6'nın alan ayarındaki sırasıyla aynı
  biçimdedir.
- *Bedel:* opsiyonel değerler iki döngüden geçer; en çok 2 girdi var. Silinmiş araca bozuk form
  gönderen personel önce alan hatasını görür, düzeltince `404`'ü görür. İki gidiş-dönüş olur; bugün
  bir. Bilerek kabul: formun hatası araçtan bağımsız bir gerçek ve araç silinmişse sayfa yine
  "bulunamadı"ya düşer.

**D2 — Agregatın kuralı erken çağrılır, kopyalanmaz.** `Vehicle.ValidateCore(int, int)` bugün
`private static`; `internal static` olur. Adı `Vehicle.ValidateCoreValues` olur (yeni ad, aynı
gövde). Komut onu aşama 1'de çağırır. Hata alanı eşlemesi bugünkü `:202-206` ile aynıdır:
`NegativeMileage` → `mileageKilometers`, öbürü → `modelYear`. Eşleme tek bir yardımcıya taşınır ve iki
komut onu paylaşır. `ChangeCoreDetails` ve `Create` aynı yöntemi çağırmayı sürdürür. Medya için de
aynısı yapılır: `Vehicle.HasDuplicateMedia(IReadOnlyList<Guid>)` `internal static` olur ve
`ReplaceMediaAssets` onu kullanır.

- *Gerekçe:* C1. İki yolun iki kuralı `0010a` D8'in bilinen tuzağı (3).
- *Bedel:* kural iki kez koşar: komutta erken, agregatta yazarken. Maliyeti iki tamsayı
  karşılaştırması.
- *AP-08 (PM onayı, 2026-12-01):* AC-18 (i)'nin tarayıcısı ad tabanlı kirlenmeyi komut dosyası içinde sabit noktaya kadar
  izler: yerel değişken, atama, ayrıştırma, desen tanımı, `foreach`, aynı dosyadaki yönteme ya da yerel
  işleve geçen argüman → parametre; ilişkisel desende yönettiği ifade ya da özellik adı; `Math.Clamp/Max/Min`.
  *Sınır:* akış dosyayı aşmaz; başka tipin alanı ya da özelliği üzerinden geçen değer görülmez.
- *AP-08 (PM onayı, 2026-12-01, QA 2 yeniden denetimi):* kirlenme lambdaya (kirli alıcılı ya da argümanlı çağrıya geçen lambda, LINQ dahil; yerel lambda
  değişkeninin çağrısı) ve `out` argümanına da akar; `==` ve `!=` karşılaştırmadır (BULGU-4). Türemiş adlar yalnız
  değişken olarak eşleşir (üye adı değil). *Ek sınır:* karşılaştırma olmayan biçimler görülmez: daraltan dönüşüm
  (`checked((uint)km)`) ve küme üyeliği (`Enumerable.Range(1900, 301).Contains(yil)`).
- *AP-08 (PM onayı, 2026-12-01, QA 2 ikinci yeniden denetimi):* `ref` argümanı `out` gibi kirlenir (N1); kirli çağrıya
  argüman olarak geçen yöntem grubu (`new[] { yil }.Any(Gecersiz)`) lambda gibi, aynı dosyadaki yöntemin parametrelerini
  kirletir (N2). `== null` ve `!= null` karşılaştırma değildir, `is null` gibi serbesttir (N3, yanlış kırmızıydı);
  `== 0` karşılaştırmadır. **Kural (PM, 2026-12-01):** bu turdan sonra tarayıcının kaçırdığı her yeni kirlenme biçimi
  bu Bedel'e bilinen sınır olarak yazılır, tarayıcı genişletilmez (sayılan liste bitmez, `0033` dersi); yalnız yanlış
  kırmızı düzeltilir.
  *Bilinen sınır (QA 2 son kontrol, PM kapanışta ekledi):* N2 yalnız çıplak adlı yöntem grubunu görür;
  `this.Gecersiz` ya da `Komut.Gecersiz` biçimindeki nitelikli yöntem grubu kaçar (yukarıdaki kural gereği genişletilmez).
- *AP-08 (PM onayı, 2026-12-01, QA 2 ikinci yeniden denetimi), AC-18 (ii) sınırı (N4):* (ii) bir **varlık** ölçüsüdür:
  çağrının dosyada bulunduğunu denetler, sonucunun kullanıldığını değil. `_ = Vehicle.HasDuplicateMedia(ids);` yanında
  bir kopya kural (i)'nin taramadığı medya dosyasında yeşil kalır. Yeni mekanizma eklenmez.

**D3 — Araç kaydı aynı sıraya geçer.** `CreateVehicleCommand`'da sıra şöyle olur:

- şase → renk → tip → fiyat;
- **yıl/km (D2) → boş şube/model (D1-b,c)**;
- referanslar → şube → `Vehicle.Create` → kaydetme (tekil şase `409`).

`Vehicle.Create`'in kendi denetimi kalır (D2).

- *Gerekçe:* PM "bütün `/api/admin/vehicles` yazma uçları" dedi ve kayıt da P4'ü bozuyor (satır 30–31).
  Düzenlemeyle aynı yardımcıyı kullanmak iki yolun ayrışmasını önler.
- *Bedel:* yok; kayıtta `404` yok, yalnız iki `422`'nin sırası değişiyor.

**D4 — Medyada yinelenen kimlik önce.** `UpdateVehicleMediaCommand` sırası şöyle olur:

- yinelenen kimlik (`D2`, `vehicle.duplicate_media_asset`);
- araç (`404`);
- varlık araması (`media_asset_not_found`);
- logo türü;
- `ReplaceMediaAssets`.

- *Gerekçe:* R4; satır 27–28.
- *Bedel:* yok.

**D5 — Ölçü bir sıra matrisidir, R5 komut sayacıyla ölçülür.** Yeni Host testi
`tests/Host.Tests/AracYazmaSirasiTests.cs`, § Context tablosunun 1–31. satırlarını `[Theory]` olarak
koşar. Her satırda tam `status`, `errorCode` ve `field` beklenir.

*(CLARIFY B1)* **R5'in sayacı tek mekanizmadır: günlük yolu.** `DbCommandInterceptor` **kullanılmaz**:
yalnız kendi `DbContext`'ini görür. Model araması `VehicleReferenceDbContext`'ten
(`ReferenceQueries.cs:127`), şube araması `DealershipDbContext`'ten (`BranchQueries.cs:97`) geçiyor.

Yöntem `0031` AC-68'inkidir (`PanoOzetiZinciriTests.cs:239-252`):
- **Seçim:** `BaglamaOrtami.Izli` isteğe bir `TraceId` verir. `BaglamaOrtami.IstegeAit` o isteğin
  kayıtlarını seçer.
- **Komutlar:** seçilen kayıtlardan `Microsoft.EntityFrameworkCore.Database.Command` kategorisinde ve
  `Executed DbCommand` içerenler alınır. *AP-08 (PM onayı, 2026-12-01):* `Failed executing DbCommand` da sayılır
  (veritabanında düşen komut veritabanına gitmiştir). Kategorinin komut yürütmeyen bilinen yaşam döngüsü
  kayıtları (oluşturma, başlatma, yürütülüyor, okuyucunun kapanması) açık bir listeyle sayılmaz; kategoride
  bunların dışındaki her kayıt **kırmızı** verir.
- *AP-08 (PM onayı, 2026-12-01, QA 2 yeniden denetimi):* **İkinci katman: sürücü günlüğü (BULGU-1).** EF'in kategorisi ham ADO komutunu
  (`GetDbConnection().CreateCommand()`) görmez. Test süreci, veri kaynakları kurulmadan önce Npgsql'in genel günlüğünü
  bağlar (`NpgsqlGunlugu`; yalnız `Npgsql.Command`, TraceId ortam `Activity`'den). Sürücü katmanında "Executing
  command:" ve "Executing batch:" sayılır (düşen komut da); "Cleaning up reader", "Command/Batch execution
  completed" ve veriye dokunmayan işlem denetimi (`SAVEPOINT`, `RELEASE`, `ROLLBACK TO`) açık listeyle sayılmaz;
  başka her kayıt ve öneksiz ya da çok önekli komut kırmızıdır. AC-8, AC-12, AC-14–16'nın sıfırları iki katmanda da
  0, AC-26 ve var eşleri iki katmanda da > 0'dır.
- *AP-08 (PM onayı, 2026-12-01):* sürücü günlüğü bütün Host takımında açık olduğu için yalnız **kurulu bir ölçümde**
  saklar: ölçüm ölçülen ve gürültü isteklerinin TraceId'lerini kurar (`NpgsqlGunlugu.Kur`), yazıcı yalnız kurulu
  TraceId'nin kaydını o ölçümün kuyruğuna koyar, ölçüm bırakılınca kuyruk gider. Kilitsiz; modül başlatıcısında,
  Host'tan önce kurulur. Süreç sonunda kurulu iz, saklanan kayıt ve en yüksek eşzamanlı kayıt sayısı bir kez yazılır.
  Kurma kapalıyken (Q6) AC-8, AC-12 ve AC-14–16'nın var eşleri kırmızıdır.
- **Sınıflama:** her satır içerdiği şema önekine göre sınıflanır. Önekler `identity.`,
  `vehicle_catalog.`, `vehicle_reference.`, `dealership.` ve `media.`'dır.
- **Kırmızı:** hiçbir öneki taşımayan ya da birden çok önek taşıyan satır, sayılmadan **kırmızı**
  verir. Mesaj satırı değil, yalnız sınıflanamadığını ve sırasını söyler.

Bu kural sayacın görmediği bir şema yolunun sessizce 0 saymasını önler.

- *Gerekçe:* sıra kuralı en kolay "tek hata" testleriyle kaçırılır. Bugünkü bütün testler tek hatalı
  gövde kullanıyor ve hepsi yeşilken kusur yaşıyordu. Ölçü **iki hatalı** gövdeyle yapılmalı.
- *Bedel:* 31 satırlık bir Host testi; aynı konteyneri paylaşır, araç bir kez kurulur.

**D6 — Tanınmayan rol `422 identity.invalid_role`.** `IdentityErrors.InvalidRole =
"identity.invalid_role"` eklenir. Bu kod `IdentityProblems`'ın varsayılan koluna düşer (`422`); açık
bir satır gerekmez. İki çağrı yeri (`StaffCommands.cs:75`, `:134`) `field: "role"` ile onu döndürür.
`StaffNotFound` yalnız gerçekten bulunamayan personel için kalır.

- **Panel:** yeni çeviri anahtarı yok. `messageKeyFor` tanınmayan kodu genel mesaja düşürüyor ve
  `0008` AC-10 zaten genel mesajı istiyor. `StaffRowActions.test.tsx:226`'nın sahtesi yeni koda
  güncellenir. Beklentisi aynı kalır.
- *Gerekçe:* bu kartın konusuyla aynı kusur ailesi: gövde hatası "bulunamadı" kılığında. Uç
  ölçeğinde iki satır. Bu sınıf (yanlış kod + yanlış durum) `0030` D6.2'nin `field_setting.not_found`
  satırında görülen kusurun tersi.
- *Bedel:* kod sözleşmesine yeni bir kod. Panel dışında istemci yok.
- **PM kararı (2026-12-01):** bu kartta kalır.
- *(Şart (d).)* **Arayüzden ulaşılabilirlik:** iki ekran da rolü bir `<select>`'ten gönderiyor. Seçenekler
  `STAFF_ROLES`'tan geliyor (`frontend/src/shared/api/types.ts:109`: `manager`, `sales_advisor`,
  `content_editor`); serbest metin yok (`StaffRowActions.tsx:217-227`, `AddStaffForm.tsx:112-113`). Bu
  liste sunucunun `StaffRoleCode` kümesine (`StaffRoleCode.cs:14-18`) eşit. Yani bugünkü arayüz
  tanınmayan rolü **gönderemez**. Kod yalnız elle kurulmuş bir istekle ya da iki listenin ayrışmasıyla
  doğar. İkincisini AC-30 kapatır. Panel kodu yine de karşılar ve genel mesajı gösterir (AC-22, AC-31).

**D7 — Öbür modüller (X1) ayrı kart `0036`.** Marka, model, şube, galeri, sayfa ve SSS uçları bu
kartta değişmez. Bu karttaki `docs/conventions.md` maddesi onları "bilinen istisna" diye adıyla
listeler (D8). `0036`'nın tohumu § Context'teki ikinci tablodur ve sürüm sırası sorusunu taşır.

- *Gerekçe:*
  - Sahip "ayrı **küçük** kart" dedi.
  - Altı ucun düzeltilmesi her modülde doğrulayıcıyı "hedefe bağlı / bağsız" diye bölmeyi gerektiriyor.
    Örnekler `ContentCommands.ValidatePageTextsAsync(page, …)` ve `BranchDraft` + slug tekilliği.
  - Bunun yanında henüz kimsenin cevaplamadığı sürüm sırası sorusu var (§ Context).
  - Araç uçlarında sürüm yok, soru doğmuyor.
- *Bedel:* kural altı uçta bir kart daha tutmayacak ve `conventions.md` bunu açıkça yazacak.
- **PM kararı (2026-12-01):** `0036`. Gövde ↔ sürüm sorusu `0036`'ya gider.

**D8 — Kural `docs/conventions.md` § 5'e yazılır.** Yeni madde (yaklaşık 8 satır):

- Bir yazma ucunda hata sırası şöyledir:
  1. bağlama (`request.invalid_body`);
  2. gövdenin **yalnız kendisine bakarak** verilebilen hatalar;
  3. hedefin varlığı (`404`);
  4. hedefe ya da veritabanına bağlı hatalar (`409`/`422`).
- Aynı istekte iki hata varsa yanıt önce geleni taşır.
- **Bilinen istisnalar** (PM şartı): altı uç adıyla ve § Context'te ölçülen bugünkü sırasıyla yazılır,
  her biri "`0036`'da kapanır" notuyla:
  - `PUT /reference/brands/{id}`: 404 → 409 → 422;
  - `PUT /reference/models/{id}`: 404 → 422 `brandId` → 409 → 422;
  - `POST /reference/brands/{id}/models`: 404 → 422;
  - `PUT /branches/{id}`: 404 → 409 → 409 kapalı → 422;
  - `PUT /gallery`: 404 → 409 → 422;
  - `PUT /content/pages/{id}` ve `PUT /content/faq/{id}`: 404 → 409 → 422.

  Gövde ↔ sürüm sırası `0036`'ya kadar uca özgüdür; alan ayarı gövdeyi öne alır (`0030` D6).

`0030`'un alan ayarı maddesi değişmez; bu kuralın örneğidir.

- *Gerekçe:* R8. Kural `0029` B7'de bir CLARIFY notuydu ve araç uçları onu bu yüzden kaçırdı.
- *Bedel:* yok.

**D9 — Kısa kart sınırı.** Bu kartın sabotaj kataloğu D5 matrisi içindir (≥20 biçim). Mimari kapı
**yazılmaz**. Sırayı yapısal olarak (sözdizim ağacında "okumadan önce" diye) ölçmek, komutların
yapısına bağlı kırılgan bir kapı olur. Matris davranışı ölçüyor ve sabotaj kataloğu onun kör
noktalarını kapatıyor.

- *Bedel:* yeni bir uç eklendiğinde sıra kuralını matrise eklemek yazarın işi. `conventions.md`
  maddesi bunu söyler.

---

## Sahibe sorular

Yok. Sahip kartın kendisine karar verdi (`0034` SS1 (a)). Hangi hatanın önce gösterileceği teknik bir
sıra kuralı ve `0029`'da zaten yazılı. Kapsam (D6, D7) Proje Yöneticisinin kararı.

---

## Bilerek değişecek eski testler

| Test | Bugün beklediği | Sonra |
|---|---|---|
| `frontend/src/features/identity/StaffRowActions.test.tsx:226` (`0008/AC-10`) | sahte `ApiError('identity.staff_not_found', 'role', 404)` → genel mesaj | sahte `ApiError('identity.invalid_role', null, 422, 'role')` → **aynı** genel mesaj. Beklenti değişmez, sahte sunucunun gerçek yanıtına eşitlenir. *AP-08 (PM onayı, 2026-12-01):* `not.toContain('404')` satırı `not.toContain('422')` olur (aynı niyet: durum kodu görünmez). |

**Değişmeyen ama dokunulan alanda duran testler** (her biri tek hatalı gövde kullanıyor, D1 sonrası
aynı sonucu verir):

- `tests/Host.Tests/AracKaydiZinciriTests.cs:215-228` (`0010b/AC-4`) — geçerli gövde, `404`.
- `:242-291` (`0010b/AC-5`, 13 satır) — kodlar ve alanlar aynı. `branchId` ve `vehicleModelId`
  satırları artık aşama 1'den gelir, aynı kodla.
- `tests/VehicleCatalog.Tests/Application/AracDuzenlemeTests.cs:122-148` (`AC-4`, `AC-8`), `:300-355`
  (`AC-9`, `AC-11`, kapalı alan): her biri tek sorun. Kapalı alan testine geçerli değer gidiyor
  (`"1000"`).
- `tests/VehicleCatalog.Tests/Application/ParcaHaritasiTests.cs:270` (`0016a/AC-15`): tam ve geçerli
  harita.
- `tests/Host.Tests/PanelDogrulamaTests.cs:218-226`: var olan araç, tek sorun (`field_not_declared`).
- `tests/VehicleCatalog.Tests/Integration/AracMedyasiTests.cs:109-161` (`0012a/AC-8`, `AC-9`): AC-8
  var olan varlığı iki kez gönderiyor. AC-9 yinelenmeyen liste gönderiyor.
- `tests/VehicleCatalog.Tests/Domain/VehicleTests.cs:143`: agregat, D2 sonrası aynı.
- `frontend/src/features/identity/staffActionState.test.ts:66-70` ("404 de genel yola düşer"):
  gerçekten bulunamayan personel için hâlâ geçerli.

- *(CLARIFY B7)* `tests/VehicleCatalog.Tests/Application/AracKaydiTests.cs:40-50` (`0010a/AC-3`, boş
  şube → `branch_required`) ve `:185-212` (`0010a/AC-7` yıl 1899/2201, `AC-8` eksi km). Her biri tek
  sorunlu; D3 sonrası kod ve alan aynı, yalnız erken aşamadan gelir.

Bu liste şu komutla çıkarıldı (`d22ebb9`):
`grep -rn "vehicle.not_found\|VinImmutable\|vin_immutable\|MediaAssetNotFound\|DuplicateMediaAsset\|FieldClosed\|FieldNotDeclared\|staff_not_found\|implausible_model_year\|ImplausibleModelYear\|negative_mileage\|NegativeMileage\|branch_required\|BranchRequired\|reference_not_found\|ReferenceNotFound" tests frontend/src frontend/e2e`.
Kelime eklendikten sonra çıkan yeni eşleşmeler tek sorunlu gövde kullanıyor; listede ayrıca adı geçen iki
`AracKaydiTests` aralığı dışında sonuç değişmez. e2e'de eşleşme yok.

---

## Acceptance Criteria

**Araç düzenleme (D1, D2)**

- **AC-1.** § Context tablosunun 2–9. satırları: var olmayan araç kimliği ve tek bellek içi sorunlu
  gövde. Her satır tablodaki `422`'yi, `errorCode`'u ve `field`'ı döner; `404` dönmez.
- **AC-2.** Satır 13–18: var olmayan araç ve **iki** sorun (biri bellek içi, öbürü hedefe ya da
  veritabanına bağlı). Yanıt bellek içi sorunun `422`'sidir.
- **AC-3.** Satır 21–26: var olan araç, aynı iki sorun. Yanıt bellek içi sorunun `422`'sidir;
  `vin_immutable`, `reference_not_found` ya da `branch_not_found` dönmez. Satır 23 tohumun ikinci
  cümlesidir.
- **AC-4.** *Var eşi.* Satır 1: geçerli gövde ve var olmayan araç `404 vehicle.not_found`
  `field=vehicleId` döner (C5).
- **AC-5.** *Var eşi, `404` hâlâ veritabanından önce.* Var olmayan araç ve **yalnız** veritabanına
  bağlı bir sorun `404 vehicle.not_found` döner. Dört satır: bilinmeyen model, bilinmeyen kasa tipi,
  bilinmeyen şube, şase değişik.
- **AC-6.** Kapalı alan + bozuk değer (`damage_record_amount` Kapalı, değer `"abc"`) `422
  vehicle.invalid_field_value` döner. Kapalı alan + geçerli değer bugünkü gibi `422
  vehicle.field_closed` döner (var eşi). *AP-08 (PM onayı, 2026-12-01, QA 2 yeniden denetimi):* var olan araç + kapalı tramer (geçerli değer) +
  bilinmeyen model `422 vehicle.reference_not_found` `vehicleModelId`; aynısı bilinmeyen şubeyle `422
  vehicle.branch_not_found` `branchId` döner: kapalılık aşama 3'ün sonundadır (BULGU-3).
- **AC-7.** İki opsiyonel girdi: birincisi geçerli, ikincisi bozuk (`"1000\u0085"`). Var olmayan
  araçta yanıt `422 text.invalid_characters` `field=damage_record_amount`'tur. Bu, yalnız ilk girdiye
  bakan bir bellek içi geçişi yakalar.
- **AC-8.** *(R5)* Satır 2–9'un her biri için isteğin `TraceId`'siyle süzülen komut sayısı
  `vehicle_catalog`, `vehicle_reference`, `dealership` ve `media` şemalarında **0**'dır. *Var eşi:*
  satır 1'in `vehicle_catalog` sayısı ≥ 1'dir. Sayaç boş değil; aracın okunması sayılıyor.
  *(CLARIFY B6)* Her ölçüm sırasında **aynı anda** başka `TraceId`'li bir istek koşar. Bu istek bir
  araç listesi okuması (`GET /api/admin/vehicles`) ve veritabanına gider. Ölçülen isteğe `Task.WhenAll`
  ile, bir `Barrier`'dan sonra eşlenir (`paralel-test-bariyer`). Bu bilerek kurulmuş gürültüdür:
  `TraceId` süzgeci onu dışarıda tutar, zaman penceresi ise sayar.
- **AC-9.** Satır 19–20: var olan araçta tek sorunlu her gövde bugünkü kodunu döner. Bu, satır 2–11'in
  her biri için tam `status`, `errorCode` ve `field`'dır. Geçerli gövde `204` döner.
- **AC-10.** Reddedilen her AC-2/AC-3 isteğinden sonra aracın kilometresi, şasesi ve opsiyonel
  değerleri değişmemiştir (C4). Ölçü: ayrıntı ucundan yeniden okuma.

**Araç kaydı (D3)**

- **AC-11.** Satır 30–31: bilinmeyen model + yıl 1800 `422 vehicle.implausible_model_year` döner.
  Bilinmeyen şube + km −1 `422 vehicle.negative_mileage` döner.
- **AC-12.** Bellek içi sorunla reddedilen kayıt isteğinde (yıl 1800, şube boş, model boş) AC-8'in
  sayacı *(CLARIFY B8)* `vehicle_catalog`, `vehicle_reference`, `dealership` ve `media`'da 0'dır.
  *Var eşi:* geçerli kayıt her üç araç şemasında ≥ 1'dir (`vehicle_catalog`, `vehicle_reference`,
  `dealership`).
- **AC-13.** *Var eşi.* Yalnız bilinmeyen model `422 vehicle.reference_not_found` döner, yalnız
  bilinmeyen şube `422 vehicle.branch_not_found` döner (bugünkü kodlar).

**Araç medyası (D4)**

- **AC-14.** Satır 27: var olmayan araç ve yinelenen kimlik `422 vehicle.duplicate_media_asset`
  döner. *(CLARIFY B2)* AC-8'in sayacı `vehicle_catalog`'da ve `media`'da 0'dır.
- **AC-15.** Satır 28: var olan araç ve iki kez yinelenen var olmayan varlık `422
  vehicle.duplicate_media_asset` döner, `media_asset_not_found` değil. *(CLARIFY B2)* Sayaç
  `vehicle_catalog`'da ve `media`'da 0'dır.
- **AC-16.** *Var eşi.* Var olmayan araç ve tekil, var olmayan varlık `404 vehicle.not_found` döner.
  Var olan araç ve tekil, var olmayan varlık `422 vehicle.media_asset_not_found` döner. *(CLARIFY B2)*
  Bu istekte sayaç `media` > 0 okur; varlık araması `media` şemasına gidiyor. Bu AC-14/15'teki
  sıfırların var eşidir. Boş liste ve var olmayan araç `404` döner.

**Tek kaynak (D2)**

- **AC-17.** `Vehicle.ValidateCoreValues` ve `Vehicle.HasDuplicateMedia` birim testleri: sınırlar
  1900 ve 2200 dâhil, km 0 geçerli, −1 geçersiz. `ChangeCoreDetails`, `Create` ve
  `ReplaceMediaAssets` bu yöntemleri çağırır ve kendi denetimleri yeşil kalır (`VehicleTests.cs`
  değişmez).
- **AC-18.** *(CLARIFY B5, iki parça.)* Kural yalnız `Vehicle`'da yaşar.
  - (i) `UpdateVehicleCommand.cs` ve `CreateVehicleCommand.cs`'te `ModelYear` ya da `MileageKilometers`
    (ya da `request.` üzerinden onların değeri) üzerinde **hiçbir karşılaştırma** yoktur: `<`, `<=`,
    `>`, `>=`, `is <`, `is >`, `or` desenleri ve `Math.Clamp`/`Math.Max`/`Math.Min`. Ölçü bir
    Architecture testidir. Roslyn sözdizim ağacında `BinaryExpression` ve `RelationalPattern` düğümleri
    taranır; operandlardan birinde bu iki ad varsa kırmızı. `is null` denetimi (C25'in "eksik alan"ı)
    karşılaştırma değildir ve serbesttir. *Var eşi:* aynı tarayıcı `Vehicle.cs`'te ≥ 1 karşılaştırma
    bulur.
  - (ii) İki komut dosyasının her birinde `Vehicle.ValidateCoreValues(` çağrısı vardır (sözdizim
    ağacında `InvocationExpression`). *AP-08 (PM onayı, 2026-12-01, QA 2 yeniden denetimi):* `UpdateVehicleMediaCommand.cs`'te de
    `Vehicle.HasDuplicateMedia(` çağrısı vardır (BULGU-2).

**Rol (D6)**

- **AC-19.** `POST /api/admin/staff/{var-olan}/role {role:"uzayli"}` `422 identity.invalid_role`
  `field=role` döner. Var olmayan personelle de aynı yanıt gelir (bellek içi önce).
- **AC-20.** `POST /api/admin/staff` tanınmayan rolle `422 identity.invalid_role` `field=role`
  döner. *(CLARIFY B4)* Tanınmayan rol + var olmayan şube (`branchId` = yeni bir kimlik) birlikte de
  `422 identity.invalid_role` döner, `identity.branch_not_found` değil (R9).
- **AC-21.** *Var eşi.* Var olmayan personel ve geçerli rol (`content_editor`) `404
  identity.staff_not_found` döner. Var olan bir satış danışmanı (son Yönetici değil) ve geçerli rol bugünkü gibi `204` döner.
- **AC-22.** Panel: rol değiştirmede `422 identity.invalid_role` genel hata mesajını gösterir ve kod
  ekranda görünmez (`0008` AC-10). Personel eklemede mesaj anahtarı `staff.add.error.generic`'tir (`messageKeyFor` kataloğu dışındaki kodu genele düşürür). *AP-08 (PM onayı, 2026-12-01):* formda `role` alanının hata yeri yok ve bu hata bugün hiçbir yerde basılmıyordu; artık `add-staff-error` kutusunda basılır (C3 istisnası). Aynı kural dil, şube ve bilinmeyen alan için de geçerlidir; yeri olan alanın (ör. `displayName`) hatası alanında kalır. Vitest ile ölçülür.

**Belge (D8)**

- **AC-23.** `docs/conventions.md` § 5'te sıra maddesi var. Madde dört adımı ve "iki hatada önce gelen"
  kuralını taşır. D8'in yedi rotasını (altı uç ailesi) bugünkü ölçülen sırası ve "`0036`'da kapanır" notuyla adıyla
  listeler. Ölçü: maddedeki her rota § Context'in ikinci tablosunda var ve sıraları aynı.

**Yansıtma yok (şart (a))**

- **AC-24.** Ayırt edici işaret değerleri `422` gövdesinde **bulunmaz**. *(CLARIFY B8)* Aşağıdaki ölçülen
  isteklerin gövdesi yalnız `type`, `status`, `errorCode`, `field` ve (dil başına alanda) `locale` taşır.
  Bu cümle yalnız bu isteklere aittir. Başka kodlar başka yapısal parametre taşır:
  `media_asset_not_found` → `mediaAssetId`, `incomplete` → `parts`. Ölçülen istekler ve işaretler:
  - düzenleme, var olmayan araç: tramer `"735291046\u0085"` (işaret `735291046`; *AP-08 (PM onayı, 2026-12-01):* kısa işaret
    onaltılık TraceId/SpanId içinde rastlantıyla geçebiliyordu);
  - aynısı renk `"ISARET0035RENK\u0000"` ile;
  - ilan başlığı `"ISARET0035BASLIK\u0001"` ile;
  - var olan araçta şase `"ISARET0035SASE01"` (`vin_immutable`);
  - kayıtta yıl 1800 ve şase `"ISARET0035KAYIT1"`;
  - rol `"isaret0035rol"`.

  Hiçbirinin gövdesinde işaret yoktur.
- **AC-25.** Aynı isteklerin günlük kayıtlarında (`GizlilikYakalayicisi`, isteğin `TraceId`'siyle
  süzülür; ileti, şablon değerleri ve kapsamlar dahil) işaret **bulunmaz**. *Var eşi:* her istek için
  süzülen kayıt sayısı ≥ 1'dir; yakalayıcı o isteği gerçekten görüyor. İkinci var eşi: işaret istek
  gövdesinde gerçekten gönderildi; düzenek gönderilen baytları ölçer. *AP-08 (PM onayı, 2026-12-01):* arama öncesi 16–32
  haneli onaltılık koşular boşaltılır; maskelenmemiş bir kontrol satırındaki işaret yine bulunur.

**Sayacın var eşi (şart (b))**

- **AC-26.** AC-8 ile **aynı düzenekte** (aynı yakalayıcı, aynı `TraceId` süzgeci, aynı şema kümesi)
  veritabanına bağlı bir red sayılır ve sonuç > 0'dır. İki red sayılır:
  - var olan araç + şase değişik → `vin_immutable`; `vehicle_catalog` > 0 (aracın okunması);
  - var olan araç + bilinmeyen model → `reference_not_found`; `vehicle_reference` > 0;
  - *(CLARIFY B1)* var olan araç + var olmayan şube (yeni bir kimlik) → `branch_not_found`;
    `dealership` > 0.

  AC-8'in sıfırları ancak bu iki satır aynı koşuda > 0 iken kabul edilir. Test ikisini aynı `[Fact]`
  içinde sırayla ölçer.

**Belirlenimli tek hata (şart (c), R9)**

- **AC-27.** İki bellek içi hata matrisi (var olmayan araç kimliğiyle; her satırda tam `errorCode` ve
  `field`). Her satırda dönen hata R9 sırasında önce gelendir:
  *(CLARIFY B3)* R9'un düzenleme listesindeki **her ardışık çift** (11 satır):
  1. renk NUL + kasa tipi boş → `text.invalid_characters` `color`;
  2. kasa tipi boş + fiyat −1 → `vehicle.core_field_missing` `bodyType`;
  3. fiyat −1 + başlık NUL → `vehicle.invalid_price` `price`;
  4. başlık NUL + açıklama NUL → `text.invalid_characters` `listingTitle`;
  5. açıklama NUL + km eksik → `text.invalid_characters` `listingDescription`;
  6. km eksik + yıl eksik → `vehicle.core_field_missing` `mileageKilometers`;
  7. **yıl eksik + km −1 → `vehicle.core_field_missing` `modelYear`.** En riskli halka: erken
     doğrulayıcıya `request.ModelYear ?? 0` geçirilirse `negative_mileage` döner;
  8. km −1 + yıl 1800 → `vehicle.negative_mileage` `mileageKilometers`;
  9. yıl 1800 + şube boş → `vehicle.implausible_model_year` `modelYear`;
  10. şube boş + model boş → `vehicle.branch_required` `branchId`;
  11. model boş + opsiyonel NEL → `vehicle.reference_not_found` `vehicleModelId`.

  Girdi içi iki satır (R9'un "defter → biçim → ayrıştırma → metin kuralı" sırası):
  - tramer `partMap` taşır **ve** `value: "1000\u0085"` → `vehicle.invalid_field_value`
    `damage_record_amount` (biçim, metin kuralından önce);
  - tramer `"abc\u0085"` → `vehicle.invalid_field_value` (ayrıştırma, metin kuralından önce).

  Girdiler arası:
  - iki opsiyonel girdi, ikisi de bozuk (sırayla `paint_change_map` `partMap: null`, tramer `"abc"`) →
    `vehicle.invalid_field_value` `paint_change_map`;
  - aynı iki girdi ters sırada → `vehicle.invalid_field_value` `damage_record_amount`.
- **AC-28.** *(CLARIFY B3)* Kayıtta R9 listesinin **her ardışık çifti** (7 satır):
  1. şase NUL + renk NUL → `text.invalid_characters` `vin`;
  2. renk NUL + kasa tipi boş → `text.invalid_characters` `color`;
  3. kasa tipi boş + fiyat −1 → `vehicle.core_field_missing` `bodyType`;
  4. **fiyat −1 + km −1 → `vehicle.invalid_price` `price`.** En riskli halka: yıl/km doğrulayıcısı
     fiyattan önceye konursa `negative_mileage` döner;
  5. km −1 + yıl 1800 → `vehicle.negative_mileage`;
  6. yıl 1800 + şube boş → `vehicle.implausible_model_year`;
  7. şube boş + model boş → `vehicle.branch_required`.

  Aynı gövde iki kez gönderildiğinde aynı yanıt döner (belirlenimli).

**Rolün panelde görünümü (şart (d))**

- **AC-29.** Vitest: rol değiştirme penceresinde ve personel ekleme formunda rol denetimi bir
  `<select>`'tir ve seçenekleri **tam olarak** `STAFF_ROLES`'tur (sayı ve değerler); serbest metin
  alanı yok.
- **AC-30.** Mimari test: `frontend/src/shared/api/types.ts`'teki `STAFF_ROLES` dizisi ile
  `StaffRoleCode`'un anahtar kümesi eşittir. Ayrışma kırmızı verir. *Var eşi:* test iki listeyi de boş
  olmayan küme olarak okur; okunamazsa kırmızıdır, yeşil değil.
- **AC-31.** Vitest: `changeStaffRole` `ApiError('identity.invalid_role', null, 422, 'role')` ile reddedilince
  ekran `staff.role.error.generic`'in metnini gösterir ve `identity.` metni görünmez. `addStaff` aynı
  hatayla reddedilince mesaj anahtarı `staff.add.error.generic`'tir. Çeviri anahtarı eklenmez; T6
  "yok" kalır. *AP-08 (PM onayı, 2026-12-01):* `ApiError`'ın imzası `(errorCode, traceId, status, field)`'tır; önceki
  `ApiError(kod, 'role', 422)` yazımı `role`'ü `traceId`'ye koyuyordu (alan `null`).

### Sabotaj kataloğu (D5 matrisi + AC-8 sayacı)

Her biçim proje dışı bir klasörde ya da geçici bir commit'te uygulanır. Ardından matris ve sayaç
koşturulur ve **kırmızı** beklenir. Uygulandığı `git diff` ile doğrulanır (`negatif-kanit-sabotaj`
dersi). Var eşleri (AC-4, AC-5, AC-6b, AC-13, AC-16, AC-21) her sabotajda yeşil kalmalı. Kalmıyorsa
sabotaj yanlış yeri bozmuştur.

| # | Sabotaj | Kırmızıya döndürmesi gereken |
|---|---|---|
| S1 | `ValidateCoreValues` çağrısı aşama 3'e taşınır | AC-1 (satır 8, 9), AC-2 (14, 16), AC-3 (22, 24) |
| S2 | Yalnız km denetimi geri taşınır, yıl kalır | AC-1 satır 9 |
| S3 | `ValidateIds` çağrısı silinir (boş kimlik yalnız eski yerde) | AC-1 (6, 7), AC-2 (17), AC-3 (25) |
| S4 | Yalnız boş model denetimi geri taşınır | AC-1 satır 7, AC-8 (vehicle_reference > 0) |
| S5 | Opsiyonel bellek içi geçiş araç okumasından sonraya taşınır | AC-1 (2–5), AC-2 (15, 18), AC-3 (23, 26), AC-7 |
| S6 | Bellek içi geçiş yalnız ilk girdiye bakar (`break`) | AC-7 |
| S7 | Metin kuralı ikinci geçişe kalır | AC-1 satır 2, AC-3 satır 23 |
| S8 | Harita biçimi ikinci geçişe kalır | AC-1 satır 5 |
| S9 | Kapalılık denetimi birinci geçişe alınır (alan ayarı okumadan önce) | AC-6 (bozuk değer `field_closed` alır), AC-8 |
| S10 | Şase karşılaştırması aşama 1'e çekilir (araç okunmadan, boş saklananla) | AC-4 / AC-5 (şase satırı `422` alır) |
| S11 | Referans denetimi aşama 1'e çekilir | AC-5 (bilinmeyen model `422` alır), AC-8 |
| S12 | Uçta "önce var mı" sorgusu eklenir (`FindAsync` → `404`) | AC-1, AC-2 (*AP-08 (PM onayı, 2026-12-01):* AC-3 var olan araçla ölçer; ön sorgu onu geçirir, kırmızıya dönemez) |
| S13 | Bellek içi sonuçlar hesaplanır ama araç okunduktan sonra döndürülür | AC-1, AC-8 |
| S14 | Kayıtta `ValidateCoreValues` referanslardan sonra | AC-11, AC-12 |
| S15 | Kayıtta `ValidateIds` şubeden sonra | AC-12 (`dealership` > 0) |
| S16 | Medyada yinelenen denetim araç okumasından sonra | AC-14 |
| S17 | Medyada yinelenen denetim varlık aramasından sonra | AC-15 |
| S18 | `HasDuplicateMedia` `Distinct` yerine ilk iki elemanı karşılaştırır | AC-15 (yinelenen 2. ve 3. sırada olan satır) |
| S19 | Rol: `InvalidRole` yerine `StaffNotFound` geri konur | AC-19, AC-20 |
| S20 | Rol: `IdentityProblems`'a `InvalidRole => 404` satırı eklenir | AC-19 |
| S21 | Rol: yalnız `ChangeRoleAsync` düzeltilir, `AddAsync` eski kalır | AC-20 |
| S22 | Rol denetimi `InvariantGuard`'ın içine, personel okumasından sonraya taşınır | AC-19 (var olmayan personel) |
| S23 | Sayaç süzgeci `TraceId` yerine zaman penceresiyle sayar | AC-8 (*CLARIFY B6:* ölçümle eşzamanlı, bariyerli gürültü isteği `vehicle_catalog`'u okuyor, pencere onu sayar → sıfırlar her koşuda > 0) |
| S24 | Sayaç `vehicle_catalog`'u saymaz | AC-8 var eşi (satır 1 = 0), AC-26 |
| S25 | Sayaç hiçbir komutu saymaz (yakalayıcı bağlanmaz) | AC-26 (iki satır 0) |
| S26 | Hata gövdesine `["value"] = girdi` parametresi eklenir | AC-24 |
| S27 | `SmtpNotificationTransport` benzeri istisna günlüğü: komut reddi `LogWarning("{Value}", girdi)` ile yazar | AC-25 |
| S28 | Günlük yakalayıcısı `TraceId`'yi süzer ama hiç kayıt almaz | AC-25 var eşi. *CLARIFY B6:* belirlenimli: var eşi istek başına ≥ 1 kayıt istiyor, kayıt almayan yakalayıcı her koşuda 0 verir. Zamana ya da eşzamanlılığa bağlı değil |
| S29 | R9'da km ile yıl yer değiştirir (`ValidateCoreValues` önce yılı denetler) | AC-27, AC-28 |
| S30 | Opsiyonel geçiş girdileri `FieldKey`'e göre sıralayarak dolaşır | AC-27 (ters sıralı satır) |
| S31 | Boş şube ile boş model denetimi yer değiştirir | AC-27 |
| S32 | `STAFF_ROLES`'a `'owner'` eklenir | AC-30 |
| S33 | Rol penceresinde `<select>` yerine `<input>` | AC-29 |
| S34 | *(B4)* Personel eklemede rol denetimi şube sorgusundan sonraya taşınır | AC-20 (rol + şube satırı `branch_not_found` alır) |
| S35 | *(B5)* Kural komuta sabit adla kopyalanır (`const int EnKucukYil = 1900; if (yil < EnKucukYil)`) | AC-18 (i) |
| S36 | *(B1)* Sayaç yalnız `vehicle_catalog.` önekini tanır, öbürlerini atlar | AC-26 (`vehicle_reference` ve `dealership` satırları 0), sınıflanamayan satır kuralı |
| S37 | *(B2)* Medya sırası: yinelenen denetim varlık aramasından sonraya | AC-15 (`media` > 0) |
| Q1 | *AP-08 (PM onayı, 2026-12-01, QA 2 yeniden denetimi):* düzenleme komutunun başında ham ADO komutu (`GetDbConnection().CreateCommand()`, `select count(*) from vehicle_catalog.vehicles`) | AC-8 (sürücü katmanı > 0) |
| Q3 | Medyada yinelenen kuralı `GroupBy` kopyasıyla | AC-18 (ii) (`HasDuplicateMedia` çağrısı yok) |
| Q4a–c | Komutta yıl/km kuralı LINQ lambdasıyla, `out` argümanıyla, `Math.Sign(km) == -1` ile | AC-18 (i) |
| Q5 | Kapalılık denetimi referanslardan önceye | AC-6c, AC-6d |
| Q6 | *AP-08 (PM onayı, 2026-12-01):* sürücü günlüğünde kurma kapalı (yazıcı kurulu ölçümü bulamaz) | AC-8, AC-12, AC-14–16 (sürücü katmanı var eşleri 0) |
| Q7 | *AP-08 (PM onayı, 2026-12-01, QA 2 N1):* komutta yıl kuralı `ref` argümanı üzerinden | AC-18 (i) |
| Q8 | *AP-08 (PM onayı, 2026-12-01, QA 2 N2):* komutta yıl kuralı yöntem grubuyla (`.Any(EskiYil)`) | AC-18 (i) |
| Q9 | *AP-08 (PM onayı, 2026-12-01, QA 2 N3):* tarayıcıda `== null` muafiyeti kaldırılır | AC-18 kataloğunun iki `null` temiz eşi |

### Ölçülemeyen (bilerek)

- Opsiyonel alan defteri bugün iki alan taşıyor (tutar, harita). Yerelleştirilmiş metin tipli bir alan
  yok; o dalın (`UpdateVehicleCommand.cs:381-393`) sırası matriste ölçülemez. Dal aynı geçişte
  kalır; birim testi `Resolve`'u doğrudan çağırır.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi.
      Sabotaj kataloğu komutuyla ve sonucuyla yazıldı. — 31/31; kriter → test tablosu #168 gövdesinde. Sabotaj kataloğu 51/51 (spec'in 37'si, S35a/b/c, S38/S39, Q1/Q3/Q4a–c/Q5, Q6, Q7–Q9), son koşu `d7597b8`.
- [x] <!-- DoD:T2 --> Görsel kanıt **yok**: arayüz değişmiyor (C3). *AP-08 (PM onayı, 2026-12-01):* personel ekleme formunun hata kutusu istisnası (AC-22) vitest ile ölçülür. — `docs/evidence/` değişmedi; AC-22 vitest ile (`AddStaffForm.test.tsx`). İlk paket ham ±0 B, AdminApp +29 B gzip.
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`); D5 matrisi dahil. — Host 1109, VehicleCatalog 598, Identity 211 ve öbür takımlar yeşil; D5 sayacı EF ve sürücü katmanında, sürücü günlüğü yalnız kurulu ölçümde saklar (takım sonu: kurulu iz 0, saklanan kayıt 0, en yüksek eşzamanlı kayıt 48 — eşzamanlı sayı üst sınırdır, `Dispose` yarışı).
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok. — Architecture 321/321 (AC-18 `KomutKarsilastirmaKurali`, AC-30 `RolListesiEsitligi`); kapanış commit'inde yeniden koşuldu.
- [x] <!-- DoD:T5 --> Yeni migration **yok**. — yok.
- [x] <!-- DoD:T6 --> Çeviri anahtarı **yok** (D6: genel mesaj; AC-31). — yok; `identity.invalid_role` genel mesajla gösterilir.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok**. — yok.
- [x] <!-- DoD:T8 --> Mimari karar **yok**; `docs/conventions.md` § 5 D8 ile güncellendi. — `docs/conventions.md` § 5 yazma ucunda hata sırası; altı uç `0036`'ya bilinen istisna. Kapanışta `docs/testing.md` kırılgan tablosuna 0022/AC-22 eklendi, Talepler AC-43 ölçüsü güncellendi.
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). — son head `d7597b8`: CI 46728445108 + Performans 46728445498, deneme 1/2/3 altısı yeşil; tek yapıt backend-test-results. `dfb0cd4`'te deneme 2 ilgisiz 0022/AC-22 kırmızısı (hero font değişimi, ürün kartı açıldı).
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2 üç tur: @dfb0cd4 BULGU-1…4 gerçek + BULGU-5 önceden var (`0036`); @2eb5eaf N1–N3 düzeltildi, N4 Bedel'e; @d7597b8 kısa kontrol temiz (N2 nitelikli yöntem grubu sınırı Bedel'e).
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. — karşılanmayan kriter yok; bilinen sınırlar D2 Bedel'inde. Gözlemler (ayrı kart): `VehicleFormPage` kutu kalıbı, `Vehicle.ChangeMileage`'ın ikinci `km < 0` kopyası.
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-12-01, `3d2e993`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı; ardından `tests/Architecture.Tests`in tamamı koşturuldu. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 3d2e993^:specs/0035-arac-guncelleme-hata-sirasi.md` → var; #167 → `903731e`. |
| **Kriter sayısı: önce → bugün** | 23 → 31 | Spec PR'ında 23 → PM şartları (a)–(d) ile 31 (AC-24–31); CLARIFY B1–B8 ve QA 2 BULGU-3 (AC-6c/d) mevcut kriterlerin satırlarını genişletti, sayı değişmedi. |
| **Spec revizyon sayısı** | 4 | CLARIFY (QA 1, B1–B8) + uygulamada üç AP-08 turu: PM plan cevapları (C3/T2 istisnası, D1 olgu düzeltmesi, D5 sayaç, işaret) · QA 2 ilk tur (D5 sürücü katmanı, AC-18 (ii) medya, AC-6c/d, D2 lambda/out/==) · QA 2 ikinci tur (kurulu ölçüm, N1–N4, "liste bitmez" kuralı). |
| **Düzeltme turu sayısı** | 2 | QA 2 ilk tur (BULGU-1…4) + ikinci tur (N1–N3 ve sürücü günlüğü kuyruğu). Son kısa kontrol temiz. |
| **Dış bulgu (gerçek/gürültü)** | 7 / 0 | İlk tur 4 (sayaç ham ADO'yu görmüyordu; medya kuralı varlık ölçüsü dışında; kapalı alan + bilinmeyen referans satırları; tarayıcı lambda/out/== körlüğü); ikinci tur 3 (ref, yöntem grubu, `== null` yanlış kırmızısı). N4 ve nitelikli yöntem grubu kabul edilen sınır (Bedel); BULGU-5 önceden var, `0036`. |
| **Uygulama içi bulgu** | 7 | AddStaffForm'da yeri olmayan alanın hatası hiç görünmüyordu (B seçeneği) · D1 olgu yanlışı (boş model kimliği bugün de DB'ye sorulur) · S12 AC-3'ü kırmızıya çeviremez (spec düzeltildi) · ad tabanlı taint üye adına vuruyordu (`vin.Error.Code`) · genel Npgsql günlüğü kuyruğu sınırsız büyüyordu · 0022/AC-22 hero font değişimi kırılganlığı (ürün kartı) · `Vehicle.ChangeMileage` ikinci km kopyası ve `VehicleFormPage` kutu kalıbı (gözlem). |
| **Regresyon sayısı** | 0 | Bilerek değişen tek test `StaffRowActions.test.tsx:226` (404 → 422); ilk paket ±0. |
| **Kaçan hata** | **izleniyor** | Merge 2026-12-01 (`3d2e993`). |

**Bu spec'ten çıkarılan ders:**

1. **Sayaç kategori dışını görmez.** EF'in günlük kategorisini sayan ölçü, aynı bağlantıdan geçen ham ADO
   komutunu 0 saydı (BULGU-1). "Veritabanına gidilmedi" ölçüsü en alttaki katmanda (sürücü) sayılır ve
   her sıfırın bir "var" eşi olur.
2. **Ortak test altyapısında sınırsız birikim yok.** Bütün takımda açık genel bir günlük yazıcısı, yalnız
   birkaç testin okuduğu kayıtları süreç boyunca biriktirdi. Yazıcı yalnız kurulu ölçümün kaydını saklar,
   ölçüm bitince boşaltır; takım sonu raporu bunu sayıyla kanıtlar (`0032` kilitlenme dersinin eşi).
3. **Sayılan liste bitmez — bir genişletme turundan sonra dur.** AC-18 tarayıcısı iki turda lambda, out,
   ref, yöntem grubu ve `==` öğrendi; her tur yeni bir biçim çıkardı. Kural: ikinci turdan sonra kaçan
   biçim Bedel'e yazılır, yalnız yanlış kırmızı düzeltilir.
4. **Sıra kusuru tek hatalı testte görünmez.** Mevcut testler hep tek sorun taşıyan istekle ölçüyordu;
   kusur ancak iki sorunun birlikte geldiği matris satırında ve ardışık çiftlerde (R9) göründü.
