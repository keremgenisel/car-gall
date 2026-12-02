# 0036 — Yönetim yazma uçlarında hata sırası: gövde, bulunamadı, sürüm, hedef

| | |
|---|---|
| **Durum** | Tamamlandı (2026-12-02) — kararlar ve kriterler #170 → `004b9be`, uygulama #174 → `19ce47c` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `VehicleReference` (marka ve model komutları) · `Dealership` (şube ve galeri komutları; `Gallery` agregatının profil doğrulayıcısı dışa açılır) · `Content` (sayfa, SSS, yayın, ana sayfa metinleri) · `Host.Tests` (yeni matris; `SemaSayaci` şema listesi) · `Architecture.Tests` (tek kaynak taraması, sabit dosya listesi) · `docs/conventions.md` § 5 |
| **Bağımlı spec'ler** | `0035` (D1, D5, D8; AC-8, AC-18, AC-26; `SemaSayaci`, `NpgsqlGunlugu`), `0029` (B7/P4), `0030` (D6), `0020` (D17, D21), `0017` (D31, AC-12, AC-30, AC-33), `0021` (AC-20), `0022` (AC-25), `0024` (D4), `0025` (AC-27–29), `0027` (AC-28) |
| **Karar bekliyor** | yok — D1–D10 ve U13 (D10 eki) Proje Yöneticisi kararı (2026-12-02). Sahibe soru yok. |

> **Kaynak:** Proje Yöneticisi kararı (2026-12-01). `0035` altı modül ucunu `docs/conventions.md`
> § 5'te "bilinen istisna, `0036`'da kapanır" diye bıraktı (`0035` D7). Görev üç maddeydi: (1) o uçlara
> aynı sıra kuralı, (2) gövde ↔ sürüm (`409 concurrency.lost`) sırası, (3) `0035` QA 2 BULGU-5 (yanıt
> gövdesinde istemci anahtarı; renk ↔ başlık sırası).
>
> **Bölünme (Proje Yöneticisi kararı, 2026-12-01):** ölçüm (3)'ün bir **sözleşme kırığı** da taşıdığını
> gösterdi (§ Context, "Ölçülen ama bu kartın olmayan"). Kart bölündü: **`0036` = sıra (madde 1 + 2)**,
> **`0037` = hata gövdesi temizliği (madde 3)**. `0037` bu kart CLARIFY'a girince yazılır. Sıra:
> `0036` → `0037` → useRetryFocus → hero font CLS → bakım.
>
> **PM şartları (bölünme kararında):**
> - On iki ucun hepsine tek kural: gövde (bellek içi) → `404` → sürüm `409` → hedefe bağlı (D1).
> - Hedefe bağlı hataların sınıfı açıkça yazılır. Yayındaki dilde zorunlu alan (P08), sayfa/SSS
>   yayınla/geri çek ve `/home`'da `409` ↔ dil sırası yazılır. Model `brand_immutable` için gövde mi
>   hedefe bağlı mı kararı gerekçesiyle verilir (D2).
> - `0035` matrisi, R9 çiftleri ve sayacı yeniden kullanılır (D5, D6). AC-18 taraması yalnız sabit bir
>   dosya listesine genişler; "sayılan liste bitmez" kuralı baştan uygulanır (D7).
> - `0035` matrisinin 04. satırı (`field` = `yok_alan` yansıtması) bu kartta **değişmez**; `0037`'de
>   değişir ve orada "Bilerek değişecek eski testler"e yazılır (AC-21).
>
> **Onay (Proje Yöneticisi kararı, 2026-12-02):** D1–D10 onaylandı. Sürümün hedefe bağlı kuralların
> önünde olması, `brand_immutable`'ın hedefe bağlı sayılması ve D4'ün iki geçişli `Parse`'ı yazıldığı gibi
> kabul. Dört şart:
> - (a) C4 iddia değil ölçü: on iki ucun panel formu ve `422`/`409`/`404` eşlemesi dosya:satırla; P08
>   sorusu (panel yayındaki dilde zorunlu alanı istemcide gösteriyor mu) → C4 tablosu, O1–O3, AC-27.
> - (b) D5 yardımcıları: `AracYazmaSirasiTests.cs` değişmez; neyin çağrıldığı, neyin kopyalandığı → D5 Bedel'i.
> - (c) D4'ün ikinci geçişinin hata ürettiği satır, sabotajı ve var eşi → AC-26, S10b, S28.
> - (d) X3'ün iddiası ölçüldü mü okundu mu → X3 (koddan okundu, dosya:satır). Okuma bir sapma buldu:
>   sayfa silmede sistem sayfası denetimi sürümden önce → **U13** (D10 eki, AC-28, S29), PM onayı
>   2026-12-02: kural istisnasız. O1–O3 gözlem olarak kabul: O2 → `0037`, O1 ve O3 → PM'in açacağı panel formları kartı.
>
> **CLARIFY (QA 1 @`0b1275b`, 0/5/6; Proje Yöneticisi kararı 2026-12-02, hepsi uygulanır):**
> - B1: D2'de U4/U5 aşama 4'ü ikinci geçişle; AC-26 (iii) kapalı şube satırı.
> - B2: S10b/S10c ayrıldı; "var eşleri yeşil kalır" kuralının istisnaları önsözde.
> - B3: AC-20/D7'nin tek genişletme turu: bütün dosya, nitelikli çağrı, aynı adlı yöntem yok, dize taraması,
>   Q1–Q4.
> - B4: AC-13 sıfırı kimlik dışı bütün sınıflanan şemalarda; `Onek()` `Semalar`'dan kurulur (S30).
> - B5: SSS oluşturma kapsamda (**U14**); X4 ve D3 düzeltildi; AC-13 satırı, S31.
> - B6–B11: "on iki" kalıntıları, AC-22 yolları, D4'te tek `now`, S3/S22 metni, satır kaymaları, S9b.
>
> **Ölçüm:** `3d2e993` (main) üzerinde geçici bir Host.Tests sondası (`WebApplicationFactory`,
> PostgreSQL 17 konteyneri, oturum açmış Yönetici, `BaglamaOrtami`). Kurulum istekleri dışında 75 istek ölçüldü. Sonda commit
> edilmedi; sonuç tablosu § Context'te.

---

## Intent

Galeri yöneticisi ve içerik editörü panelde bir marka, model, şube, galeri profili, sayfa, SSS ya da
ana sayfa metni kaydederken formda bir hata yaparsa sistem ona önce o hatayı söylemeli. Bugün bu
ekranlarda önce başka şeyler söyleniyor. Kayıt bu arada silinmişse "bulunamadı" görülüyor. Başka biri
aynı kaydı önce kaydettiyse "başkası değiştirdi, yenileyin" görülüyor. Personel sayfayı yeniliyor,
aynı yanlışı yeniden gönderiyor ve formun hatasını ancak o zaman öğreniyor. Araç ekranlarında bu
`0035`'te düzeltildi. Bu kart aynı kuralı öbür yönetim ekranlarına taşıyor ve "başkası değiştirdi"
uyarısının yerini de yazıyor: formun kendi hatasından sonra, kayda bakarak verilen hatalardan önce.
İş bittiğinde aynı yanlış form her ekranda aynı hatayı alır. Kaydın var olması ya da başkasının onu
değiştirmiş olması bunu değiştirmez.

---

## Requirements

- **R1.** Aşağıdaki **on dört** yönetim yazma ucu hataları tek sırayla verir:
  1. bağlama (`422 request.invalid_body`);
  2. gövdenin **yalnız kendisine bakarak** verilebilen hatalar (`422`). Bu hatalar bellek içidir ve
     hedef okunmadan, veritabanına gidilmeden verilir;
  3. hedefin varlığı (`404`), ardından sürüm (`409 concurrency.lost`);
  4. hedefe ya da veritabanına bağlı hatalar (`409`/`422`).

  On dört uç:

  | # | Uç | Hedef |
  |---|---|---|
  | U1 | `PUT /api/admin/reference/brands/{id}` | marka |
  | U2 | `PUT /api/admin/reference/models/{id}` | model |
  | U3 | `POST /api/admin/reference/brands/{id}/models` | üst marka (sürüm yok) |
  | U4 | `PUT /api/admin/branches/{id}` | şube |
  | U5 | `PUT /api/admin/gallery` | galeri profili (tekil satır) |
  | U6 | `PUT /api/admin/content/pages/{id}` | sayfa |
  | U7 | `PUT /api/admin/content/faq/{id}` | SSS girdisi |
  | U8 | `POST /api/admin/content/pages/{id}/publish` | sayfa |
  | U9 | `POST /api/admin/content/pages/{id}/unpublish` | sayfa |
  | U10 | `POST /api/admin/content/faq/{id}/publish` | SSS girdisi |
  | U11 | `POST /api/admin/content/faq/{id}/unpublish` | SSS girdisi |
  | U12 | `PUT /api/admin/content/home` | ana sayfa metinleri (tekil satır) |
  | U13 | `DELETE /api/admin/content/pages/{id}?version=` | sayfa *(D10 eki, PM onayı 2026-12-02)* |
  | U14 | `POST /api/admin/content/faq` | yok (oluşturma; sıra konumu okunur) *(D10 eki, CLARIFY B5)* |

- **R2.** Her hatanın aşaması D2 tablosunda yazılıdır. Tabloda olmayan yeni bir kural, yazarı
  tarafından tabloya ve matrise eklenir (`docs/conventions.md` § 5, D8).
- **R3.** **Tek hata döndüren uçta** (U1–U3: `ReferenceProblems`, `errorCode` + `field`) aşama 2'nin
  iç sırası belirlenimlidir ve bugünküyle aynıdır:
  - kanonik ad;
  - görünen adlar, gövdedeki sırayla. Bir girdi içinde sıra: dil → metin kuralı → uzunluk.
- **R4.** **Liste döndüren uçta** (U4–U12, U14: `dealership.validation_failed` / `content.validation_failed`,
  `fields` + alan başına kod) bir aşamanın hataları **birlikte** döner. Sonraki aşamanın hataları
  yalnız önceki aşamalar boşsa hesaplanır ve döner. Aşama 2'nin bugünkü iç alt adımları değişmez:
  - şube ve galeride dil süzgeci hata verirse yalnız onun hataları döner. Alan kuralları (`BranchDraft`,
    profil) dil süzgeci temizse koşar;
  - içerikte dil hatası öbür dillerin alan hatalarını bastırmaz;
  - içerikte aşama 4'ün içinde de bugünkü alt adım korunur: yayındaki dilde zorunlu alan önce, slug
    tekilliği yalnız zorunlu alan hatası yoksa.
- **R5.** Reddedilen istek hedefi değiştirmez: hedefin ayrıntı ucunun yanıtı ve sürümü istekten önce
  ve sonra aynıdır.
- **R6.** `docs/conventions.md` § 5'teki "Bilinen istisnalar" listesi kalkar. Sürümün yeri ve liste
  biçimli gövdenin aşama kuralı (R4) kurala yazılır (D8).

---

## Constraints

### Uyulması zorunlu

- **C1.** Kural tek yerde yaşar. Galeri profilinin alan kuralları `Gallery` agregatında kalır.
  Komut onları erken çağırır, kopyalamaz (D4). Şubede `BranchDraft.Parse`, markada
  `ReferenceNames.Canonical` ve `ReferenceErrors.DisplayNames`, içerikte `ContentRules` zaten
  statik ve tek yerde. Bu kart onların **çağrı yerini** değiştirir, gövdesini değiştirmez.
- **C2.** Sıra komut katmanında kurulur. Uca "önce var mı" sorgusu eklenmez (`docs/conventions.md` § 5).
- **C3.** Hata kodları, `field`/`fields` değerleri ve HTTP durumları **değişmez**. Değişen tek şey aynı
  istekte birden çok hata olduğunda hangisinin döndüğüdür. Yeni hata kodu yok.
- **C4.** Arayüz değişmez (AC-24). *(Şart (a): ölçüldü, `3d2e993`, kod okuma + var olan vitest.)* Bu kart
  yeni bir yanıt biçimi üretmez. Her uçta daha önce de dönebilen `422`, `409` ve `404`'ün **hangisinin**
  döndüğü değişir. Panelin üçünü bugün nasıl gösterdiği:

  | Uç | Panel formu | Hata işleyicisi | `422` alan | `409 concurrency.lost` | `404` | Vitest |
  |---|---|---|---|---|---|---|
  | U1 | `BrandEditPage` (kaydet `:172`) | `run` `:115-140` → `rejectionOf` (`referenceForm.ts:24-43`) | alanın altında (`canonicalName` `:191`, `displayNames.<dil>` `DisplayNameFields.tsx:32`) | çakışma şeridi (`ReferenceBanner.tsx:23`) | genel şerit `reference.error.generic` (O1) | `referenceForm.test.ts:26` (`rejectionOf`). *(B10)* `MarkaPaneli.test.tsx:391` `runBrandAction`'ı ölçüyor, kaydetmeyi değil; U1 kaydetmenin kendi vitest'i yok |
  | U2 | `ModelSection` düzenleme (`saveModel` `:190`) | `save` `:185-205` → `rejectionOf` | alanın altında (`ModelSection.tsx:230`) | çakışma şeridi | genel şerit (O1) | `referenceForm.test.ts` |
  | U3 | `ModelSection` ekleme (`createModel` `:41`) | `add` `:36-58` | ad alanının altında | çakışma şeridi | genel şerit (O1) | `referenceForm.test.ts` |
  | U4 | `BranchEditPage` (`saveBranch` `:254`) | `fail` `:292-305` → `fieldErrorsOf` (`dealershipForm.ts:15-23`) | alanın altında (`name.<dil>` `:309`) | çakışma şeridi (`isConflict` `dealershipForm.ts:26-28`) | genel şerit `dealership.error.generic` (`actionErrorKey` `:44-51`; `branch_not_found` anahtarı katalogda yok, O1). `409 closed_read_only` kendi metniyle (`panel/tr.json:549`) | `GaleriPaneli.test.tsx:448`, `SubeFormuDogrulama.test.tsx:73` |
  | U5 | `GalleryProfilePage` (`saveGalleryProfile` `:140`) | `:157-169` | alanın altında | çakışma şeridi | genel şerit (O1) | `GaleriPaneli.test.tsx:187`, `:474` |
  | U6 | `ContentEditPage` (`savePage` `:220`) | `run` `:142-170` → `fieldErrorsOf` (`contentErrors.ts:9-17`) | alanın altında (`<dil>.title` …) | çakışma şeridi + yeniden yükleme (`isConflict` `contentErrors.ts:20-24`) | genel şerit `content.edit.failed` (`failedKey` `:43-45`, O1) | `IcerikPaneli.test.tsx:237`, `:259` |
  | U7 | `ContentAdminPage` SSS satırı (`saveFaqEntry` `:466`) | `run` `:314-336` | alanın altında | çakışma + yeniden yükleme | genel satır (O1) | `IcerikPaneli.test.tsx:348` |
  | U8, U9 | `ContentEditPage` yayınla/geri çek (`setPagePublication` `:307`) | `run` `:142-170` | alanın altında (`<dil>.title` `field_required`) | çakışma | genel şerit (O1) | — (aynı işleyici, U6'nın testleri) |
  | U10, U11 | `ContentAdminPage` SSS yayınla/geri çek (`setFaqPublication` `:446`) | `run` `:314-336` | alanın altında | çakışma | genel satır (O1) | — (aynı işleyici, U7'nin testleri) |
  | U12 | `HomeTextsPage` (`saveHomeTexts` `:171`) | `:174-190` | alanın altında | çakışma şeridi | genel şerit (O1) | `AnaSayfaMetinleriPaneli.test.tsx:175`, `:226` |
  | U13 | `ContentEditPage` silme onayı (`deletePage` `:365`) | `:363-376` | — (gövde yok) | çakışma şeridi + yeniden yükleme | genel şerit (O1). `422 system_page_not_deletable` genel şeride düşer; panel sistem sayfasında silmeyi sunuyor mu, ölçülmedi | — |
  | U14 | `ContentAdminPage` "SSS ekle" (`createFaqEntry([], …)` `:241`) | — | panel **boş liste** gönderir, gövde hatası üretemez | — (sürüm yok) | — | — |

  **P08 sorusu:** panel yayındaki dilde zorunlu alanı **istemcide denetlemiyor**. `ContentEditPage.tsx` ve
  `ContentAdminPage.tsx`'te kaydetmeden önce boşluk ya da zorunluluk denetimi yok; `required` özniteliği
  yok. Tek kaynak sunucunun `content.field_required`'ı. D2'deki P08 Bedel'i bu yüzden gerçektir: editör
  gövdeyi düzeltir, ikinci kaydetmede başlığın zorunluluğunu öğrenir.

  **Gözlemler (ayrı kart; bu kart düzeltmez, AC-24 olduğu gibi kalır):**
  - **O1.** Kaydetmede `404` hiçbir formda "bulunamadı" demiyor, genel "kaydedilemedi"ye düşüyor. Yükleme
    sırasındaki `404` ayrı işleniyor (`ContentEditPage.tsx:72`, `BranchEditPage.tsx:143`), kaydetmedeki
    işlenmiyor. Bu kart `404`'ü bozuk formlu isteklerde `422`'ye çevirdiği için O1'in görüldüğü durum
    **azalır**, artmaz.
  - **O2.** Ekranda yeri olmayan alanın hatası hiçbir yerde basılmıyor. Markada `field=displayNames` (temiz
    olmayan dil anahtarı) ya da etkin olmayan dil; içerikte `fields`'ta öneksiz dil kodu
    (`content.locale_not_enabled`) → `setErrors` ama `banner: none` (`ContentEditPage.tsx:161-166`).
    `0035`'in `AddStaffForm` bulgusuyla aynı sınıf. Panel yalnız etkin dilleri gönderdiği için ulaşmak
    elle istemci ya da oturum sırasında dil yapılandırması değişikliği ister. `0037`'nin "panel
    `field`/`locale`'den ne kullanıyor" ölçüsüne girdi olarak aktarılır.
  - **O3.** İçerik `isConflict`'i `status === 409`'u da çakışma sayıyor (`contentErrors.ts:22`);
    `dealershipForm.ts:27` yalnız kodu sayıyor. Bu kartta `409` dönen başka bir içerik kodu yok (U13'ün
    reddi `422`), gözlem.
- **C5.** Migration yok, şema değişmez.
- **C6.** `0035`'in araç uçları ve `0030`'un alan ayarı ucu değişmez. Alan ayarı zaten bu sıradadır:
  bağlama → defter `404` → gövde → sürüm.
- **C7.** `tests/Host.Tests/AracYazmaSirasiTests.cs` bu kartta **hiç değişmez** (AC-21). 04. satırın
  yansıtması `0037`'nin işidir.

### KAPSAM DIŞI

- **X1.** Hata gövdesinde istemci anahtarının yansıtılması ve problem gövdesinin ayrılmış üyelerinin
  ezilmesi — *neden:* PM bölünme kararı; `0037`. Bu kartın matrisi yansıtılan değeri **sabitlemez**.
  Gövde-eşi karşılaştırması (AC-10) yansıtmayı da kopyalar, `0037` değiştirdiğinde kırılmaz.
- **X2.** Araç rengi ↔ ilan başlığı dil/metin sırası — *neden:* `0037` (PM kararı, madde 3).
- **X3.** Yalnız sürüm taşıyan durum geçişleri — *neden:* gövdede bellek içi kural yok (bağlama dışında).
  *(Şart (d):)* sıraları **koddan okundu, ölçülmedi** (sonda bu uçlara istek göndermedi). Okunan sıra:
  - marka etkinleştir/pasifleştir, ana sayfada göster: `ChangeAsync` `ReferenceCommands.cs:200-221` —
    `404` (`:208`) → sürüm (`:213`) → değişiklik;
  - model etkinleştir/pasifleştir: `ReferenceCommands.cs:393-410` — `404` → sürüm;
  - şube geçici kapat, yeniden aç: `TransitionAsync` `BranchCommands.cs:179-200` — `Precheck` (`404`, sürüm,
    `:186`) → geçiş kuralı (`:193`);
  - şube kapat: `CloseAsync` `BranchCommands.cs:135-170` — kilit altında `404` → sürüm → son aktif şube
    kuralı;
  - logo ata/kaldır: `LogoAsync` `GalleryCommands.cs:90-116` — `404` → sürüm. Atamada boş kimlik
    okumadan önce düşüyor (`:82-83`);
  - SSS sil: `ContentCommands.cs:284-300` — `404` → sürüm;
  - SSS taşı: `ContentCommands.cs:308-` — `404` (sürüm taşımıyor);
  - **sayfa sil: `ContentCommands.cs:148-170` — `404` → sistem sayfası (`422
    content.system_page_not_deletable`, `:157-160`) → sürüm (`:162`). Hedefe bağlı kural sürümden
    ÖNCE; D1'e uymuyor.** Bu yüzden X3'ten çıkarıldı ve U13 olarak önerildi (D10 eki).

  Okunanlar için AC yok (PM şartı (d)). U13 için AC-28 var.
- **X4.** Oluşturma uçları: marka, sayfa ve şube açma — *neden:* hedefleri yok. Bellek içi denetimleri
  bugün de veritabanından önce koşuyor (`ReferenceCommands.cs:95-117`, `ContentCommands.cs:26-35`,
  `BranchCommands.cs:46-61` → `ParseAsync`). U3 (model ekleme) üst markanın varlığına baktığı için
  kapsamdadır. *(CLARIFY B5:)* **SSS oluşturma bu listede değil:** `NextPositionAsync` (DB) doğrulamadan
  önce koşuyor (`ContentCommands.cs:177` → `:178`). Kapsama alındı (U14, D10). Yanıt değişmez, yalnız
  bellek içi redde veritabanına gidilmez.
- **X5.** Liste biçimli gövdeyi tek hataya ya da tek hatalıyı listeye çevirmek — *neden:* davranış
  değişikliği; `0035` X6 ile aynı gerekçe.
- **X6.** useRetryFocus, ana sayfa hero font CLS'i, `VehicleFormPage` kutu kalıbı, `ChangeMileage`'ın
  ikinci km kopyası — *neden:* PM kararıyla ayrı kartlar.
- **X7.** Bir kayıt kapalıyken ya da başkası tarafından değiştirilmişken panelin formu kilitlemesi ya da
  önceden uyarması — *neden:* ürün değişikliği. Bu kart yalnız sunucunun yanıt sırasını değiştirir.

---

## Context

### Ölçüm: on iki uç (`3d2e993`, gerçek istek)

"Önce" bugünkü yanıttır. "Sonra" R1 ve D2'ye göre beklenen yanıttır. `YOK` = var olmayan kimlik.
`eski` = okunduğundan küçük sürüm (99). Kod kısaltmaları:
- `cn_req` = `<brand|vehicle_model>.canonical_name_required` `field=canonicalName`;
- `lost` = `409 concurrency.lost`;
- `vf{…}` = `422 <modül>.validation_failed` + `fields`.

| Satır | Uç | İstek | Önce | Sonra |
|---|---|---|---|---|
| B01 | U1 | YOK, geçerli | 404 `brand.not_found` | aynı |
| B02 | U1 | YOK, ad boş | 404 | **422 `cn_req`** |
| B03 | U1 | YOK, ad `A\u0000` | 404 | **422** (VAR eşiyle aynı) |
| B04 | U1 | YOK, kapalı dil | 404 | **422 `reference.locale_not_enabled`** |
| B05 | U1 | VAR eski, ad boş | 409 `lost` | **422 `cn_req`** |
| B06 | U1 | VAR eski, ad başka markanınki | 409 `lost` | aynı (tekillik aşama 4) |
| B07 | U1 | VAR doğru, ad boş | 422 `cn_req` | aynı |
| B08 | U1 | VAR doğru, ad alınmış | 422 `brand.name_taken` | aynı |
| B12 | U1 | VAR doğru, ad boş + kapalı dil | 422 `cn_req` | aynı (R3) |
| B13 | U1 | VAR doğru, `{en: 300 karakter, tr: "x\u0000"}` | 422 `display_name_too_long` `displayNames.en` | aynı (R3: gövde sırası) |
| M01 | U2 | YOK, geçerli | 404 `vehicle_model.not_found` | aynı |
| M02 | U2 | YOK, ad boş | 404 | **422 `cn_req`** |
| M03 | U2 | VAR, başka marka + ad boş | 422 `brand_immutable` | **422 `cn_req`** |
| M04 | U2 | VAR, başka marka + eski | 422 `brand_immutable` | **409 `lost`** |
| M05 | U2 | VAR eski, ad boş | 409 | **422 `cn_req`** |
| M06 | U2 | VAR eski, ad alınmış | 409 | aynı |
| M07 | U2 | VAR doğru, ad boş | 422 `cn_req` | aynı |
| M10 | U2 | VAR doğru, `brandId` = `Guid.Empty` | 422 `brand_immutable` | aynı (D2) |
| M08 | U3 | marka YOK, ad boş | 404 `brand.not_found` | **422 `cn_req`** |
| M09 | U3 | marka YOK, geçerli | 404 | aynı |
| S01 | U4 | YOK, geçerli | 404 `branch.not_found` | aynı |
| S02 | U4 | YOK, telefon `abc` | 404 | **422 `vf{phone}`** |
| S03 | U4 | VAR eski, telefon `abc` | 409 `lost` | **422 `vf{phone}`** |
| S04 | U4 | VAR doğru, telefon + slug bozuk | 422 `vf{phone,slug}` | aynı |
| S05 | U4 | VAR doğru, kapalı dil + telefon bozuk | 422 `vf{name.<dil>}` | aynı (R4) |
| S07 | U4 | VAR doğru, geçerli | 200 | aynı |
| G01 | U5 | eski, unvan boş | 409 `lost` | **422 `vf{commercialName}`** |
| G02 | U5 | doğru, unvan boş + vergi 300 | 422 `vf{taxNumber,commercialName}` | aynı |
| G03 | U5 | doğru, kapalı dil + unvan boş | 422 `vf{displayName.<dil>}` | aynı (R4) |
| G05 | U5 | eski, geçerli | 409 | aynı |
| P01 | U6 | YOK, geçerli | 404 `content.page_not_found` | aynı |
| P02 | U6 | YOK, başlık `a\u0000` | 404 | **422 `vf{tr.title}`** |
| P03 | U6 | VAR eski, başlık `a\u0000` | 409 | **422 `vf{tr.title}`** |
| P04 | U6 | VAR doğru, başlık NUL + slug `A B` | 422 `vf{tr.title,tr.slug}` | aynı |
| P06 | U6 | VAR doğru, kapalı dil + `tr` başlık NUL | 422 `vf{<dil>,tr.title}` | aynı (R4) |
| P08 | U6 | yayında, doğru, başlık boş + gövde NUL | 422 `vf{tr.body,tr.title}` (`title` = `field_required`) | **422 `vf{tr.body}`** (zorunluluk aşama 4) |
| P09 | U6 | yayında, doğru, başlık boş | 422 `vf{tr.title}` `field_required` | aynı |
| P10 | U6 | yayında, eski, başlık boş | 409 | aynı (zorunluluk sürümden sonra) |
| F01 | U7 | YOK, geçerli | 404 `content.faq_entry_not_found` | aynı |
| F02 | U7 | YOK, soru NUL | 404 | **422 `vf{tr.question}`** |
| F03 | U7 | VAR eski, soru NUL | 409 | **422 `vf{tr.question}`** |
| P11 | U8 | YOK, kapalı dil | 404 | **422 `vf{<dil>}` `content.locale_not_enabled`** |
| P12 | U8 | VAR eski, kapalı dil | 422 `vf{<dil>}` | aynı |
| H1 | U12 | eski, kapalı dil | 409 `lost` | **422 `vf{<dil>}`** |

Notlar:
- Satır B09–B11, B14, G04, S06, P05, P07, F04 ve V01–V13 yansıtma ölçüsüdür; `0037`'ye gider.
- U9–U11 kodda U8 ile aynı `Precheck`'i kullanıyor (`ContentCommands.cs:340-355`); sondada ölçülmedi.
  Matris (AC-8) dördünü de ölçer.
- U5'in `404`'ü (galeri satırı yok) üründe ulaşılamaz: tohum satırı kurar. Matris onu ölçmez (§ Ölçülemeyen).

### Kod: bugünkü sıra

- **U1** `BrandCommands.UpdateAsync` (`ReferenceCommands.cs:144-190`): oku (`:150`) → `404` → sürüm
  (`:159`) → kanonik (`:164`) → görünen adlar (`:171`) → ad tekilliği DB (`:180`).
- **U2** `ModelCommands.UpdateAsync` (`:336-390`): oku → `404` → **marka değişmezliği** (`:352`) →
  sürüm (`:357`) → kanonik → görünen adlar → tekillik DB (`:378`).
- **U3** `ModelCommands.CreateAsync` (`:283-330`): marka var mı DB (`:288`) → `404` → kanonik → görünen
  adlar → tekillik DB.
- **U4** `BranchCommands.UpdateAsync` (`BranchCommands.cs:74-112`): oku → `Precheck` (`:208-216`: `404`,
  sürüm) → kapalı `409` (`:88`) → `ParseAsync` (`:223-279`): dil süzgeci → `KeepDisabled`
  (hedefin kayıtlı metni) → `BranchDraft.Parse` → slug tekilliği DB → `branch.Update`. `KeepDisabled`
  bir **birleştirme**dir, doğrulama değil. Etkin olmayan dillerin kayıtlı değerini girdiye geri koyar.
  Haritayı **yerinde** değiştiriyor (`:236-240`), yani `BranchDraft.Parse` (`:243`) bugün birleştirilmiş
  haritayı doğruluyor. Birleşen değerler bir kez geçerli kaydedilmiş kayıtlı değerlerdir. Erken
  çağrı için D4'ün iki geçişi gerekir.
- **U5** `GalleryCommands.UpdateProfileAsync` (`GalleryCommands.cs:27-75`): oku → `404` → sürüm → dil
  süzgeci → `KeepDisabled` → `gallery.UpdateProfile` (`Gallery.cs:81-`). Profilin alan kuralları
  (unvan, vergi, sicil, görünen ad, sosyal hesap) **örnek yönteminin içinde**. Kayıtlı değere
  bakmıyorlar ama erken çağrılamıyorlar (D4).
- **U6/U7** `SavePageAsync`/`SaveFaqEntryAsync` (`ContentCommands.cs:46-80`, `:194-226`): oku → `404` →
  sürüm → `ValidatePageTextsAsync(page, …)` (`:358-463`) / `ValidateFaqTexts(entry, …)` (`:465-526`).
  Doğrulayıcı tek döngüde bellek içi kuralları (dil, metin, uzunluk, bağlantı, slug biçimi) ve **hedefe
  bağlı** zorunluluğu (`page.IsPublished(dil)`, `entry.Localization(dil)?.Status`) birlikte
  topluyor. Slug tekilliği (DB) yalnız hiç hata yoksa koşuyor (`:451`).
- **U8–U11** `Publish*`/`Unpublish*` (`:83-146`, `:228-282`): oku → `Precheck` (`:340-355`: `404` →
  **dil** → sürüm) → yayında zorunlu alanlar (kayıtlı satır, `:93-113`).
- **U12** `HomeTextCommands.SaveAsync` (`HomeTextCommands.cs:24-`): `FirstAsync` ile oku → sürüm →
  `Validate` (`:74-`, tamamen bellek içi).

### Bugünkü testler

`404`/`409` bekleyen bütün testler okundu (`brand.not_found` … `concurrency.lost`, `closed_read_only`,
`brand_immutable`; 20 backend dosyası). Hepsi **geçerli** gövdeyle `404`/`409` ölçüyor:
- `MarkaModelZinciriTests:166` (AC-20, doğru sürüm);
- `GaleriYonetimiZinciriTests:212-262`;
- `CalismaSaatleriZinciriTests:299-324`;
- `OzelGunZinciriTests:474-500`;
- `SosyalHesapZinciriTests:243-256`;
- `AnaSayfaMetinleriZinciriTests:218-228`;
- `SubeYonetimiKomutTests:75-86`, `:284-296`, `:395-453`;
- `SayfaYasamTests:322-333`, `:375-386`;
- `IzinMetniSurumuTests:378-394`. `bayatKayit` geçerli gövde; `eksikKayit` doğru sürümle zorunluluk ölçüyor;
- `AnaSayfaMetinleriTests:180-191`;
- `MarkaYonetimiTests:218-228`;
- `ModelYonetimiTests:60-72` (marka değişmezliği, doğru sürüm, geçerli ad; sonuç aynı).

Yeni sırada bunların sonucu değişmez. Bir istekte iki hatayı birlikte ölçen tek test yok. Kusurun
bugüne kadar görünmemesinin nedeni bu (`0035` dersi).

### Ölçülen ama bu kartın olmayan (`0037`'ye)

- Content'te dil kodu `fields` anahtarı olarak **öneksiz** yazılıyor. Problem yazıcısı parametreleri
  `type`/`status`/`errorCode`'dan sonra yazıyor (`ContentEndpoints.cs:210-213`). Dil `"status"` →
  `"status":"content.locale_not_enabled"` döner (bir dize). `type` ve `errorCode` da eziliyor. Sayfa/SSS
  kaydet, yayınla ve `/home`'da ulaşılabilir. Aynı desen sekiz problem yazıcısında var.
- `TextRule.IsCleanKey` uzunluk sınırı koymuyor: 300 karakterlik anahtar aynen döndü. Araç renginde
  `locale` parametresi temizlenmemiş anahtarı taşıyor (`"ISARET\u0001"`).
- Renk ↔ başlık sırası tutarsız.

---

## Verilen kararlar

**D1 — On dört uca tek sıra: bağlama → gövde → varlık → sürüm → hedefe bağlı.** Komutlar şu sıraya
geçer:
- aşama 2 hedef okunmadan;
- aşama 3'te okuma, `404` ve sürüm karşılaştırması;
- aşama 4 sürümden sonra.

U12'de ve U5'te hedef tekil satırdır. U12 bugün `FirstAsync` kullanıyor (satır yoksa istisna);
bu değişmez, yalnız `Validate` okumadan önceye alınır.
- *Gerekçe:* `docs/conventions.md` § 5 ve `0035` D1. Sürüm **hedefe bağlıdır**: karşılaştırma okunan
  satırı ister, bu yüzden `404`'ten sonra gelir. Sürüm hedefe bağlı **kuralların** önündedir. Eski
  sürümle gelen istemci bayat bir durum üzerinden düşünüyor. Kayıtlı duruma bakan kuralın hatası
  (kapalı şube, yayında zorunlu alan, ad tekilliği) bayat bir ekranda yanıltıcıdır, "yenileyin"
  doğrusudur. Gövdenin kendi hatası ise bayatlıktan bağımsız bir gerçek: yenilense de aynı alan yanlış
  kalır. `0030` D6 (alan ayarı) aynı sırayı kurdu: gövde → sürüm.
- *Bedel:* başkası kaydı değiştirmişken bozuk form gönderen personel önce alan hatasını görür, düzeltince
  `409`'u görür, yeniler ve yeniden gönderir. Gidiş-dönüş üç olur; bugün iki (önce `409`, yenile,
  sonra alan). Bilerek kabul: alan hatası her durumda bir kez görülecek ve formun içinde gösterilebilir.

**D2 — Her hatanın aşaması (tablo).** "Gövde" = istek gövdesine ve yapılandırmaya (etkin diller,
sabit kurallar) bakarak verilebilir. "Hedefe bağlı" = okunan satırın bir değerine ya da başka bir
satıra bakar.

| Uç | Aşama 2: gövde | Aşama 3 | Aşama 4: hedefe bağlı (sırayla) |
|---|---|---|---|
| U1 | kanonik ad; görünen adlar (dil, metin, uzunluk) | `404`, sürüm | ad tekilliği (DB) |
| U2 | kanonik ad; görünen adlar | `404`, sürüm | **marka değişmezliği** (`brand_immutable`); ad tekilliği |
| U3 | kanonik ad; görünen adlar | üst marka `404` (sürüm yok) | ad tekilliği |
| U4 | dil süzgeci (`name`, `address`); `BranchDraft.Parse` birinci geçiş (telefon, WhatsApp, e-posta, saat dilimi, slug biçimi, konum, haftalık program, özel günler) | `404`, sürüm | sırayla: **kapalı şube** (`409 branch.closed_read_only`) → `KeepDisabled` ile birleştirilmiş haritada **ikinci `Parse` geçişi** (D4) → slug tekilliği (DB) → `branch.Update` (savunma denetimleri) |
| U5 | dil süzgeci (`displayName`); profil kuralları (`Gallery.ValidateProfile` birinci geçiş, D4) | `404`, sürüm | `KeepDisabled` ile birleştirilmiş adlarda `UpdateProfile`'ın doğrulaması (ikinci geçiş, D4) |
| U6 | dil; başlık, gövde, slug biçimi; metin, uzunluk, bağlantı | `404`, sürüm | **yayındaki dilde zorunlu alan**; slug tekilliği (yalnız zorunluluk temizse) |
| U7 | dil; soru, cevap; metin, uzunluk, bağlantı | `404`, sürüm | yayındaki dilde zorunlu alan |
| U8, U10 | dil etkin mi | `404`, sürüm | yayınlanacak dilin kayıtlı satırında zorunlu alanlar |
| U9, U11 | dil etkin mi | `404`, sürüm | yok |
| U12 | dil; altı alanın metin ve uzunluk kuralları | (satır), sürüm | yok |
| U13 | yok (sürüm sorgu parametresi, bağlama) | `404`, sürüm | **sistem sayfası** (`422 content.system_page_not_deletable`) |
| U14 | dil; soru, cevap; metin, uzunluk, bağlantı (`ValidateFaqTexts(texts)`) | yok (hedef yok) | sıra konumu okunur (`NextPositionAsync`), kaydetme |

- **Model `brand_immutable` hedefe bağlıdır (PM şartı).** Kural, gövdedeki `brandId`'yi **saklanan**
  `model.BrandId` ile karşılaştırır. Gövdeye bakarak "bu marka yanlış" denemez: aynı `brandId` bir model
  için doğru, öbürü için yanlıştır. `Guid.Empty` da (M10) aynı yoldan geçer. Boş kimlik hiçbir modelin
  markası olmadığı için her zaman `brand_immutable` alır. Ayrı bir gövde kuralı yazılmaz.
  - *Gerekçe:* boş kimliği aşama 2'ye çekmek ikinci bir kod yolu ve ikinci bir hata yeri olurdu. Panel
    bu alanı hiç göndermiyor (`0021` AC-20: düzenleme ekranında marka seçimi yok); alan yalnız elle
    yazılmış istemciden gelir.
  - *Bedel:* başka marka **ve** eski sürüm gönderen istemci bugün `422 brand_immutable` alıyor, artık
    `409` alır (M04). Yenilediğinde aynı marka kimliğiyle yine `422` alır, yani bir gidiş-dönüş fazla.
    Bilerek kabul: tek kural, istisnasız.
- **Yayındaki dilde zorunlu alan hedefe bağlıdır (P08).** "Bu dil yayında mı" kayıtlı satırın durumudur.
  Aynı boş başlık taslak dilde geçerli, yayındakinde değil.
  - *Bedel:* yayındaki bir dilde başlığı boşaltan **ve** gövdeye yasak karakter koyan editör bugün iki
    hatayı birlikte görüyor. Artık önce gövdeyi, düzeltince başlığı görür (P08).
  - *Neden kabul:* aşama 2 hatası varken zorunluluğu da hesaplamak hedefi okumayı gerektirir ve "bellek
    içi redde veritabanına gidilmez" ölçüsünü (AC-13) bozar. Panel yayındaki dilin zorunlu alanını
    istemcide de gösteriyor mu, ölçülmedi. Bu yüzden Bedel'i tam yazdık.
- **Kapalı şube hedefe bağlıdır.** Bugün `404` → sürüm → kapalı → alanlar. `0020` D21'in gerekçesi
  "kapalı şubede alan hatası göstermek düzeltilebilir bir şey varmış gibi davranmak olur" idi. Bu
  gerekçe yerinde kalır ama sıra tek kurala uyar.
  - *Bedel:* kapalı şubeye bozuk form gönderen (yalnız bayat panel ya da elle istemci; panel kapalı
    şubeyi salt okunur gösteriyor, `0020` AC-42) önce alan hatasını, sonra `409 closed_read_only`'yi
    görür.
  - *Neden kabul:* D21'in senaryosu bayat ekrandır ve bayat ekran zaten sürüm `409`'una düşer. Kapatma
    işlemi sürümü artırıyor (`SubeKapatmaZinciri`), yani kapalı + doğru sürüm, ancak kapatmadan sonra
    yeniden okunmuş bir formla olur. O form salt okunurdur.
- **Yayınla/geri çek'te dil gövdedir.** Gerekçe: dilin etkinliği yapılandırmadır, satıra bakmaz. Bugünkü
  `Precheck` sırası (`404` → dil → sürüm) dil ↔ sürüm kısmında zaten R1'e uyuyor; değişen yalnız dilin
  `404`'ün önüne geçmesi (P11).
- **`/home`'da dil gövdedir.** Bugün `409` dilden önce (H1); R1 ile dil öne geçer.

**D3 — Liste biçimli gövdede aşamalar birbirini bastırır, aşama içindeki alt adımlar değişmez (R4).**
Aşama 2'de hata varsa yanıt yalnız aşama 2'nin listesidir. Hedef okunmaz. Aşama 4'ün listesi ancak
aşama 2 boşsa ve sürüm doğruysa hesaplanır.
- İçerikte bugünkü tek doğrulayıcı ikiye bölünür:
  - `ValidatePageTexts(texts)` / `ValidateFaqTexts(texts)`: bellek içi; hedef almaz, slug adaylarını döner;
  - `RequiredWhenPublished(page|entry, texts)`: hedefe bağlı.
  - Slug tekilliği bugünkü gibi en sonda ve yalnız önceki listeler boşsa koşar.
  - Sayfa oluşturma (X4) bellek içi yöntemi bugünkü yerde çağırır. SSS oluşturma (U14) `ValidateFaqTexts(texts)`'i
    `NextPositionAsync`'ten **önce** çağırır. Yeni kayıtta hiçbir dil yayında değildir, `RequiredWhenPublished`
    çağrılmaz ve sonuç değişmez.
- *Gerekçe:* R1'in "bellek içi redde DB yok" ölçüsü ancak aşamalar ayrılırsa tutar. Alt adımlara (dil
  süzgecinin alan kurallarını bastırması, slug'ın zorunluluktan sonra koşması) dokunmamak C3'ün gereği.
  Onlar yanıtın **hangi alanları** taşıdığını değiştirir ve ayrı bir karardır.
- *Bedel:* bir editör hatalarını birden fazla turda görebilir (P08). D2'de yazılı.

**D4 — Galeri ve şubede kural erken çağrılır, kopyalanmaz.** `Gallery.UpdateProfile`'ın alan
doğrulaması `internal static Gallery.ValidateProfile(...)` olarak ayrılır.
- Metin, uzunluk, zorunlu unvan, varsayılan dilde görünen ad ve sosyal hesaplar ayrılan parçadır.
- Dönüş: `FieldErrors` ve ayrıştırılmış değerler.
- `GalleryCommands` onu dil süzgecinden sonra, okumadan önce çağırır.
- `UpdateProfile` onu çağırmayı sürdürür (aynı değerlerle bir kez daha).
- Hata kodları ve alan adları aynı kalır.
- *Gerekçe:* C1. `0035` D2 ile aynı desen (`Vehicle.ValidateCoreValues`).
- **Şube (U4):** `BranchDraft.Parse` zaten statik ve tek yerde. Okumadan önce dil süzgecinden çıkan
  haritayla bir kez çağrılır. Okumadan sonra `KeepDisabled` ile birleştirilmiş haritayla bugünkü gibi
  yeniden çağrılır, kaydedilecek taslak bu ikincisidir. Slug tekilliği (DB) ikinci çağrıdan sonra,
  aşama 4'te kalır. *(CLARIFY B8:)* özel günlerin "bugün"ü için saat (`(clock ?? new SystemClock()).UtcNow`,
  `BranchCommands.cs:258`) **bir kez** okunur ve iki geçişe aynı değer verilir. İki ayrı okuma gece
  yarısında iki geçişin farklı "bugün"le karar vermesine yol açardı. *Bedel:* yok; AC yok (iki okuma
  arasındaki fark milisaniye, testte üretilemez). QA 2 kodda tek değişkeni okur.
- *Bedel:* kural iki kez koşar (galeride yaklaşık 15, şubede yaklaşık 40 denetim). `KeepDisabled`'ın
  birleştirdiği etkin olmayan diller birinci çağrıda yoktur, ikincide vardır. Kayıtlı değerler bir kez
  geçerli kaydedildiklerinden ikinci çağrı yeni hata üretemez. Ürettiği gözlenirse (kaydedilmiş geçersiz
  veri) bu bugünkü davranışla aynı `422`'dir ve aşama 4'te döner.
- *AP-08 (PM onayı, 2026-12-02):* `KeepDisabled` şubede ve galeride süzülmüş haritanın **kopyasına** uygulanır; birinci geçişin girdisi
  değişmez (bugün harita yerinde değişiyordu). İç davranış değişikliği, yanıt aynı.

**D5 — Ölçü: `0035` matrisinin deseniyle yeni bir Host testi.** Yeni dosya
`tests/Host.Tests/YonetimYazmaSirasiTests.cs` olur ve `BaglamaOrtami`'yı kullanır. `0035`'in `Satir`
kaydı, `SayarakBekleAsync` kalıbı (bariyerli eşzamanlı gürültü isteği,
`NpgsqlGunlugu.Kur(iz, gurultuIzi)` kurulu ölçüm) ve `SemaSayaci.IkiKatman` kopyalanmaz, ortak
yardımcıya taşınır ya da çağrılır. **`AracYazmaSirasiTests.cs`'e dokunmadan:** gerekirse yeni bir
`internal static` yardımcı dosyası açılır.
- Satırlar § Context tablosunun "Sonra" sütunudur, artı AC-8'in dört ucu ve AC-16–18'in çiftleri.
- Gürültü isteği ölçülen satırın **şemasını** okur. `vehicle_reference` için `GET
  /api/admin/reference/brands`, `dealership` için `GET /api/admin/branches`, `content` için `GET
  /api/admin/content/pages`. Zaman penceresiyle sayan bir sayaç bu yüzden her koşuda kırmızıdır (S20).
- *Gerekçe:* `0035`'te bu düzenek 51 sabotajı yakaladı. Tek hatalı test sıra kusurunu görmez.
- *Bedel:* Host takımı yaklaşık 70 istek uzar. Sınıf kendi veritabanını kurar (`BaglamaOrtami`).
- **Yardımcılar: ne çağrılır, ne kopyalanır (şart (b)).** `AracYazmaSirasiTests.cs` değişmez (AC-21), oradan
  hiçbir şey taşınmaz.
  - **Doğrudan çağrılır** (bugün erişilebilir, `internal`): `SemaSayaci.IkiKatman` (`SemaSayaci.cs:67`),
    `SemaSayaci.Sayim`, `NpgsqlGunlugu.Kur` (`NpgsqlGunlugu.cs:56`), `BaglamaOrtami.Izli`, `IstegeAit`,
    `Gunlugu` (`BaglamaHatasiTests.cs:357-376`).
  - **Kopyalanır** (`0035` dosyasında `private`): `SayarakBekleAsync`'in bariyerli gönderim gövdesi
    (`AracYazmaSirasiTests.cs:364-391`), `DogrulaAsync` (`:433-453`) ve `Json` (`:520`). `0035`'in `Satir`
    kaydı `internal` ama araç uçlarına bağlı (`Uc`, `MedyaDeseni`), kullanılmaz.
  - Kopyalar yeni `internal static` dosyaya gider: `tests/Host.Tests/YazmaSirasiOlcumu.cs`. Bariyerli
    gönderim + kurulu sürücü günlüğü + iki katman sayımı tek yöntemdir; ölçülen isteği, gürültü isteğini
    ve gürültünün şemasını parametre alır. `YonetimYazmaSirasiTests` yalnız onu çağırır.
  - *Bedel:* bariyerli ölçüm akışı (~30 satır) iki yerde yaşar: `0035`'in özel kopyası ve yeni dosya.
    Biri değişirse öbürü kendiliğinden değişmez. Bilerek kabul (AC-21 gereği). `0035`'in dosyasını yeni
    yardımcıya bağlamak, o dosyaya ilk dokunan sonraki kartın işidir.

**D6 — `SemaSayaci.Semalar`'a `content` eklenir.** Bugün liste `identity`, `vehicle_catalog`,
`vehicle_reference`, `dealership` ve `media`. `content.` önekli bir komut satırı bugün
**sınıflanamaz** ve sınıflanamayan satır kırmızıdır (`0035` CLARIFY B1). Ekleme `SemaSayaciTests`'e bir
`content` satırı ekler: sınıflanır ve > 0.
- *Gerekçe:* U6–U14 bu şemada.
- *(CLARIFY B4:)* şema adları bugün **iki yerde**: `Semalar` (`SemaSayaci.cs:32`) ve `Onek()` düzenli ifadesi
  (`SemaSayaci.cs:149`, sabit liste). `Onek()` `Semalar`'dan kurulur (tek kaynak; `GeneratedRegex` yerine
  `static readonly Regex`, aynı desen). `Semalar`'a eklenen bir şema kendiliğinden sınıflanır.
- *Bedel:* `GeneratedRegex`'in derleme zamanı kaynak üretimi kalkar; desen bir kez, tip yüklenirken kurulur.
  `0035`'in testleri `content`'i saymıyordu; onların sıfır ölçüsü yalnız adı verilen şemalara bakar
  (`Sifir(semalar)`), etkilenmez.

**D7 — AC-18'in tek kaynak taraması yalnız sabit bir dosya listesine genişler.** `0035` AC-18 (ii)
deseni (`InvocationExpression` varlığı, Roslyn) bu kartın tek yeni paylaşılan kuralına uygulanır.
- Liste sabittir ve testte açıkça yazılır: `src/Modules/Dealership/Dealership/Application/GalleryCommands.cs`
  ve `src/Modules/Dealership/Dealership/Domain/Gallery.cs`. *(CLARIFY B3, tek genişletme turu:)*
  - `GalleryCommands.cs` **dosyanın tamamı** taranır. `Gallery` tipine nitelikli bir `ValidateProfile(`
    çağrısı vardır: `Gallery.ValidateProfile(` ya da tam nitelikli `…Domain.Gallery.ValidateProfile(`.
    Dosyada `ValidateProfile` adlı yöntem ya da yerel işlev bildirilmez;
  - `Gallery.cs`'te `ValidateProfile(` çağrısı **`UpdateProfile`'ın gövdesindedir**;
  - `GalleryCommands.cs`'te profil alan kodlarından hiçbiri (`CommercialNameRequired`, `CommercialNameTooLong`,
    `TaxNumberTooLong`, `TradeRegistryNumberTooLong`, `DisplayNameTooLong`, `DefaultLocaleDisplayNameRequired`)
    `IdentifierName` olarak geçmez;
  - `GalleryCommands.cs`'te `"gallery.` ile başlayan dize sabiti ve `"commercialName"`, `"taxNumber"`,
    `"tradeRegistryNumber"` dize sabitleri yoktur (dize taraması).
- `0035` AC-18 (i) (yıl/km karşılaştırma kirlenme tarayıcısı) genişletilmez: bu uçlarda sayısal kural
  yok.
- **Sayılan liste bitmez (PM kuralı, baştan):** tarayıcı bir genişletme turu alır (CLARIFY'da QA 1'in
  bulduğu biçimler). Ondan sonra kaçırdığı her yeni biçim bu Bedel'e bilinen sınır olarak yazılır;
  yalnız yanlış kırmızı düzeltilir.
- *Gerekçe:* `0033` ve `0035` dersi. Sözdizim taraması varlığı ölçer, anlamı ölçmez. Davranışı D5
  matrisi ölçer, tarama yalnız kopyalamanın en olağan biçimini yakalar.
- *Bedel (bilinen sınırlar, baştan):* (ii) çağrının **varlığını** ölçer, sonucunun kullanıldığını
  değil (`0035` N4). Başka bir dosyaya taşınmış kopya görülmez. Dize biçimi B3 ile taranıyor; kodu dizeyi
  parçalayarak (`"gallery" + ".…"`) ya da başka bir sabitten okuyarak yazan kopya görülmez. **Bu tur tek
  genişletme turuydu (PM, 2026-12-02);** bundan sonra `0035` kuralı geçerli.
- *AP-08 (PM onayı, 2026-12-02):* QA 2'nin iki sınırı, düzeltilmez: (iv) ara değerli dizeyi (`$"commercialName"`) görmez; `"gallery.` önek
  yasağı ilgisiz bir dizeyi (ör. günlük iletisi) de işaretler. QA 2'nin yanlış kırmızısı (takma adla
  `G.ValidateProfile(`, `using static` ile niteliksiz çağrı) düzeltildi: (i) dosyanın using'lerini çözer; aynı adlı
  yerel bildirim yine kırmızıdır.

**D8 — `docs/conventions.md` § 5.** "Yazma ucunda hata sırası" maddesi şöyle güncellenir:
- (3) "hedefin varlığı (`404`), ardından sürüm (`409 concurrency.lost`)";
- (4) "hedefe ya da veritabanına bağlı hatalar; sürüm bunların önündedir";
- liste döndüren uçta aşama kuralı (R4) bir cümleyle eklenir;
- "Bilinen istisnalar" alt maddesi silinir. Yerine "`0036` ile istisna yok" yazılmaz: kural istisnasız
  yazılır, kaynak satırı `(Spec 0035 / D1–D4, D7, D8; 0036 / D1–D3)` olur.
- *Gerekçe:* R6.
- *Bedel:* yok.

**D9 — Mimari kapı yok (sıranın kendisi için).** `0035` D9 ile aynı. Sıra davranıştır, D5 matrisi
ölçer. D7 yalnız tek kaynak içindir.

**D10 — Kapsam on dört uç (U8–U12 eklendi; U13, U14 ekleri).** PM'in listesi yedi uçtu (U1–U7). Aynı biçimdeki beş uç
ölçümde aynı kusuru gösterdi. U8–U11 `Precheck`'i U6/U7 ile paylaşıyor, U12 gövde ↔ sürüm sorusunun
tam örneği. PM bölünme kararında "on iki uç" dedi.
- *Gerekçe:* aynı yardımcıyı paylaşan ucu dışarıda bırakmak yarım düzeltme olur.
- *Bedel:* matris dört uç ve dokuz satır büyür.
- **Ek (şart (d) ölçümünden, PM onayı 2026-12-02): U13 sayfa silme.** X3'ün kod okuması sayfa silmede
  sistem sayfası kuralının sürümden önce koştuğunu gösterdi (`ContentCommands.cs:157-162`). D1'in sırası
  gereği yer değiştirir: `404` → sürüm → sistem sayfası. Değişen tek yanıt "sistem sayfası + eski sürüm":
  bugün `422 system_page_not_deletable`, sonra `409 concurrency.lost`.
  - *Gerekçe:* kart kuralı istisnasız yazıyor (D8). Bırakılırsa § 5'te yeni bir istisna doğar.
  - *Bedel:* sistem sayfasını eski sürümle silmeye çalışan istemci (panel sistem sayfasında silme düğmesi
    sunmuyor mu, ölçülmedi) önce `409` alır, yenileyince `422`. Değişiklik iki satırın yer değiştirmesi.
- **Ek (CLARIFY B5, PM onayı 2026-12-02): U14 SSS oluşturma.** `CreateFaqEntryAsync` sıra konumunu
  (`NextPositionAsync`, DB) doğrulamadan önce okuyor. Doğrulama öne alınır; yanıt değişmez.
  - *Gerekçe:* kural istisnasız (D8); "bellek içi redde DB yok" ölçüsü bu uçta da tutar.
  - *Bedel:* yok. Konum yalnız geçerli istekte okunur.

---

## Sahibe sorular

Yok. Kararların hepsi kod sırası ve test düzeneği; ürün davranışı değişmiyor (C3, C4). Değişen yanıt
sırası D1–D3'te Bedel olarak yazılı ve PM'in yetkisinde.

---

## Bilerek değişecek eski testler

**Yok.** § Context'teki listedeki testler geçerli gövdeyle ölçüyor ve sonuçları değişmez. AC-22 bunu
ölçer: o dosyalar diff'te değişmez ve yeşil kalır. Uygulama sırasında yeşil kalmayan bir test çıkarsa
bu listenin eksikliğidir. DEV durur, testi ve nedenini PR'a yazar, PM karar verir (AP-08).

`AracYazmaSirasiTests.cs` (`0035`) ve onun 04. satırı **bu kartta değişmez** (C7, AC-21). Satır
`0037`'nin "Bilerek değişecek eski testler" tablosunda yer alacak.

---

## Acceptance Criteria

Matris satırları § Context tablosundaki numaralarla anılır. "VAR eşi" = aynı gövdenin var olan
hedefte, doğru sürümle aldığı yanıt.

**Sıra matrisi (D1, D2, D5)**

- **AC-1.** U1 (marka): B02, B03, B04 (YOK) ve B05 (VAR, eski) `422` döner. Kodları ve `field`'ları VAR
  eşiyle aynıdır (B02/B05 `brand.canonical_name_required` `canonicalName`, B04
  `reference.locale_not_enabled`). B06 (eski + ad alınmış) `409 concurrency.lost` döner.
- **AC-2.** U2 (model): M02 ve M05 `422 vehicle_model.canonical_name_required` döner. M03 (başka marka +
  ad boş) `422 vehicle_model.canonical_name_required` döner, `brand_immutable` değil. M04 (başka marka +
  eski sürüm) `409 concurrency.lost` döner. M06 `409` döner.
- **AC-3.** U3 (model ekleme): M08 (marka YOK + ad boş) `422 vehicle_model.canonical_name_required`
  döner.
- **AC-4.** U4 (şube): S02 (YOK) ve S03 (VAR, eski) `422 dealership.validation_failed`, `fields=phone`.
  Kapatılmış şube + doğru sürüm + telefon `abc` `422` aynı gövdeyle döner, `409 closed_read_only` değil.
  Kapatılmış şube + eski sürüm + telefon `abc` de `422` döner.
- **AC-5.** U5 (galeri): G01 (eski + unvan boş) `422`, `fields=commercialName`.
- **AC-6.** U6 (sayfa): P02 (YOK) ve P03 (VAR, eski) `422 content.validation_failed`, `fields=tr.title`,
  `tr.title=text.invalid_characters`. P08 (yayında, doğru, başlık boş + gövde NUL) yalnız
  `fields=tr.body` döner.
- **AC-7.** U7 (SSS): F02 (YOK) ve F03 (VAR, eski) `422`, `fields=tr.question`. Yayındaki SSS
  girdisinde soru boş + cevap NUL yalnız `fields=tr.answer` döner.
- **AC-8.** U8–U11'in dördünde de var olmayan kimlik + kapalı dil `422 content.validation_failed`
  `content.locale_not_enabled` döner (P11 deseni). Var olan + eski sürüm + kapalı dil `422` döner.
  Var olan + eski sürüm + etkin dil `409 concurrency.lost` döner.
- **AC-9.** U12 (ana sayfa): eski sürüm + kapalı dil (H1) `422 content.validation_failed` döner.
  Eski sürüm + etkin dilde `introTitle` NUL `422`, `fields=<dil>.introTitle` döner.
- **AC-10.** **Gövde eşi.** AC-1–AC-9'un `422` dönen her YOK ve eski sürüm satırının yanıt gövdesi,
  `traceId` dışında, VAR eşinin gövdesiyle **bayt bayt aynıdır**. VAR eşi aynı testte, aynı gövdeyle,
  hemen ardından gönderilir. *Not (X1):* gövdenin yansıttığı anahtar eşte de vardır. Ölçü yansıtmayı
  sabitlemez.
- **AC-11.** **Değişmeyen satırlar (var eşleri).** B01, M01, M09, S01, P01, F01 ve "model YOK +
  `brandId` = `Guid.Empty` + geçerli ad" `404` döner. B06, M06, G05, P10 ve "var olan şube + eski sürüm +
  geçerli gövde" `409 concurrency.lost` döner. Kapatılmış şube + doğru
  sürüm + geçerli gövde `409 branch.closed_read_only`. M10 ve doğru sürümle başka marka `422
  vehicle_model.brand_immutable` `brandId`. P09 `422` `tr.title=content.field_required`. B08 `422
  brand.name_taken`. Var olan şube + doğru sürüm + başka şubenin slug'ı `422 vf{slug}`
  `branch.slug_taken`. Kayıtlı başlığı boş olan etkin dili doğru sürümle yayına alma (U8) `422`
  `<dil>.title=content.field_required`.
  *AP-08 (PM onayı, 2026-12-02):* (QA 2 BULGU-1) sürüm hedefe bağlı kuralların önündedir; eski sürüm + yalnız hedefe bağlı hata
  `409 concurrency.lost` döner: kapatılmış şube + geçerli gövde; var olan şube + başka şubenin slug'ı; U6 geçerli
  başlık + başka sayfanın slug'ı; U7 yayında + boş soru; U8 ve U10 kayıtlı satırı boş dil (`en`). Eski kodda altısı da
  aynı yanıtı veriyordu (ölçüldü).
- **AC-12.** **Reddedilen istek hedefe dokunmaz.** AC-1–AC-9'un var olan hedefe giden her `422` ve
  `409` satırından sonra hedefin ayrıntı ucunun yanıtı (marka, model, şube, galeri, sayfa, SSS listesi,
  ana sayfa) ve sürümü istekten öncekiyle aynıdır.

**Sayaç (D5, D6)**

- **AC-13.** Bellek içi redde veritabanına gidilmez. B02, B05, M02, M03, M05, M08, S02, S03, G01,
  P02, P03, P08, F02, F03, U8'in YOK satırı, H1 ve *(B5)* soru NUL'lü SSS oluşturma (U14; *delta N3:* yanıtı bugünkü gibi `422 content.validation_failed`,
  `fields=tr.question` — `500` ile düşen istek de 0 komut sayardı), **`identity` dışındaki
  bütün sınıflanan şemalarda** (`SemaSayaci.Semalar` eksi `identity`; `0035` `AracSemalari` deseni) **iki
  katmanda da 0 komut** çalıştırır:
  - EF günlüğü ve Npgsql sürücü günlüğü;
  - gürültü isteği ucun kendi şemasını okur (U1–U3: `vehicle_reference`; U4–U5: `dealership`; U6–U14:
    `content`).
  Her ölçüm, aynı şemayı okuyan, başka `TraceId`'li ve gönderim anında bariyerle eşzamanlı bir gürültü
  isteğiyle yapılır. Gürültü isteğinin kendi sayısı o şemada > 0'dır.
- **AC-14.** **Var eşleri (aynı düzenek, aynı koşu).** B01 `vehicle_reference` > 0, S01 `dealership` > 0,
  P01 `content` > 0, G05 `dealership` > 0, *(delta N3)* geçerli SSS oluşturma `201` ve `content` > 0, ve H1'in geçerli gövdeli eşi (eski sürüm, geçerli metin →
  `409`) `content` > 0. Bunlar iki katmanda da ölçülür.
- **AC-15.** `SemaSayaci` `content.` önekli komutu `content` şemasına sınıflar. `SemaSayaciTests`'te bir
  `content` satırı > 0 sayılır. Hiçbir şemaya uymayan satır bugünkü gibi kırmızıdır. *(B4)* `Onek()`'in
  deseni `Semalar`'dan kurulur. `SemaSayaciTests`'te `Semalar`'daki her ad için bir satır sınıflanır;
  liste ile desen ayrı yaşayamaz (S30).

**İç sıra (R3, R4, D3)**

- **AC-16.** U1, U2 ve U3'te var olmayan hedefle:
  - kanonik ad boş + kapalı dil → `canonical_name_required` (B12 deseni);
  - tek girdide kapalı dil + NUL değer → `locale_not_enabled`;
  - `{en: 300 karakter, tr: "x\u0000"}` → `display_name_too_long` `displayNames.en`;
  - `{tr: "x\u0000", en: 300 karakter}` → `text.invalid_characters` `displayNames.tr`.

  Gövde sırası, iki yönü de ölçülür.
- **AC-17.** U4 ve U5'te var olmayan şube ya da eski sürümlü galeriyle kapalı dil + bozuk alan yalnız
  dil alanını döner (S05, G03 deseni). U6'da var olmayan sayfayla kapalı dil + `tr` başlık NUL iki alanı
  birlikte döner (P06 deseni). *AP-08 (PM onayı, 2026-12-02):* yansıtmadan bağımsız ölçü (PM şartı 1): bu üç çiftte alan **sayısı**
  ve yansıtma taşımayan alanlar sınanır (S05/G03'te `phone`/`commercialName` yok, P06'da `tr.title`), yansıtılan
  anahtarın kendisi değil. Başka satırlarda yalnız durum + `errorCode` + VAR eşi. `0037` bu çiftlerin alan sayısını
  değiştirirse onun "Bilerek değişecek" listesine girerler.
- **AC-18.** U6 ve U7'de aşama 2 ↔ aşama 4 iki yönde ölçülür:
  - yayındaki dilde başlık boş + gövde NUL → yalnız `tr.body` (AC-6);
  - aynı istek gövde düzeltilerek → yalnız `tr.title=content.field_required`;
  - yayındaki dilde başlık boş + slug başka sayfanınki → yalnız `tr.title` (slug tekilliği zorunluluktan
    sonra).

**Tek kaynak (D4, D7)**

- **AC-19.** `Gallery.ValidateProfile` birim testleri:
  - bugünkü `Gallery.UpdateProfile` kod/alan çiftlerinin her biri (unvan boş, unvan uzun, vergi uzun,
    sicil uzun, görünen ad uzun, varsayılan dilde ad yok, bilinmeyen sosyal platform);
  - aynı `FieldErrors`'ı döner;
  - `UpdateProfile` aynı girdide aynı hatayı döner (Dealership.Tests).
- **AC-20.** Architecture testi, Roslyn, sabit dosya listesi (D7, CLARIFY B3):
  - (i) `GalleryCommands.cs`'te (bütün dosya) `Gallery`'ye nitelikli `ValidateProfile(` çağrısı var ve
    `ValidateProfile` adlı yöntem/yerel işlev bildirimi yok;
  - (ii) `Gallery.cs`'te `ValidateProfile(` çağrısı `UpdateProfile` gövdesinde;
  - (iii) `GalleryCommands.cs`'te altı profil hata sabitinden hiçbiri `IdentifierName` olarak geçmez;
  - (iv) `GalleryCommands.cs`'te D7'nin dize sabitleri yok;
  - *var eşi:* aynı tarayıcı `Gallery.cs`'te altı sabiti ve üç alan adı dizesini bulur. Tam nitelikli çağrı
    biçimi (i)'yi geçirir (testin kendi kontrol satırı, kaynak metin sabitiyle);
  - liste testte sabit bir dizi olarak yazılır ve dosya yoksa test kırmızıdır (yol değişikliğinde
    sessiz yeşil yok).

**Sınır ve belge**

- **AC-21.** `tests/Host.Tests/AracYazmaSirasiTests.cs` uygulama PR'ında değişmez:
  `git diff --quiet origin/main...HEAD -- tests/Host.Tests/AracYazmaSirasiTests.cs`. `0035`'in bütün Host
  testleri (04. satır dahil) yeşildir.
- **AC-22.** § Context "Bugünkü testler" listesindeki dosyalar uygulama PR'ında değişmez ve yeşildir:
  `tests/Host.Tests/{MarkaModelZinciriTests,GaleriYonetimiZinciriTests,CalismaSaatleriZinciriTests,OzelGunZinciriTests,SosyalHesapZinciriTests,AnaSayfaMetinleriZinciriTests,AlanAyariZinciriTests}.cs`,
  `tests/Dealership.Tests/Integration/SubeYonetimiKomutTests.cs`,
  `tests/Content.Tests/Integration/{SayfaYasamTests,IzinMetniSurumuTests,AnaSayfaMetinleriTests}.cs`,
  `tests/VehicleReference.Tests/{MarkaYonetimiTests,ModelYonetimiTests}.cs`. Ölçü:
  `git diff --quiet origin/main...HEAD -- <bu yollar>` (çıkış 0) ve takımların yeşil koşusu.
- **AC-23.** `docs/conventions.md` § 5'te:
  - "Bilinen istisnalar" alt maddesi yoktur;
  - kural maddesi "sürüm" sözcüğünü aşama 3'te taşır;
  - R4'ün cümlesi vardır;
  - kaynak satırı `0036 / D1–D3`'ü anar.
  Ölçü: QA 2 okur ve `grep -c 'Bilinen istisnalar' docs/conventions.md` 0'dır.
- **AC-24.** `frontend/` uygulama PR'ında değişmez (`git diff --quiet origin/main...HEAD -- frontend/`).
- **AC-25.** *(D4 şube.)* Yapılandırmadan kaldırılmış bir dilde kayıtlı adı olan şube, etkin dillerle
  geçerli bir kaydetmeden sonra o dildeki adını korur (`0020` `KeepDisabled` davranışı). Ölçü: Dealership
  entegrasyon testi, etkin dil listesi değiştirilmiş seçeneklerle.

- **AC-26.** *(Şart (c), D4'ün ikinci geçişi hata üretir.)* Var olan bir şubenin kayıtlı `names`
  JSONB'sine SQL ile etkin olmayan bir dilde (`de`) 121 karakterlik ad yazılır. Bu, bugün geçersiz bir
  değerdir (`DealershipLimits.BranchName` = 120); `LocalizedTextStorage` biçiminde.
  - (i) Doğru sürüm + etkin dillerde geçerli gövde → `422 dealership.validation_failed`,
    `fields=name.de`, `name.de=branch.name_too_long`. Bugünkü yanıtla aynı: bugün `ParseAsync`
    birleştirilmiş haritayı doğruluyor (`BranchCommands.cs:236-260`). Aynı kayıt + **eski sürüm** →
    `409 concurrency.lost`: hata aşama 4'te, sürümden sonra.
  - (ii) Galeri için aynısı: kayıtlı görünen adlara `de` 121 karakter → doğru sürüm `422`,
    `fields=displayName.de`, `gallery.display_name_too_long`; eski sürüm `409`. Kayıt `finally`'de geri
    alınır (tekil satır, sınıfın öbür testleri).
  - (iii) *(CLARIFY B1)* Aynı kayıtlı geçersiz `de` adıyla **kapatılmış** şube + doğru sürüm + geçerli gövde →
    `409 branch.closed_read_only`, bugünkü gibi (`BranchCommands.cs:88`, `:95`'ten önce; kapalılık ikinci
    geçişten önce, D2).
  - *Var eşi:* `de` 120 karakter (geçerli) → doğru sürümle `200`, `de` adı korunur (AC-25 ile aynı ölçü).
    S10b ve S28'de bu satır yeşil kalır, yalnız (i)/(ii) kırmızıya döner. S10c (birleştirme düşer) eşi
    kırmızıya çevirir (AC-25).
  - *AP-08 (PM onayı, 2026-12-02):* AC-25 ve AC-26 Dealership.Tests entegrasyon testidir; gerçek komuttan geçer (sürüm, `404`, kapalılık,
    iki geçiş; `Parse` doğrudan çağrılmaz) ve S10b/S10c/S28 onu kırmızıya çevirir (ölçüldü).
- **AC-27.** *(Şart (a).)* C4 tablosunun dayandığı vitest dosyaları uygulama PR'ında değişmez ve yeşildir:
  `referenceForm.test.ts`, `MarkaPaneli.test.tsx`, `GaleriPaneli.test.tsx`, `SubeFormuDogrulama.test.tsx`,
  `IcerikPaneli.test.tsx` ve `AnaSayfaMetinleriPaneli.test.tsx`. AC-24'ün `frontend/` diff ölçüsü bunu
  kapsar; ayrıca yazıldı çünkü C4'ün iddiası bu testlere dayanıyor.
- **AC-28.** *(U13, D10 eki, PM onayı 2026-12-02.)* Sistem sayfası (`about`) + eski sürüm ile silme `409
  concurrency.lost` döner ve sayfa durur. Sistem sayfası + doğru sürüm bugünkü gibi `422
  content.system_page_not_deletable` döner (`SayfaYasamTests.cs:262-273` değişmez). Var olmayan sayfa
  `404` döner.

### Sabotaj kataloğu (D5 matrisi, AC-13 sayacı, AC-20 taraması)

Her biçim geçici bir commit'te ya da proje dışı bir klasörde uygulanır, `git diff` ile uygulandığı
doğrulanır ve ilgili test koşturulup **kırmızı** beklenir (`negatif-kanit-sabotaj` dersi). Var eşleri
(AC-11, AC-14, AC-26'nın var eşi ve AC-20'nin `Gallery.cs` eşi) her sabotajda yeşil kalmalı. Kalmıyorsa
sabotaj yanlış yeri bozmuştur. *(CLARIFY B2)* **Bilerek istisnalar:** S5 ve S14 AC-11'i kırmızıya çevirir
(sabotajın hedefi o satır). S13 AC-20'nin `Gallery.cs` (ii) parçasını kırmızıya çevirir. S10c AC-26'nın var
eşini kırmızıya çevirir. *AP-08 (PM onayı, 2026-12-02):* S15 AC-11'in P10 satırını kırmızıya çevirir: zorunluluğu aşama 2
listesine çekmek onu sürümün de önüne alır, P10 (eski sürüm + yayında + başlık boş) `409` yerine `422 field_required`
alır. P10 tam bu sırayı sabitleyen satırdır; sabotajın yanlış yeri bozması değil, doğrudan sonucudur.

| # | Sabotaj | Kırmızıya döndürmesi gereken |
|---|---|---|
| S1 | U1'de kanonik ad denetimi okumadan sonraya geri taşınır | AC-1 (B02, B05), AC-13 |
| S2 | U1'de yalnız görünen adlar okumadan sonraya taşınır, kanonik ad önde kalır | AC-1 (B04), AC-16 |
| S3 | U1'de doğrulama okumanın ve `404`'ün **arkasında**, sürüm karşılaştırmasının önünde kalır | AC-1 (B02–B04: `404`), AC-13 (`vehicle_reference` > 0) |
| S4 | U2'de marka değişmezliği sürümden önceye geri konur | AC-2 (M04) |
| S5 | U2'de boş marka kimliği gövde kuralı yapılır (`brandId == Guid.Empty` → `brand_immutable`, okumadan önce) | AC-11 (YOK + `Guid.Empty` + geçerli ad satırı `404` yerine `422` alır) |
| S6 | U3'te marka varlığı kanonik addan önce | AC-3, AC-13 |
| S7 | U4'te `ParseAsync` bölünmez, `Precheck`'ten sonra kalır | AC-4, AC-13 |
| S8 | U4'te kapalılık denetimi alan kurallarından önceye | AC-4 (kapalı + telefon satırı) |
| S9 | U4'te dil süzgeci alan kurallarıyla birleştirilir (bastırma kalkar) | AC-17 (S05 deseni) |
| S9b | *(B11)* U5'te dil süzgeci profil kurallarıyla birleştirilir | AC-17 (G03 deseni) |
| S10 | U4'te birinci `BranchDraft.Parse` çağrısı silinir, yalnız okumadan sonraki kalır | AC-4, AC-13 |
| S10b | U4'te ikinci `Parse` geçişi atlanır; birleştirme (`KeepDisabled`) korunur, birinci geçişin taslağına birleştirilmiş adlar eklenir | yalnız AC-26 (i) (`200` döner); var eşi yeşil |
| S10c | U4'te birleştirme düşer: kaydedilen taslak süzülmüş haritadan | AC-25 ve AC-26'nın var eşi (etkin olmayan dildeki kayıtlı ad düşer) |
| S11 | U5'te `ValidateProfile` çağrısı sürümden sonraya | AC-5, AC-13 |
| S12 | U5'te kural komuta kopyalanır (`if (string.IsNullOrWhiteSpace(input.CommercialName)) errors.Add("commercialName", Gallery.CommercialNameRequired)`) | AC-20 |
| S13 | U5'te `UpdateProfile` kendi doğrulamasını kopyayla sürdürür, `ValidateProfile`'ı çağırmaz | AC-20 (`Gallery.cs` çağrısı yok) |
| S14 | U6'da tek doğrulayıcı korunur, yalnız okumadan önce çağrılır (zorunluluk için `page` yerine `null`) | AC-11 (P09 `field_required` kaybolur), AC-18 |
| S15 | U6'da zorunluluk aşama 2 listesine eklenir (hedef önceden okunur) | AC-6 (P08), AC-13 |
| S16 | U6'da slug tekilliği zorunluluktan önce | AC-18 (üçüncü satır) |
| S17 | U7'de doğrulama sürümden sonra kalır | AC-7, AC-13 |
| S18 | `Precheck`'te dil yine `404`'ten sonra | AC-8 (YOK satırları) |
| S19 | Yalnız U8 düzeltilir, U9–U11 eski `Precheck`'i kullanır | AC-8 |
| S20 | Sayaç süzgeci `TraceId` yerine zaman penceresiyle sayar | AC-13 (eşzamanlı gürültü aynı şemayı okuyor → her koşuda > 0) |
| S21 | `SemaSayaci.Semalar`'dan `content` çıkar | AC-15, AC-14 (P01 `content` sayılamaz → sınıflanamayan satır) |
| S22 | U6'nın başına EF dışı ham ADO komutu eklenir (`GetDbConnection().CreateCommand()`, `select 1 from content.pages`); EF günlüğü onu görmez | AC-13 (sürücü katmanı `content` > 0) |
| S23 | U12'de `Validate` okumadan sonra kalır | AC-9, AC-13 |
| S24 | Uçta "önce var mı" sorgusu (`AnyAsync` → `404`) eklenir, U1'de | AC-1 (B02–B04), AC-13 |
| S25 | Reddedilen istek sürümü artırır (`Version++` doğrulamadan önce) | AC-12 |
| S26 | D7 tarayıcısının dosya listesindeki yol yanlış yazılır (`Application/Gallery.cs`) | AC-20 (dosya yok → kırmızı) |
| S27 | Gövde eşi testinde VAR eşi gönderilmez, yalnız sabit beklenen kodla karşılaştırılır | AC-10'un kendi kontrolü: eş isteği yoksa test kırmızı (eş sayısı = satır sayısı) |
| S28 | U5'te ikinci geçiş silinir: `UpdateProfile` birleştirilmiş adları doğrulamadan yazar | AC-26 (ii) (`200` döner). *Not:* S13 ile ayrı: S13 kopyalamayı, S28 geçişin varlığını bozar |
| S29 | *(U13)* Sayfa silmede sistem sayfası denetimi sürümden önce kalır | AC-28 (sistem sayfası + eski sürüm `422` alır) |
| S30 | *(B4)* `Onek()` sabit listeye döner ve `content`'i içermez | AC-15 (`content` satırı sınıflanamaz), AC-14 |
| S31 | *(B5, U14)* SSS oluşturmada `NextPositionAsync` doğrulamadan önce kalır | AC-13 (U14 satırı `content` > 0) |
| Q1 | *(B3)* `GalleryCommands.cs`'e `using static …Domain.Gallery;` + çıplak `CommercialNameRequired` | AC-20 (iii) |
| Q2 | *(B3)* `using G = …Domain.Gallery;` + `G.TaxNumberTooLong` | AC-20 (iii) |
| Q3 | *(B3)* Tam nitelikli `CarGallery.Modules.Dealership.Domain.Gallery.CommercialNameRequired` | AC-20 (iii) |
| Q4 | *(B3)* `GalleryCommands.cs`'te yerel `ValidateProfile` işlevi (kopya kural) ve niteliksiz çağrısı | AC-20 (i) |
| Q5 | *(B3)* Kodu dize sabitiyle kopyalama: `errors.Add("commercialName", "gallery.commercial_name_required")` | AC-20 (iv) |
| O1 | *AP-08 (PM onayı, 2026-12-02):* *(QA 2)* U4'te kapalılık denetimi `Precheck`'in önüne | AC-11 (kapalı + eski + geçerli → `closed_read_only`) |
| O2b | *AP-08 (PM onayı, 2026-12-02):* *(QA 2)* U6'da slug tekilliği sürümün önüne (zorunluluk temizken) | AC-11 (eski + başka sayfanın slug'ı) |
| O3 | *AP-08 (PM onayı, 2026-12-02):* *(QA 2)* U7'de yayındaki dilde zorunluluk sürümün önüne | AC-11 (eski + yayında boş soru) |
| O4b | *AP-08 (PM onayı, 2026-12-02):* *(QA 2)* U8'de kayıtlı satırın zorunlu alanları `Precheck`'in önüne | AC-11 (U8 eski + `en`) |
| O5 | *AP-08 (PM onayı, 2026-12-02):* U4'te kısaltma tekilliği `Precheck`'in önüne (O2b'nin şube eşi) | AC-11 (eski + başka şubenin slug'ı) |
| O6 | *AP-08 (PM onayı, 2026-12-02):* U10'da kayıtlı satırın zorunlu alanları `Precheck`'in önüne (O4b'nin SSS eşi) | AC-11 (U10 eski + `en`) |

*AP-08 (PM onayı, 2026-12-02):* S3 eşdeğer yönde uygulanır: kısa mesafeli blok taşımasında `git diff` taşınanı ters gösterir ve koşucunun
işaret denetimi biçimi UYGULANMADI diye durdurur. Biçim "okuma ve `404` doğrulamanın önüne" diye yazılır; sonuç sırası
aynıdır (doğrulama okumanın ve `404`'ün arkasında, sürümün önünde). Koşucu her biçimi testten önce gerçek `git diff`'e
karşı da uygular (`--yalniz-uygula`).

### Ölçülemeyen (bilerek)

- U5'in ve U12'nin `404`'ü: tekil satır tohumla kurulur. Ürün yolunda yok; satırı silmek başka testlerin
  ortamını bozar.
- `branch.Update`'in savunma denetimleri (`Branch.cs:240-257`) `BranchDraft.Parse`'ın denetimleriyle
  aynıdır ve ondan sonra ulaşılamaz.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi.
      Sabotaj kataloğu komutuyla ve sonucuyla yazıldı. — 28/28; kriter → test tablosu #174 gövdesinde. Sabotaj kataloğu 45/45 (spec'in 39'u + QA 2 O1, O2b, O3, O4b + O5, O6), koşucunun öz denetimi ve `--yalniz-uygula` önce; eski kod kontrolü 59/59/0/0 (yeni altı satır 0/0/0/0).
- [x] <!-- DoD:T2 --> Görsel kanıt **yok**: arayüz değişmiyor (C4, AC-24). — `docs/evidence/` değişmedi; `frontend/` farkı boş (AC-24/27).
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`); D5 matrisi ve AC-13 sayacı dahil. — Host 1227 (YonetimYazmaSirasiTests 111), Dealership 301 (AC-25/26 gerçek komutla), Content 174, VehicleReference 71 ve öbür takımlar yeşil; sürücü günlüğü raporu `kurulu iz 0, saklanan kayıt 0`.
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok; AC-20 taraması dahil. — Architecture 339 (AC-20 tek kaynak taraması, takma ad ve `using static` çözümüyle); kapanış commit'inde yeniden koşuldu.
- [x] <!-- DoD:T5 --> Yeni migration **yok** (C5). — yok.
- [x] <!-- DoD:T6 --> Çeviri anahtarı **yok**: kod ve metin değişmiyor (C3). — yok.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok**. — yok.
- [x] <!-- DoD:T8 --> Mimari karar **yok**; `docs/conventions.md` § 5 D8 ile güncellendi. — `docs/conventions.md` § 5: sıra kuralı istisnasız, "Bilinen istisnalar" silindi (AC-23 grep 0).
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). — son head `c8e8cd7`: CI 46827165314 + Performans 46827165315, deneme 1/2/3 altısı yeşil; tek yapıt backend-test-results. `456d3f1`'deki döngü QA 2 düzeltmesi için durduruldu.
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2 iki tur: @456d3f1 3 gerçek (BULGU-1 sürüm ↔ hedefe bağlı sırası dört uçta ölçülmüyordu, BULGU-2 AC-20 yanlış kırmızısı, BULGU-3 AP-08 spec'te eksik) + 1 gürültü, 2 Bedel notu; @c8e8cd7 yeniden denetim temiz.
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. — karşılanmayan kriter yok. Ölçülemeyen: U5/U12 `404`'ü ve `branch.Update` savunma denetimleri (spec'te yazılı). Gözlem `0037`'ye: liste gövdesinin `fields` özet üyesi (#173 ile spec'e girdi).
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-12-02, `19ce47c`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 19ce47c^:specs/0036-yonetim-yazma-hata-sirasi.md` → var; #170 → `004b9be`. |
| **Kriter sayısı: önce → bugün** | 25 → 28 | Spec PR'ında 25 → PM şartları (a)–(d) ile 28 (AC-26–28, U13); CLARIFY (U14 dahil) ve QA 2 (AC-11'e altı satır) mevcut kriterleri genişletti. |
| **Spec revizyon sayısı** | 4 | CLARIFY (QA 1, B1–B11) + delta (N1–N3) + uygulamada iki AP-08 turu: S15 → P10 istisnası · QA 2 sonrası (S3 biçimi, KeepDisabled kopyası, AC-17 yapısal kısıtı, AC-25/26 yeri, AC-11 satırları, O1–O6, D7 Bedel). |
| **Düzeltme turu sayısı** | 1 | QA 2 tek tur (BULGU-1…3); yeniden denetim temiz. |
| **Dış bulgu (gerçek/gürültü)** | 3 / 1 | BULGU-1 "sürüm hedefe bağlı kuralın önünde" dört uçta (U4 kapalı, U6 slug, U7, U8) ölçülmüyordu — kod doğruydu, matris körüydü; BULGU-2 AC-20 takma ad/`using static` yanlış kırmızısı; BULGU-3 AP-08 maddeleri spec'te eksikti. Gürültü: S10c'nin AC-26 (i) kırmızısı listede yok (PR'da yazılıydı). Ayrıca 2 Bedel notu. |
| **Uygulama içi bulgu** | 5 | Yansıtmadan bağımsız satırlar yalnız durum+kod ölçüyordu, S9/S9b yeşil kalırdı (AC-17 yapısal kısıtı) · liste gövdesinin `fields` özet üyesi anahtarı yansıtıyor (`0037` AP-08 #173) · S15 zorunluluğu sürümün önüne de alıyor (P10 istisnası) · kısa blok taşımasında `git diff` yönü işaret denetimini düşürdü (S3, `--yalniz-uygula`) · kapalı şube satırları ana şubenin slug'ıyla gizli ikinci hata taşıyordu (O5 gösterdi). |
| **Regresyon sayısı** | 0 | Değişen eski test yok; AC-21/22/24 farkları boş. |
| **Kaçan hata** | **izleniyor** | Merge 2026-12-02 (`19ce47c`). |

**Bu spec'ten çıkarılan ders:**

1. **Komşu iki aşamanın sırası, yalnız o ikisinin çatıştığı satırla ölçülür.** Hedefe bağlı her satır doğru
   sürümle, tek eski sürüm satırı da yalnız bir uçla kurulmuştu; dört uçta "sürüm → hedefe bağlı" sırası
   tersine çevrilse de matris yeşil kalıyordu (BULGU-1). Her aşama çifti için her uçta, yalnız o iki
   aşamanın hatasını taşıyan bir satır olmalı.
2. **Bağımsızlık ölçüyü kör etmemeli.** Yansıtmadan bağımsız satırlar yalnız durum + kod ölçünce, alan
   kurallarını dil süzgecine karıştıran sabotaj yeşil kalırdı. Ad sabitlemeden yapı (alan sayısı, olmaması
   gereken alan) yine ölçülür.
3. **Test satırı, iddia ettiğinden fazla hata taşımamalı.** Kapalı şube satırları ana şubenin slug'ını
   göndererek gizli ikinci bir hedefe bağlı hata taşıyordu; yalnız ilgili sabotaj (O5) bunu gösterdi.
4. **Sabotajın uygulandığı, farkın kendisiyle kanıtlanır.** Kısa mesafeli blok taşıması `git diff`'te ters
   yönde göründü, işaret denetimi biçimi UYGULANMADI diye durdurdu — sabotajsız yeşil olmadı.
