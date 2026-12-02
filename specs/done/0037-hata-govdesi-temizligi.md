# 0037 — Hata gövdesi temizliği: ayrılmış üyeler, istemci anahtarı, renk ↔ başlık sırası

| | |
|---|---|
| **Durum** | Tamamlandı (2026-12-02) — kararlar ve kriterler #171 → `003b703` + AP-08 #173 → `de49d15`, uygulama #176 → `55babc1` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `BuildingBlocks` (yeni `ProblemBody`; `TextRule.FieldKey`/`KeyOr` kalkar) · sekiz problem yazıcısı (`Identity`, `Leads`, `Content`, `VehicleReference`, `VehicleCatalog`, `Dealership`, `Notifications`, `Media`) · anahtar yansıtan sekiz site (`VehicleReference`, `Dealership` ×3, `Content` ×2, `VehicleCatalog` ×2, `Media`) · `Host.Tests`, `Architecture.Tests`, modül test projeleri · `docs/conventions.md` § 5 |
| **Bağımlı spec'ler** | `0036` (#170; AC-10 gövde eşi), `0035` (matris 04/20.04 satırı, AC-24/25 işaret yöntemi, BULGU-5), `0029` (QA 2 BULGU-4: `IsCleanKey`; D5, D10, AC-41), `0024` (AC-16), `0025` (AC-18, AC-70), `0012a` (AC-14), `0022` (dil süzgeci) |
| **Karar bekliyor** | yok — D1–D8 Proje Yöneticisi kararı (2026-12-02); şartlar (a)–(d) AC-1, AC-17, AC-18, § Context envanteri ve S4–S11'de; AP-08 (2026-12-02) `fields` özeti: K12, AC-5, AC-7, D5 Bedel'i, S27–S28. Sahibe soru yok. |

> **Kaynak:** Proje Yöneticisi kararı (2026-12-01): `0036`'nın madde 3'ü ayrı kart. Kaynağı `0035` QA 2 BULGU-5
> (önceden var). Ölçüm `0036`'nın sondasında yapıldı (`3d2e993`, geçici Host.Tests, commit edilmedi). Panel
> ölçümü bu kartta, `5519656` üzerinde kod okumasıyla yapıldı. Sıra: `0036` → **`0037`** → useRetryFocus →
> hero font CLS → bakım. Sözleşme kırığı yüzünden acil, ama `0036`'nın önüne geçmez.
>
> **Onay (Proje Yöneticisi kararı, 2026-12-02):** D1–D8 onaylandı. D3 ("yalnız tanınan küme") doğru seçim; eski
> kararların değişmesi (`0024` AC-16, `0025` AC-18/70, `0012a` AC-14) Bedel olarak kabul. Dört şart:
> - (a) Düşen ayrılmış adlı parametre tamamen sessiz olmaz: hata kodu ve parametre **adı** ile bir Warning
>   satırı, değer asla → D1a, AC-1, AC-17.
> - (b) Uygulama `0036` merge edildikten sonra, onun üstünde başlar. `0036` testleri yansıtmadan bağımsız
>   yazılır (PM'in DEV'e plan şartı): `YonetimYazmaSirasiTests` bu kartta değişmez ve yeşil → AC-18.
> - (c) İstemci anahtarının bir `Error` parametresine ulaştığı her yerin tam envanteri, dosya:satır ve
>   bulma yöntemiyle (grep deseni + pozitif kontrol); her satıra bir D5 matris satırı → § Context
>   "Envanter", AC-5. QA 1 CLARIFY'da bir genişletme turu alır; sonra kaçanlar D5 Bedel'ine.
> - (d) Her yazıcı testi için bir sabotaj: yazıcı `ProblemBody`'yi atlar (eski `foreach`), yalnız o
>   yazıcının testinde ve D2'de kırmızı → S4–S11.
>
> **CLARIFY (QA 1 @`769b81f`, 1/4/4; Proje Yöneticisi kararı 2026-12-02, hepsi uygulanır):**
> - B1 (engelleyici): Media `status` adlı parametreyi **bugün** yazıyor (beş yer) ve `409` yanıtının sayısal
>   `status`'unu eziyor → seçenek (a): parametre `assetStatus` olur (D9), AC-19, T10; Context/D1a/Ölçülemeyen
>   düzeltildi; C7 panel kanıtı.
> - B2: D2 dosyaları `"errorCode"` dize sabitiyle seçer (15 + `ProblemBody.cs`).
> - B3 (tek genişletme turu): `ProblemBody`'de genel `about:blank` sabiti yok; yazıcı `Parameters`'a hiç
>   erişmez; başlatıcı biçimi `[k] = v` de taranır; `TypedResults.Problem`/`Results.Problem`/`ValidationProblem`
>   `src/Modules`'te yasak.
> - B4: listenin sırası korunur (önce bütün diller, sonra girdi başına metin → uzunluk), renk ona uyar; R4
>   düzeltildi, AC-10/11'e `{tr:"B\u0000", ISARET:"x"}`.
> - B5: ara katman `UseExceptionHandler`'ın hemen arkasında, `next()` sonrası `finally`'de; AC-17'nin ucu
>   boru hattına nasıl girer yazıldı; alt `Activity` Bedel'de; AC-1 `Activity` başlatır.
> - B6–B9: AC-6 var eşi, AC-1'de `Status`, D5 Bedel'inde `errors.Add(` adı, S11.
>
> **PM şartları (bölünme kararında):**
> - Problem yazıcısında istemciden gelen parametre ayrılmış üyeleri (`type`/`title`/`status`/`detail`/
>   `instance`/`errorCode`/`traceId`) asla ezmez. Sekiz yazıcının hepsi, tek düzeltme ya da kapıyla;
>   her yazıcıya sabotaj eşi → D1, D2, AC-1–AC-4.
> - Yansıtma: anahtarı sınırlamak/biçimlendirmek mi, hiç yansıtmamak mı? Panel `field`/`locale`'den ne
>   kullanıyor, ölç; denetim karakteri asla ham dönmez → D3, § Context "Panel ne kullanıyor", AC-5–AC-9.
> - Renk ↔ başlık tek sıra → D4, AC-10–AC-11.
> - `0035` matrisinin 04. satırı burada değişir ve "Bilerek değişecek eski testler"de → T1.
> - `0036` O2 (yeri olmayan alanın hatası basılmıyor) bu kartın "panel ne kullanıyor" ölçüsüne girdi → X3.

---

## Intent

Panelin her ekranı sunucudan gelen hatayı aynı biçimde okuyor: bir hata kodu, bir durum ve hangi alanın
yanlış olduğu. Bugün bir ekranda bu biçim bozulabiliyor. İstemci dil kodu olarak "status" gönderirse
yanıtın durum alanı bir yazıya dönüşüyor, "errorCode" gönderirse hata kodunun kendisi değişiyor. Başka
yerlerde istemcinin uydurduğu bir anahtar, uzunluğu ne olursa olsun, yanıtta aynen geri dönüyor; araç
renginde görünmez denetim karakterleri bile geri dönüyor. Aynı yanlış girdi rengin ve başlığın
alanlarında farklı sırayla denetlendiği için farklı hata alıyor. Bu kart hata yanıtının biçimini
istemciden korur: yanıt yalnız sunucunun tanıdığı adları taşır ve aynı türden alanlar aynı sırayla
denetlenir. Panelin bugün gösterdiği hiçbir şey değişmez; ölçüldü.

---

## Requirements

- **R1.** Bütün problem yanıtlarında ayrılmış üyeler (`type`, `title`, `status`, `detail`, `instance`,
  `errorCode`, `traceId`) yalnız yazıcının kendi değerini taşır. Bir hata parametresi bu adlardan birini
  taşırsa parametre yanıta **yazılmaz**.
- **R2.** Hata yanıtı (`field`, `fields` listesi, alan başına anahtar ve `locale` parametresi) istemciden
  gelen bir **anahtarı** (dil kodu, gün, sosyal platform, opsiyonel alan anahtarı) yalnız anahtar
  sunucunun **tanıdığı kümenin** üyesiyse taşır:
  - etkin diller;
  - yedi gün kodu;
  - bilinen sosyal platformlar;
  - alan defteri.

  Kümede olmayan anahtar yerine alanın **temel adı** yazılır (`displayNames`, `name`, `address`,
  `displayName`, `socialLinks`, `openingHours`, `locales`, `optionalValues`). `locale` parametresi o zaman
  hiç yazılmaz. Hata kodu değişmez.
- **R3.** Aynı temel ada düşen birden çok tanınmayan anahtar listede **tek** girdi olur (ilk hatanın kodu).
- **R4.** Araç rengi ve ilan başlığı/açıklaması aynı sırayla denetlenir, **ilan metninin bugünkü sırasıyla**
  (`VehicleWriteRules.cs:264-289`): önce bütün anahtarların dil etkinliği, sonra girdiler gövde sırasıyla ve
  girdi içinde metin kuralı → uzunluk. Renkte bundan sonra "en az bir dolu değer" denetlenir. İlan metninin
  davranışı değişmez; değişen rengin sırası.
- **R5.** `docs/conventions.md` § 5 R1 ve R2'yi kural olarak taşır.

---

## Constraints

### Uyulması zorunlu

- **C1.** Hata kodları ve HTTP durumları değişmez. Değişen yalnız R2'nin alan anahtarı ve R4'ün sırası.
  *AP-08 (PM onayı, 2026-12-02):* bilinen istisna R4'ün kendisidir: AC-5/AC-6 matrisinin K10 (renk) satırları
  `text.invalid_characters` yerine `vehicle.locale_not_enabled` döner (dil artık metin kuralından önce); AC-10'un
  1. ve 4. satırlarıyla aynı değişiklik.
- **C2.** Panel değişmez (`frontend/` diff boş). Ölçüldü: panel tanınmayan anahtarı hiçbir yerde
  kullanmıyor (§ Context).
- **C3.** Tanınan anahtarın yanıtı değişmez. `displayNames.en`, `name.tr`, `socialLinks.instagram`,
  `openingHours.monday`, `tr.title`, `damage_record_amount` ve renkte `locale: tr` bugünkü gibi döner
  (var eşleri, AC-7).
- **C4.** Bağlama hatasının gövdesi (`BindingErrorHandler`, `0029` D8–D10) ve sabit gövdeli kapılar
  (kimlik kapıları, hız sınırları) değişmez. Parametre yazmıyorlar (D2 listesi).
- **C5.** Migration yok.
- **C7.** *(CLARIFY B1, panel kanıtı)* Panel medya ve logo hatalarında yalnız `errorCode`'u okuyor:
  `MediaAssetCard.tsx:87-89` (alt metin), `:105-107` (yeniden deneme), `GalleryLogoSection.tsx:96-99`.
  Gövdedeki `status` adlı parametre hiçbir yerde okunmuyor; D9'un yeniden adlandırması panelde değişiklik
  istemez.
- **C6.** `0036`'nın AC-10'u (gövde eşi) yeşil kalır. O ölçü yanıtı VAR eşiyle karşılaştırıyor ve R2'den
  bağımsızdır.

### KAPSAM DIŞI

- **X1.** Renk uzunluk hatasına `locale` parametresi eklemek. Bugün `vehicle.text_too_long` renkte
  `field=color` taşıyor, `locale` taşımıyor; başlıkta taşıyor. *Neden:* yeni parametre, panelin
  `errorKeyFor`'unu (`VehicleEditPage.tsx:227-232`) etkiler. Ayrı karar.
- **X2.** Hata gövdesini `ProblemDetails` tipine taşımak ya da `title`/`detail` eklemek. *Neden:* `0006`
  ve `CatalogProblems` yorumu (`VehicleAdminEndpoints.cs:510-512`) bilerek yazmıyor.
- **X3.** `0036` O2: ekranda yeri olmayan alanın hatası hiçbir yerde basılmıyor. Bu kart onu
  **düzeltmez**: R2'nin temel adı da (`name`, `locales`, `socialLinks`) ekranda işlenmiyor, tanınmayan
  anahtarla aynı. *Neden:* panel değişikliği; PM'in açacağı panel formları kartı (O1, O3 ile). Bu kartın
  ölçümü o karta girdi olarak yazıldı (§ Context, son satır).
- **X4.** Günlükte istemci anahtarı. Bugün komutlar anahtarı günlüğe yazmıyor (`0035` AC-25 yöntemi). AC-8
  bunu korur, yeni bir günlük kuralı eklemez.

---

## Context

### Ölçüm (`3d2e993`, gerçek istek; `0036` sondası)

**Ayrılmış üye ezilmesi.** Sayfa kaydetme (`PUT /api/admin/content/pages/{id}`), dil kodu = ad:

| Dil kodu | Yanıt |
|---|---|
| `status` | `{"type":"about:blank","status":"content.locale_not_enabled","errorCode":"content.validation_failed","fields":"status"}` |
| `type` | `"type":"content.locale_not_enabled"` |
| `errorCode` | `"errorCode":"content.locale_not_enabled"` (`validation_failed` kayboldu) |
| `traceId`, `title` | o adla bir üye eklendi |
| `fields` | `"fields":"fields"`. `FieldErrors.ToError` sözlük başlatıcısı aynı anahtarı ezdi (`FieldErrors.cs`) |

Aynı sonuç SSS kaydetme, sayfa yayınla ve `PUT /home`'da (`status`). Neden: Content `fields` anahtarını
**öneksiz** dil kodu olarak yazıyor (`TextRule.KeyOr(locale, "locales")`, `ContentCommands.cs:351`, `:373`,
`:473`; `HomeTextCommands.cs:82`). Yazıcı da parametreleri ayrılmış üyelerden **sonra** yazıyor
(`ContentEndpoints.cs:203-213`).

**Sekiz yazıcı, aynı desen** (`body[parameter.Key] = parameter.Value;`, ayrılmış üyelerden sonra):

| Yazıcı | Yer |
|---|---|
| `IdentityProblems.From` | `IdentityProblems.cs:25-66` |
| `LeadProblems.From` | `LeadProblems.cs:25-48` |
| `ContentProblems.From` | `ContentEndpoints.cs:191-215` |
| `ReferenceProblems.From` | `ReferenceAdminEndpoints.cs:110-132` |
| `CatalogProblems.From` | `VehicleAdminEndpoints.cs:514-560` |
| `DealershipProblems.From` | `DealershipAdminEndpoints.cs:223-249` |
| `NewsletterProblems.From` | `NewsletterProblems.cs:22-43` |
| `MediaProblems.From` | `MediaProblems.cs:20-50` |

İstemcinin seçtiği adla bugün yalnız Content ulaşılabilir; öbürlerinin anahtarları önekli (`name.<dil>`) ya
da sabit. *(CLARIFY B1)* **Ama Media ayrılmış adlı parametreyi kodun kendisiyle yazıyor:** `status`
(`RetryMediaAssetCommand.cs:38`; `MediaAsset.cs:109`, `:126`, `:154`, `:177`). Hazır bir varlığı yeniden
denemek bugün `409` döner ve gövdedeki `"status":"ready"` sayısal `status`'u ezer. Ezen değer istemcinin
değil sunucunun, ama sözleşme kırığı aynı (D9). `"errorCode"` yazan öbür yedi dosya sabit gövde yazıyor,
parametre yazmıyor (D2 listesi).

**Yansıtma** (temiz ama tanınmayan anahtar; `TextRule.IsCleanKey` uzunluk sınırı koymuyor):

| Site | Yer | Örnek yanıt |
|---|---|---|
| Marka/model görünen ad | `ReferenceCommands.cs:47` (`FieldKey`) | `field=displayNames.ISARET0036DIL`; 300 `k` aynen |
| Şube ad/adres, galeri görünen ad | `DealershipLocales.cs:33` (`FieldKey`) | `"name.ISARET0036DIL":"dealership.locale_not_enabled"` |
| Galeri sosyal hesap | `Gallery.cs:194` (`FieldKey`) | `"socialLinks.ISARET0036AG":"gallery.social_platform_unknown"` |
| Şube çalışma saatleri | `OpeningHours.cs:74` (`FieldKey`) | `"openingHours.ISARET0036GUN":"opening_hours.unknown_day"` |
| Sayfa, SSS, yayın, ana sayfa | `ContentCommands.cs:351`, `:373`, `:473`; `HomeTextCommands.cs:82` (`KeyOr`) | `"ISARET0036DIL":"content.locale_not_enabled"`; 300 `k` aynen |
| Araç opsiyonel alan | `UpdateVehicleCommand.cs:316` (`KeyOr`) | `field=isaret0036alan`; 300 `k` aynen |
| **Araç rengi (düzenleme ve kayıt)** | `VehicleWriteRules.cs:45-50` (`LocalizedError(..., code)`, **temizlenmeden**) | `"locale":"ISARET\u0001"` (denetim karakteri ham); 300 `k` aynen |
| Medya alt metni | `SetAltTextCommand.cs:47-51` (`KeyOr`) | `"locale":"ISARET0036DIL"` |

### Envanter: istemci anahtarının `Error` parametresine ulaştığı yerler (şart (c), `5519656`)

**Yöntem.** İki `grep` (BSD `grep -E`, `src/`, `obj/` ve migration'lar hariç). Her eşleşme kaynağına kadar
okundu:
- tek satır: `Error\.With\([^)]*"(field|locale)", *[^")]|errors\.Add\([^"]|FieldErrors\.Single\([^"]|LocalizedError\(|\["(field|locale)"\] *= *[^"]|FieldKey\(|KeyOr\(`;
- satıra bölünmüş çağrı: `"(field|locale)",[^"]*$|^\s*"(field|locale)",|\["locale"\]`.

**Pozitif kontrol:** ilk desen bilinen beş siteyi bulur: `VehicleWriteRules.cs:49` (ham renk) ve dört
`FieldKey` sitesi. İkincisi satıra bölünmüş `SetAltTextCommand.cs:51` ve `:67`'yi bulur. Eşleşme sayısı birincide 122,
ikincide 33 (`5519656`); hepsi aşağıdaki üç sınıftan birinde.

**İstemci anahtarı ulaşıyor** (R2 değişikliği; her satır AC-5'te bir matris satırı):

| # | Yer | Anahtar | Bugün | Sonra | AC-5 satırı |
|---|---|---|---|---|---|
| K1 | `ReferenceCommands.cs:47` → `:51` | görünen ad dil kodu | `displayNames.<k>` | `displayNames` | marka ekle/düzenle, model ekle/düzenle |
| K2 | `DealershipLocales.cs:33` | `names`/`addresses`/`displayNames` dil kodu | `name.<k>`, `address.<k>`, `displayName.<k>` | `name`, `address`, `displayName` | şube açma/düzenleme ×2, galeri |
| K3 | `Gallery.cs:194` → `:199` | sosyal platform kodu | `socialLinks.<k>` | `socialLinks` | galeri sosyal |
| K4 | `OpeningHours.cs:74` | gün kodu | `openingHours.<k>` | `openingHours` | şube çalışma saati |
| K5 | `ContentCommands.cs:351` (`Precheck`) | yayınla/geri çek dili | `<k>` | `locale` | sayfa ve SSS yayınla/geri çek |
| K6 | `ContentCommands.cs:373` | sayfa metni dili | `<k>` | `locales` | sayfa kaydet (ve oluştur) |
| K7 | `ContentCommands.cs:473` | SSS metni dili | `<k>` | `locales` | SSS kaydet (ve oluştur) |
| K8 | `HomeTextCommands.cs:82` | ana sayfa dili | `<k>` | `locales` | ana sayfa |
| K9 | `UpdateVehicleCommand.cs:316` | opsiyonel alan anahtarı (defterde yok) | `field=<k>` | `optionalValues` | araç düzenleme opsiyonel |
| K10 | `VehicleWriteRules.cs:49` (`LocalizedError(…, code)`) | renk dil kodu, **temizlenmeden** | `locale=<k>` | `locale` yok (D4: dil önce) | araç düzenleme ve kayıt rengi |
| K11 | `SetAltTextCommand.cs:51` | alt metin dil kodu | `locale=<k>` (temiz değilse `""`) | `locale` yok | medya alt metni |
| K12 | *AP-08 (PM onayı, 2026-12-02):* `FieldErrors.ToError`: `Dealership/Domain/FieldErrors.cs:29`, `Content/Application/FieldErrors.cs:28` (`["fields"] = string.Join(',', errors.Keys)`) | K2–K8'in **ikinci çıkışı**: alan başına üyelerin adları virgüllü özet olarak | `fields` = `name.<k>,…` / `<k>,…` | özet temel adları taşır (`name`, `locales`, …). Ayrı düzeltme yok, anahtar kaynağında (K2–K8) değişince özet de değişir | AC-5'in liste biçimli her satırı (K2–K8) |

*AP-08 (PM onayı, 2026-12-02):* K12 iki `grep` deseninin hiçbiriyle bulunmadı: özet bir `Error.With`/`errors.Add`
değil. `"fields"` dize sabitiyle bulundu (`grep -rn '\["fields"\]' src`); pozitif kontrol: iki `FieldErrors` dosyası.
Aynı biçimli `["reasons"]` (`ListingErrors.cs:64`) sunucunun kodlarını taşır, aşağıdaki "istemci anahtarı değil"
sınıfındadır.

**Anahtar ulaşıyor ama yalnız tanındıktan sonra** (değişmez; AC-7 var eşleri bunları ölçer):
- `ContentCommands.cs:98-108`, `:243-248` (`Precheck`'ten sonra);
- `ContentCommands.cs:389-457`, `:487-516` (`IsEnabled`'dan sonra), `:597` (`SaveAsync`, doğrulanmış metinlerin slug alanı);
- `HomeTextCommands.cs:94`, `:98`;
- `UpdateVehicleCommand.cs:340`, `:374`, `:390`, `:410`, `:413`, `:447` (`VehicleFieldDefinitions.TryGet`'ten sonra;
  `KeyOr` silinince anahtar doğrudan yazılır);
- `VehicleWriteRules.cs:266`, `:277`, `:282` (başlık/açıklama; dil önce denetleniyor);
- `BranchDraft.cs:150`, `:154`; `Gallery.cs:105`, `:147`, `:153`, `:214` (süzülmüş `Locale` ya da bulunmuş
  platform);
- `OpeningHours.cs:86-138` (`Days`'ten);
- `SetAltTextCommand.cs:59`, `:67` (etkin dil).

**İstemci anahtarı değil** (sabit, yapılandırma ya da tamsayı):
- `BranchDraft.cs:64`, `:69` ve `Gallery.cs:113` (varsayılan dil, yapılandırma);
- `SpecialHours.cs:87-241` (dizi **indeksi**, tamsayı);
- `VehicleWriteRules.cs:120` (`alan`, sabit `VehicleFieldNames`), `:303`, `:324`, `CreateVehicleCommand.cs:186`
  (çağıranlar sabit);
- `ReferenceCommands.cs:33` ve `LeadErrors.cs:43` (yardımcı; çağıranlar sabit ad ya da K1);
- `MediaOptions.cs:248` (yapılandırma doğrulaması, istek değil);
- *AP-08 (PM onayı, 2026-12-02):* `ListingErrors.cs:64` `reasons` (yayın reddinin sunucu kodları);
- `BindingErrorHandler.cs:54` (gövde tipinden yürünen yol; sözlük anahtarı yazılmaz, `0029` D9);
- *AP-08 (PM onayı, 2026-12-02; R2'nin açıklaması):* **kayıtlı veriden gelen** dil anahtarı, `KeepDisabled` ile korunan
  etkin olmayan dil dahil. `BranchDraft.cs:150`, `:154` ve `Gallery.cs:147`, `:153` (`5519656`; `19ce47c`'de `:183`, `:189`)
  birleşik sözlüğü doğrular; anahtar istemciden değil kayıttan gelir ve `Locale` ile doğrulanmıştır. R2'nin "tanınan
  küme" şartı istemci anahtarına uygulanır, bu siteler **değişmez**. Eşi: `Dealership.Tests/Integration/IkinciGecisTests.cs:63`
  (`name.de`) ve `:117` (`displayName.de`) bugünkü gibi yeşil kalır.
- sorgu dizesi `locale`'ü (`ReferenceEndpoints.cs:56-82`, `VehicleAdminEndpoints.cs:167`, `:201`,
  `ShowcaseEndpoints.cs:127`, `BranchEndpoints.cs:38`, `PublicGalleryEndpoints.cs:31`): okuma uçları,
  `ResolveOrDefault` ile çözülüyor, hiçbir `Error`'a girmiyor.

**Bilinen sınır:** desenler `Error`'ı tek yardımcıdan geçmeden kuran bir yolu ya da parametre adını bir
değişkenden alan bir `Dictionary` kurulumunu (`new Error(code, sözlük)`) yalnız `LocalizedError` örneğinde
gördü. Başka biçim D5 Bedel'ine yazılır (PM kuralı: CLARIFY'da tek genişletme turu).

**Renk ↔ başlık sırası** (`VehicleWriteRules.cs:42-66` ↔ `:258-292`):
- Renk: bütün değerlere metin kuralı → bütün değerlere uzunluk → dil → "en az bir dolu".
- Başlık/açıklama: önce bütün dillerin etkinliği, sonra girdi başına metin → uzunluk.

| Gövde | Renk | Başlık |
|---|---|---|
| `{ISARET: "B\u0000"}` | `text.invalid_characters` `locale=ISARET` | `vehicle.locale_not_enabled` |
| `{en: 300 k, tr: "B\u0000"}` | `text.invalid_characters` `locale=tr` | `vehicle.text_too_long` `locale=en` |

### Panel ne kullanıyor (`5519656`, kod okuma; PM şartı)

| Ekran | Okunan | Yer | Tanınmayan anahtarla |
|---|---|---|---|
| Marka/model | `field` → `setErrors({[field]: …})`; yalnız `canonicalName` ve **etkin dillerin** `displayNames.<dil>`'i basılır | `referenceForm.ts:38-39`, `BrandEditPage.tsx:131`, `:191`, `DisplayNameFields.tsx:32`, `ModelSection.tsx:204`, `:230` | eşleşen alan yok, hiçbir yerde basılmaz (O2) |
| Şube, galeri | `fields` listesi → alan başına; basılan anahtarlar `name.<etkin dil>`, `address.<…>`, `displayName.<etkin dil>`, `socialLinks.<bilinen platform>`, `openingHours.<gün>` | `dealershipForm.ts:15-23`, `BranchEditPage.tsx:309`, `GalleryProfilePage.tsx:259`, `:296`, `OpeningHoursFieldset.tsx:64`, `:145` | basılmaz (O2) |
| Sayfa, SSS, ana sayfa | `fields` → `<etkin dil>.<alan>` | `contentErrors.ts:9-17`, `ContentEditPage.tsx:161-166` | basılmaz, şerit de yok (O2) |
| Araç düzenleme | `field` ve `parameters.locale`; hata yalnız `field` ve `locale` eşleşen girdide basılır; işaretlenemeyen alan genel şeride düşer | `VehicleEditPage.tsx:164-165`, `:227-232`, `:239-258`, `:556` | renk: `locale=ISARET` hiçbir dil girdisine eşleşmez, `color` işaretlenebilir olduğu için şerit de yok → **kaybolur**. Opsiyonel: `field=isaret…` işaretlenemez → genel şerit |
| Araç kaydı | `field` | `VehicleFormPage.tsx:155`, `:190`, `:222` | aynı |
| Medya alt metni | yalnız `errorCode` | `MediaAssetCard.tsx:82-89` | `locale` okunmaz |
| Personel, talep formu | `field` (sabit adlar) | `AddStaffForm.tsx:53-66`, `LeadForm.tsx:88-91` | istemci anahtarı yansıtmıyor |

**Sonuç:** panel istemci anahtarını yalnız **tanıdığı** bir alana eşleştirmek için kullanıyor; tanınmayan
anahtarın hiçbir kullanımı yok. R2'nin temel adı da bugünkü tanınmayan anahtar gibi basılmaz (X3). Araç
renginde temel ad + `locale`'siz yanıt bugünkünden **iyi**: `locale` yoksa `errorKeyFor` hatayı renk
girdilerinde gösterir (`:230`, `submission.locale === null`). *Panel formları kartına girdi:* üç form
ailesi (marka/model, şube/galeri, içerik) eşleşmeyen alan hatasını sessizce düşürüyor; araç formu
`markable` kümesiyle şeride düşürüyor (`VehicleEditPage.tsx:234-258`, `0035`'te ölçüldü). Desen hazır.

### `TextRule.FieldKey` / `KeyOr` (`0029` QA 2 BULGU-4)

`TextRule.cs:194-206`. `0029` "yasak karakter kendi hata yanıtıyla geri dönmez" sorununu **biçimle**
çözdü (temiz anahtar yansır). Kalan iki boşluk ölçüldü: uzunluk ve ayrılmış ad. R2 biçim yerine
**üyelik** kullanır.

---

## Verilen kararlar

**D1 — Tek gövde kurucusu: `BuildingBlocks/Errors/ProblemBody`.** Modüller ayrı derlemeler olduğu için
`public static`: `Dictionary<string, object?> ProblemBody.Create(int status, Error error)`.
- Parametreler önce yazılır, ayrılmış üyeler **en son** yazılır.
- `ProblemBody.Reserved` kümesindeki (`type`, `title`, `status`, `detail`, `instance`, `errorCode`,
  `traceId`; sıradan karşılaştırma) adlı parametre hiç yazılmaz.
- Sekiz yazıcı durum eşlemesini kendinde tutar. Gövdeyi `ProblemBody.Create` ile kurar ve bugünkü
  `TypedResults.Json(…, "application/problem+json", status)` çağrısıyla döner.
- `BuildingBlocks` ASP.NET'e bağlanmaz: dönüş BCL tipi.
- *Gerekçe:* PM şartı "tek düzeltme". Sekiz kopya, sekiz ayrı unutma fırsatı.
- **D1a (şart (a)) — düşme günlüğe yazılır, değer yazılmaz.** `ProblemBody` `BuildingBlocks`'ta ve günlükçüsü
  yok. Yazıcılar statik, 55 çağrı yeri var ve dönüş tipleri `Results<…, JsonHttpResult<…>>` imzalarında
  sabit (`AdminEndpoints.cs:102-124`). Bu yüzden günlükçü çağrı yerlerine taşınmaz:
  - `ProblemBody.Create` düşen her parametre için `Activity.Current`'a bir olay ekler (`System.Diagnostics`,
    BCL): ad `problem.parameter_dropped`, etiketler `errorCode` ve `parameter` (yalnız **ad**);
  - Host'ta bir ara katman (`ProblemParameterDropLogging`, `BindingErrorHandler`'ın yanında) `await next()`
    sonrası isteğin `Activity`'sindeki bu olayları okur. Her biri için `Warning` yazar: sabit `EventId`,
    kategori `CarGallery.Host.Errors.ProblemParameterDrop`, ileti "Problem parametresi düştü: {ErrorCode}
    {ParameterName}". Değer hiçbir yerde yoktur;
  - `Activity` yoksa (birim testi, arka plan işi) düşme yine olur, günlük satırı olmaz. Birim testi olayı
    `ActivityListener` ile görür.
  - *Gerekçe:* günlük isteğin `TraceId`'siyle düşer ve isteğin host'una aittir. Statik bir günlükçü test
    süreçlerindeki birden çok host'u karıştırırdı.
  - *Bedel:* bir ara katman ve bir `Activity` olayı. Düşme ancak kodun kendisi ayrılmış adlı parametre
    ürettiğinde olur: D3'ten sonra istemci üretemez, Media'nın bugünkü `status`'u D9 ile yeniden adlanır. Yani
    satır bir **kod kusuru** işaretidir.
  - *(CLARIFY B5)* **Yer:** ara katman `Program.cs`'te `app.UseExceptionHandler()`'ın (`:268`) **hemen
    arkasına** eklenir. `next()` sonrası okuma `finally` içindedir: aşağıda istisna fırlarsa da olay günlüğe
    yazılır.
  - *Bedel (B5 iii):* olay `Activity.Current`'a eklenir ve ara katman isteğin kök `Activity`'sini okur. Yazıcı
    o anda bir **alt** `Activity` içindeyse (ör. bir `ActivitySource.StartActivity` kapsamı) olay alt
    etkinlikte kalır ve günlük satırı yazılmaz. Bugün uç kodunda alt etkinlik yok; ara katman kök ve
    çocuklarını aramaz (basitlik).
- *Bedel (AP-08, PM onayı, 2026-12-02):* sıra (ayrılmış üyeler en son) `Reserved` süzgecinin yanında **gereksiz ikinci
  savunma hattıdır**: süzgeç ayrılmış adı zaten yazmadığı için yalnız sırayı tersine çeviren bir değişiklik davranışça
  eşdeğerdir ve hiçbir test onu göremez (yeşil beklenir). S1 bu yüzden süzgecin yazmayı engellemesini sabote eder.
- *Bedel:* ayrılmış adlı parametre yanıttan düşer ama sessiz değildir (D1a). D3'ten sonra istemci anahtarı parametre adına giremez;
  bir gün kod kendisi böyle bir parametre üretirse düşer, `500` olmaz. Bilerek seçildi: istemci girdisiyle
  tetiklenebilecek bir yolu `500`'e çevirmek, kırığı başka bir kırığa çevirirdi. AC-1 düşmeyi ölçer.

**D2 — Kapı: sabit dosya listesi, Roslyn.** *(CLARIFY B2)* Architecture testi `src/` altında `"errorCode"` dize
sabitini taşıyan **her** `.cs` dosyasını bulur ve sınıflar. Bugün tam 15 dosya; `"about:blank"` seçimi
`LoginRateLimitPolicy.cs` ve `LeadRateLimitPolicy.cs`'i kaçırıyordu, ikisinde o dize yok.
- **Yazıcılar** (sabit liste, sekiz dosya; § Context tablosu): dosyada `ProblemBody.Create(` çağrısı vardır
  (dosya genelinde). *(Delta N1)* Aşağıdaki iki kural **yalnız yazıcının kendi sınıfında** (`XProblems`, ör.
  `ContentProblems`, `CatalogProblems`) uygulanır; aynı dosyadaki öbür kod (uçlar, kayıtlar) serbesttir:
  - *(B3 ii)* `Parameters` üyesine **hiç** erişilmez (yalnız `foreach` değil);
  - *(B3 iii)* sabit olmayan dizinli öğe ataması yoktur, hem atama (`body[x] = …`) hem başlatıcı (`{ [x] = … }`)
    biçiminde. **"Sabit"** anlamsal modelin sabit değeridir (`SemanticModel.GetConstantValue`: dize sabiti ya da
    `const` üye), sözdizimi değil.
  - *Temiz eşler:* `VehicleAdminEndpoints.cs:347` (`satir.Parameters`, toplu eylem satırı) ve `:496` (kayıt
    özelliği) yazıcı sınıfının dışında, geçer. `ContentEndpoints.cs:131-136`'nın başlatıcısı
    (`[HomeTextField.IntroTitleKey] = …`, `const` üye dizini) hem sınıf dışında hem sabit, geçer.
- **Sabit gövdeler** (sabit liste, yedi dosya): `BindingErrorHandler.cs`, `LoginRateLimitPolicy.cs`,
  `PasswordChangeGate.cs`, `TwoFactorSetupGate.cs`, `CrossOriginGuard.cs`, `LeadRateLimitPolicy.cs`,
  `NewsletterRateLimitPolicy.cs`. Öğe ataması yalnız **sabit** dizinle yapılır (aynı anlamsal tanım, iki biçim;
  `body["field"] = field` ve `{ ["status"] = 429 }` serbest).
- `ProblemBody.cs`'in kendisi. *(B3 i)* `ProblemBody`'de `about:blank` için genel (`public`/`internal`) bir
  sabit yoktur; değer yöntemin içinde yazılır.
- *(B3 iv)* `src/Modules` altında `TypedResults.Problem`, `Results.Problem`, `TypedResults.ValidationProblem` ve
  `Results.ValidationProblem` çağrısı yoktur (bugün yok; üç yazıcının yorumu bilerek kullanmadığını
  söylüyor). *Var eşi:* `src/Host`'taki `AddProblemDetails()` serbest (`Program.cs:221`), tarama yalnız
  `src/Modules`.

İki listede de olmayan bir dosya `"errorCode"` yazarsa kırmızı ("yeni yazıcı listeye eklenir"). Listedeki
dosya yoksa kırmızı.
- *AP-08 (PM onayı, 2026-12-02; Q4):* seçici **alt küme** kuralıdır, tam eşitlik değil. Yazıcı geçişten sonra
  `"errorCode"` dize sabitini taşımaz (sabit yalnız eski gövde başlatıcısındaydı; `ContentEndpoints.cs` `241eea8`'de
  taşımıyor), bu yüzden tam eşitlik geçişten sonra kırmızı kalırdı. Kural:
  - `"errorCode"` taşıyan her dosya {sekiz yazıcı ∪ yedi sabit gövde ∪ `ProblemBody.cs`} içindedir; dışındaki kırmızı;
  - listedeki 16 dosyanın her biri vardır;
  - listedeki her yazıcı `ProblemBody.Create(` çağırır (yazıcılığı bu kural ölçer).
  - Alt küme anonim nesneyle kurulan gövdeyi açar (`new { type = "about:blank", errorCode = … }` dize sabiti
    taşımaz). Seçici bu yüzden ayrıca adı `errorCode` olan **anonim nesne üyelerini** seçer: açık ad
    (`errorCode = …`) ve addan türeyen üye (`new { errorCode }`, `new { x.errorCode }`). *Temiz eşler:*
    `VehicleAdminEndpoints.cs:495`'in kayıt özelliği `ErrorCode` (anonim değil) ve `errorCode` üyesi olmayan
    anonim nesne seçilmez.
- *Gerekçe:* yeni bir modül yazıcısı kopyalayarak doğar; kapı onu doğduğu anda yakalar.
- *Bedel (bilinen sınırlar):* `"errorCode"`'u sabitten okuyan, parçalayarak (`"error" + "Code"`) ya da enterpolasyonla
  kuran yazıcı görülmez; `"about:" + "blank"` aynı. Gövdeyi `ProblemDetails` dışında başka bir tiple kuran
  yazıcı da görülmez. **B3 tek genişletme turuydu (PM, 2026-12-02);** bundan sonra kaçırılan biçim burada. **Sayılan liste bitmez (PM kuralı):** CLARIFY'da bir
  genişletme turu. Sonra kaçırılan biçim bu Bedel'e yazılır, yalnız yanlış kırmızı düzeltilir.
  *QA 2 BULGU-1 (#176, PM kararı 2026-12-02 → Bedel):* kapı şunları da görmez: (ii) aynı dosyadaki yardımcı
  sınıfın `Parameters` okuması ve konumsal kayıt ayrıştırması (`var (kod, pars) = error;`); (iii) yazıcıda ya da
  sabit gövdede `Add`/`TryAdd` ve `{ { k, v } }` başlatıcısı; seçicide `"errorCode"u8` literali. Risk düşük:
  `ProblemBody.Create`'ten sonra yinelenen ayrılmış anahtara `Add` fırlatır (500, AC-2 kırmızı), `TryAdd` ezemez.

**D3 — Yansıtma: tanınan kümenin üyesi değilse hiç yansıtma (sınırlama değil).** R2.
- Her site kendi kümesini kullanır:
  - etkin diller: `ReferenceLocales`, `DealershipLocales.Enabled`, `ContentLocaleOptions`, araç
    `locales`, `MediaOptions.EnabledLocales`;
  - `OpeningHours.Days`;
  - `SocialPlatform.Find`;
  - `VehicleFieldDefinitions.TryGet`.
- `TextRule.FieldKey` ve `TextRule.KeyOr` silinir. Çağrılan yer kalmaz ve derleme kalanı bulur.
- Tanınan kümede olan anahtar bugünkü gibi yazılır (C3).
- *Neden sınırlama değil:* sınırlama (ör. dil `^[a-z]{2,3}$`, öbür anahtar `^[A-Za-z][A-Za-z0-9_]{0,31}$`)
  ayrılmış adları ve denetim karakterini de keserdi. `0024` AC-16 (`socialLinks.myspace`) ve `0025` AC-18
  (`openingHours.funday`) de korunurdu. Ama:
  - (i) panelin tanınmayan anahtarla yapacağı hiçbir şey yok (ölçüldü);
  - (ii) sınırlı biçim yine istemcinin seçtiği bir adı yanıta koyar, bu da her yeni sitede yeniden
    düşünülecek bir karar olur;
  - (iii) PM `0035` 04. satırının (`yok_alan`) değişeceğini öngördü, sınırlama onu değiştirmezdi.
- *Bedel:* bilinçli eski kararlar değişir: `0024` AC-16, `0025` AC-18/AC-70, `0012a` AC-14'ün `locale`
  ayrıntısı, `0029` BULGU-4 testinin bir yarısı (T1). API'yi elle kullanan bir geliştirici hangi anahtarın
  yanlış olduğunu yanıttan okuyamaz, kendi gövdesinden okur.

**D4 — Renk ve ilan metni tek doğrulayıcıdan geçer.** `VehicleWriteRules`'ta girdi başına bir yerelleştirilmiş
metin denetimi kalır (bugünkü `BuildListingText`'in döngüsü):
- önce bütün anahtarlar: dil etkin değil → `vehicle.locale_not_enabled`, `field`, `locale` yok;
- sonra girdi başına, gövde sırasıyla: metin kuralı → `field` + `locale`;
- uzunluk → bugünkü parametrelerle (renkte `locale` yok, X1).

`ValidateColor` bu döngüyü çağırır ve sonra "en az bir dolu"yu denetler. Düzenleme ve kayıt aynı yolu
kullanır (bugün de ortak).
- *Gerekçe:* R4. Rengin ham anahtar sızıntısı da burada kapanır: `locale` parametresine yalnız etkin dil
  ulaşır.
- *Bedel:* bir dilde yasak karakter, öbüründe uzunluk olan renkte dönen hata değişebilir (gövde sırası).
  Panel tek dilde gösterir; bir gidiş-dönüş.

**D5 — Ölçü: işaretli matris + var eşleri + günlük.** Yeni `tests/Host.Tests/HataGovdesiTests.cs`.
- Her site için ayırt edici işaretli anahtar gönderilir (`ISARET0037…`, büyük harf; temiz; bir de 300
  karakter ve `\u0001`'li biçim).
- Yanıt gövdesinde ve isteğin `TraceId`'li günlük kayıtlarında işaret yoktur. `0035`'in `IsaretVar`'ı
  (`AracYazmaSirasiTests.cs:346`, `internal static`) çağrılır.
- Var eşleri aynı sınıfta. Ayrılmış ad satırları sekiz adla.
- *Gerekçe:* `0035` AC-24/25 yöntemi; işaret aramasının kendi denetimi (16–32 onaltılık koşu) orada var.
- *Bedel:* yeni bir site matrise eklenmezse görülmez. Yapısal kapı yok (D3'ün kümesi siteye özgü);
  § 5 kuralı yazarı uyarır. *(Şart (c))* Envanterin (K1–K11) her satırı bir AC-5 satırıdır. CLARIFY'da QA 1
  bir genişletme turu alır. Ondan sonra bulunan her yeni site bu Bedel'e bilinen sınır olarak yazılır;
  envanter genişletilmez, yalnız yanlış sınıflama düzeltilir (sayılan liste bitmez). *(B8)* Envanter `grep`'i
  `FieldErrors` değişkeninin adına bağlı (`errors.Add(`). Başka adla (`hatalar.Add(`, `dilHatalari`'nın
  `Filter`'a geçişi gibi) yazılan bir site desenle görülmez; `DealershipLocales.cs:33` bu yüzden `FieldKey`
  deseniyle bulundu. *(B1)* Envanter `"field"`/`"locale"` adlarına bakıyordu; ayrılmış adlı parametreyi
  (Media `status`) QA 1 buldu. Ayrılmış ad taraması (`"(type|title|status|detail|instance|errorCode|traceId)",`)
  bugün yalnız D9'un beş yerini ve D2'nin sabit gövdelerini veriyor. *AP-08 (PM onayı, 2026-12-02):* `fields` adı `FieldErrors`'ın kendi
  sözleşme üyesidir, `ProblemBody.Reserved`'da değildir (RFC üyesi değil). Bugün istemci dili `fields` gönderince
  alan başına üye özetle eziliyordu (§ Context ölçüm tablosu, `"fields":"fields"`). D3'ten sonra tanınan hiçbir
  anahtar `fields` olamaz (etkin dil kodu, gün, platform, defter anahtarı); bu yüzden ek koruma yok.

**D6 — Yazıcı başına test (sabotaj eşi).** Her modülün test projesinde bir birim testi: `XProblems.From(Error)`
ayrılmış adlı yedi parametreyle çağrılır.
- `type` = `about:blank`, `status` = yazıcının eşlediği tamsayı, `errorCode` = kod;
- `title`/`detail`/`instance`/`traceId` yok;
- ayrılmış olmayan parametre (`field`) yazılmış.

Sekiz test, sekiz proje (`InternalsVisibleTo` hepsinde var).
- *Gerekçe:* PM şartı. Kapı (D2) yapıyı, test davranışı ölçer.
- *Bedel:* yok.

**D7 — `docs/conventions.md` § 5.** "Hata sözleşmesi"ne iki madde: (1) ayrılmış üyeler (R1);
(2) istemci anahtarı yalnız tanınan kümenin üyesiyse, yoksa temel ad (R2, R3). `0029`'un "Metin kuralı"
maddesindeki "hata, modülün bugünkü alan biçimiyle döner" cümlesinin yanına `0037`'ye atıf.

**D8 — Matris 04/20.04 ve öbür eski testler bu kartta güncellenir (T1).** Değişen yalnız beklenen `field`.
Satırın kendisi, kodu ve durumu aynı.

**D9 — *(CLARIFY B1, PM seçeneği (a))* Media'nın `status` parametresi `assetStatus` olur.** Beş yer:
`RetryMediaAssetCommand.cs:38`, `MediaAsset.cs:109`, `:126`, `:154`, `:177`. Değer aynı (küçük harfli durum
adı yeniden denemede; geçiş reddinde bugünkü biçim). Hata kodları aynı.
- *Gerekçe:* D1 yanıtı düzeltir ama varlığın durumunu düşürürdü. Yeniden adlandırma bilgiyi korur ve D1a'nın
  Warning'i "yalnız kod kusuru" anlamını korur.
- *Bedel:* gövdedeki adı okuyan bir dış istemci kırılır. Panel okumuyor (C7). T10.

---

## Sahibe sorular

Yok. D3 eski spec kararlarını (`0024` AC-16, `0025` AC-18) değiştiriyor. Bunlar ürün metni değil, hata
yanıtının alan anahtarı; panelde görünmüyorlar (ölçüldü). PM'in yetkisinde.

---

## Bilerek değişecek eski testler

| # | Test | Bugün | Sonra | Neden |
|---|---|---|---|---|
| T1 | `Host.Tests/AracYazmaSirasiTests.cs:60` (satır 04) ve `:78` (20.04) | `field` = `yok_alan` | `optionalValues` | D3 |
| T2 | `Dealership.Tests/Domain/CalismaProgramiTests.cs:66-79` (`0025` AC-18, AC-70) | `openingHours.funday`, `openingHours.Monday` | tek `openingHours` (R3) | D3 |
| T3 | `Host.Tests/CalismaSaatleriZinciriTests.cs:170-181` | aynı | aynı | D3 |
| T4 | `Dealership.Tests/Domain/SosyalHesapTests.cs:114-120` (`0024` AC-16) | `socialLinks.myspace` | `socialLinks` | D3 |
| T5 | `Host.Tests/SosyalHesapZinciriTests.cs:208-213` | aynı | aynı | D3 |
| T6 | `Content.Tests/Integration/AnaSayfaMetinleriTests.cs:244` | alan `ar` | `locales` | D3 |
| T7 | `Media.Tests/Integration/AltMetniUcuTests.cs:66-80` (`0012a` AC-14) | `locale` = gönderilen kod | `locale` parametresi yok | D3 |
| T8 | `VehicleReference.Tests/MarkaYonetimiTests.cs:239` | `displayNames.de` | `displayNames` | D3 |
| T9 | `Dealership.Tests/Domain/MetinKuraliTests.cs:184-192` | `FieldKey`/`KeyOr` | silinir; yerine D1'in `ProblemBody` testi (AC-1) ve AC-5'in satırları | D3 |
| T10 | `Media.Tests/Integration/IslemeHattiTests.cs:546` | `Parameters["status"]` = `ready` | `Parameters["assetStatus"]` | D9 |
| T11 | *AP-08 (PM onayı, 2026-12-02):* `Dealership.Tests/Domain/GaleriProfilDogrulamaTests.cs:24` (`0036` AC-19, "bilinmeyen sosyal platform" satırı) | `socialLinks.myspace` | `socialLinks` | D3 (K3) |

**Değişmeyen (ölçüldü):** `PanelDogrulamaTests.cs:206-227` (`0029` BULGU-4) sonucu aynı (`name`,
`optionalValues`). `AracKaydiTests.cs:158-183`, `AracDuzenlemeTests.cs:262-276` ve `PanelDogrulamaTests.cs:453-499`
tek hatalı ya da etkin dilli, sonuçları aynı. Uygulamada yeşil kalmayan başka bir test çıkarsa bu listenin
eksikliğidir: DEV durur, PR'a yazar, PM karar verir (AP-08).

---

## Acceptance Criteria

**Ayrılmış üyeler (D1, D2, D6)**

- **AC-1.** `ProblemBody.Create` birim testleri (`BuildingBlocks` testleri `Shared` altında ya da
  `Architecture.Tests` yanında; DEV seçer, PR'a yazar). *(B5 iv)* Test kendi `Activity`'sini başlatır
  (`ActivitySource` + `ActivityListener`). Yoksa `Activity.Current` boştur ve olay ölçülemez. *(Şart (a))* Her düşen parametre için bir
  `problem.parameter_dropped` olayı `errorCode` ve `parameter` etiketleriyle gözlenir (`ActivityListener`).
  Etiketlerde parametrenin değeri yoktur. *Var eşi:* ayrılmış ad taşımayan hata hiç olay üretmez.
  - yedi ayrılmış adın her biri parametre olarak verildiğinde yanıtta yazıcının değeri ya da (`title`,
    `detail`, `instance`, `traceId` için) üye yok;
  - `status` tamsayı;
  - ayrılmış olmayan parametreler yazılmış; *(B7)* büyük harfli `Status` ayrılmış **değildir** (sıradan
    karşılaştırma): yanıtta `Status` üyesi yazılır, `status` tamsayı kalır ve olay üretilmez;
  - parametresiz hata yalnız üç üye taşır.
- **AC-2.** D6: sekiz yazıcının her biri için birer test, sekiz test projesinde. `XProblems.From`'a
  `status`, `type` ve `errorCode` adlı parametreler + `field` verilir. Yanıtta `status` yazıcının
  tamsayısı, `type` = `about:blank`, `errorCode` = hatanın kodu, `field` = verilen değer.
- **AC-3.** Gerçek istek: sayfa kaydetme, SSS kaydetme, sayfa yayınlama ve `PUT /home`'da dil kodu sırayla
  `status`, `type`, `errorCode`, `fields`, `traceId`, `title`, `detail`, `instance` olan her istek `422`
  döner. Gövde: `status` = 422 (tamsayı), `type` = `about:blank`, `errorCode` =
  `content.validation_failed`, `fields` = `locales` (yayınlamada `locale`) ve o anahtar =
  `content.locale_not_enabled`. Gövdenin üyeleri yalnız bu beşidir.
- **AC-4.** *(Delta N2: D2 ile hizalı.)* Architecture testi, Roslyn + anlamsal model:
  - **seçici:** `src/` altında `"errorCode"` dize sabitini taşıyan dosyalar tam olarak sekiz yazıcı + yedi sabit
    gövde + `ProblemBody.cs`'tir. Listede olmayan böyle bir dosya kırmızıdır; listedeki dosya yoksa kırmızıdır;
    *AP-08 (PM onayı, 2026-12-02; Q4):* "tam olarak" yerine **alt küme** (D2): seçilen her dosya bu 16 dosyadan
    biridir, 16 dosyanın her biri vardır, her yazıcı `ProblemBody.Create(` çağırır; seçici adı `errorCode` olan
    anonim nesne üyelerini de seçer (temiz eşler D2'de);
  - sekiz yazıcı dosyasının her birinde `ProblemBody.Create(` çağrısı var (dosya genelinde);
  - (ii) yazıcı sınıfında `Parameters` üyesine erişim yok;
  - (iii) yazıcı sınıfında ve yedi sabit gövdede sabit olmayan dizinli öğe ataması yok, iki biçimde (atama ve
    başlatıcı), "sabit" = `GetConstantValue`;
  - (iv) `src/Modules`'te `TypedResults.Problem`, `Results.Problem`, `TypedResults.ValidationProblem`,
    `Results.ValidationProblem` çağrısı yok;
  - (i) `ProblemBody`'de `about:blank` için genel sabit yok.
  - *Var eşleri:* tarayıcı bugünkü `main`'in yazıcı metninde `foreach (… error.Parameters)` bulur (testin kendi
    kontrol satırı, kaynak metin sabitiyle). D2'nin temiz eşleri (`VehicleAdminEndpoints.cs:347`, `:496`;
    `ContentEndpoints.cs:131-136`; sabit gövdelerin iki biçimi; `Program.cs:221`) yeşildir.

**Yansıtma (D3, D5)**

- **AC-5.** İşaretli matris. Her satırda işaretli anahtar `422` döner; kod bugünküyle aynı; `field`/alan
  anahtarı **temel ad**; işaret gövdede yok:
  - marka (ekle, düzenle), model (ekle, düzenle) görünen ad → `field=displayNames`;
  - şube açma/düzenleme `names` ve `addresses` → `fields=name` / `address`;
  - galeri görünen ad → `displayName`;
  - galeri sosyal hesap → `socialLinks`;
  - şube çalışma saati günü → `openingHours`;
  - sayfa, SSS, ana sayfa → `locales`; sayfa ve SSS yayınla/geri çek → `locale` (bugünkü temel adlar,
    `ContentCommands.cs:351`, `:373`);
  - araç düzenleme opsiyonel anahtar → `field=optionalValues`;
  - araç düzenleme ve kayıt rengi → `vehicle.locale_not_enabled` `field=color`, `locale` yok;
    *AP-08 (PM onayı, 2026-12-02):* K10 satırları değer olarak `"B\u0000"` gönderir: temiz bir değer eski kodda
    metin kuralını geçip ham dil anahtarını yansıtan yola ulaşmıyordu (eski kod denetiminde K10 satırları yeşil
    kaldı); denetim karakterli değer sızan yolu (`LocalizedError(…, code)`) çalıştırır.
  - medya alt metni → `media.locale_not_enabled`, `locale` yok.
  - dil kümesi olan her sitede (marka/model, şube, galeri görünen ad, içerik, renk, medya) işarete ek
    olarak biçimi geçerli ama etkin olmayan `de` da gönderilir; sonuç aynı (temel ad, `de` gövdede yok).
  - *AP-08 (PM onayı, 2026-12-02):* liste biçimli satırlarda (K2–K8; K12) `fields` özetinin virgülle bölünmüş elemanları, gövdedeki alan
    başına üyelerin adlarıyla **küme olarak aynıdır**: fazla ya da eksik ad yok, aynı ad iki kez yok. Elemanlar
    yalnız temel adlardan ya da tanınan anahtarlardan oluşur. İşaret araması gövdenin tamamına ek olarak
    `fields` değerinin **her elemanında** ayrıca yapılır.
- **AC-6.** AC-5'in her sitesi aynı sonucu iki biçimle daha verir: 300 karakterlik anahtar (`k`) ve `\u0001`
  içeren anahtar. Yanıt gövdesinde U+0000–U+001F ve U+007F–U+009F aralığından karakter yoktur: ne ham ne de
  JSON kaçışı olarak (`\u0000`–`\u001f`, `\u007f`–`\u009f`). *(B6) Var eşi:* aynı denetim, testin içindeki iki
  sentetik metinde (`{"x":"a\u0001"}` kaçışlı ve ham U+0085 içeren) kırmızı verir.
- **AC-7.** *Var eşleri (C3).*
  - Marka `displayNames.en` 300 karakter → `display_name_too_long` `displayNames.en`.
  - Şube `names.tr` boş → `name.tr`.
  - Galeri `socialLinks.instagram` geçersiz adres → `socialLinks.instagram`.
  - `openingHours.monday` geçersiz saat → bugünkü `openingHours.monday…` anahtarı (gün öneki korunur).
  - Sayfa `tr` başlık NUL → `tr.title`.
  - Araç opsiyonel `damage_record_amount` `abc` → `field=damage_record_amount`.
  - Araç rengi `tr` NUL → `field=color` `locale=tr`.
  - Medya `tr` sınırı aşan metin → `media.alt_text_too_long` `locale=tr`.
  - *AP-08 (PM onayı, 2026-12-02):* tanınan anahtar özette de korunur: şube `names.tr` boş → `fields` özeti `name.tr`'yi içerir; içerik
    `tr` başlık NUL → `fields` = `tr.title`.
- **AC-8.** AC-5 satırlarının her birinde isteğin `TraceId`'li günlük kayıtları ≥ 1'dir ve hiçbirinde işaret
  yoktur (`GizlilikYakalayicisi`, `0035` AC-25 yöntemi).
- **AC-9.** R3: şube `names`'te iki tanınmayan dil → `fields=name` (tek girdi). Çalışma saatlerinde iki
  tanınmayan gün → tek `openingHours` girdisi, kod `opening_hours.unknown_day`. Sosyal hesapta iki
  tanınmayan platform → tek `socialLinks`.

**Renk ↔ başlık (D4)**

- **AC-10.** Araç düzenleme ve kayıtta, renk:
  - `{ISARET0037RENK: "B\u0000"}` → `vehicle.locale_not_enabled` `field=color`;
  - `{en: 300 k, tr: "B\u0000"}` → `vehicle.text_too_long` `field=color`;
  - `{tr: "B\u0000", en: 300 k}` → `text.invalid_characters` `field=color` `locale=tr`;
  - `{tr: "B\u0000", ISARET0037RENK: "x"}` → `vehicle.locale_not_enabled` `field=color` (*B4:* dil bütün
    anahtarlarda önce; bugün renk `text.invalid_characters` döner);
  - `{tr: "   "}` → `vehicle.core_field_missing` `field=color` (dolu değer yok, bugünkü gibi).
- **AC-11.** AC-10'un ilk dört gövdesi ilan başlığında: `vehicle.locale_not_enabled` `listingTitle`;
  `vehicle.text_too_long` `listingTitle` `locale=en`; `text.invalid_characters` `listingTitle` `locale=tr`;
  `vehicle.locale_not_enabled` `listingTitle` (bugünkü gibi). AC-10 ile AC-11'in kodları satır satır aynıdır.
  *AP-08 (PM onayı, 2026-12-02):* eşitlik gözlenir: her satırın gövdesi renkte de gönderilir ve gözlenen kod
  başlığınkiyle karşılaştırılır (tablo sabiti bir tarafın yerine geçmez).
- **AC-12.** `0035`'in `AracYazmaSirasiTests`'i T1 dışında değişmeden yeşil kalır (renk satırı 10 ve 20.10:
  `{tr: "\u0000"}` bugünkü gibi `text.invalid_characters` `color`).

**Belge ve sınır**

- **AC-13.** `docs/conventions.md` § 5'te iki yeni madde vardır (D7). QA 2 okur.
- **AC-14.** Uygulama PR'ında `tests/` altında değişen eski testler yalnız T1–T11 dosyalarıdır (*AP-08, PM onayı, 2026-12-02:* T11 eklendi); yeni dosyalar
  serbest. Ölçü: `git diff --name-status origin/main...HEAD -- tests/`, `M` satırları T listesinin
  dosyalarıyla karşılaştırılır.
  *AP-08 (PM onayı, 2026-12-02; Q5):* sayım yalnız test kaynaklarıdır (`.cs`). Değişen `.csproj`'lar PR'da ayrı
  listelenir, her biri tam farkıyla: sekizi `tests/Shared/ProblemYazicisiDenetimi.cs` bağı (sekiz yazıcının test
  projeleri), biri `Architecture.Tests` → `BuildingBlocks` proje başvurusu; toplam dokuz. Başka bir `.csproj`
  değişikliği incelemede kırmızıdır.
- **AC-15.** `frontend/` değişmez (`git diff --quiet origin/main...HEAD -- frontend/`). Panelin vitest
  takımı yeşil.
- **AC-16.** `0036`'nın Host testleri (AC-10'un gövde eşi dahil) yeşil kalır (sıralama şartı AC-18'de).

- **AC-17.** *(Şart (a), gerçek istek.)* Host testinde yalnız teste kayıtlı bir uç (ürün yolunda yok)
  `ProblemBody.Create(422, Error.With("test.code", "status", "ISARET0037DEGER"))` ile yanıt döner.
  *(B5 ii) Boru hattına giriş:* `IStartupFilter` `next(app)`'i **önce** çağırır, ucu **sonra** ekler
  (`app.Run`, yol `/api/__test/0037/problem-drop`). `Program`'ın boru hattında eşleşmeyen istek uç ara
  katmanından aşağı düşer (`Program.cs`'te yakalayıcı rota ya da `MapFallback` yok, ölçüldü). Böylece uç,
  `UseExceptionHandler`'ın ve düşme ara katmanının **içinde** koşar. Önce eklenen bir uç onların önünde
  koşardı ve AC-17 ara katmanı hiç ölçmezdi. *Pozitif kontrol:* yolun yanıtı `422`'dir (`404` değil).
  - Yanıtın `status`'u 422 (tamsayı).
  - İsteğin `TraceId`'li günlüğünde tam bir `Warning` satırı vardır: kategori
    `CarGallery.Host.Errors.ProblemParameterDrop`, iletide `test.code` ve `status`.
  - İsteğin hiçbir günlük satırında `ISARET0037DEGER` yoktur (`IsaretVar`).
  - *Var eşi:* aynı uç ayrılmış ad taşımayan bir hatayla (`field`) döndüğünde o kategoride satır yoktur.
  - *(B5 i)* İstisna yolu: test ucunun ikinci biçimi `ProblemBody.Create`'i (olay eklenir) çağırıp sonra
    istisna fırlatır. Yanıt `500` olur ve Warning satırı yine vardır (okuma `finally`'de).
- **AC-18.** *(Şart (b).)* Uygulama `0036`'nın merge commit'inin üstünde başlar (`git merge-base --is-ancestor
  <0036-merge> HEAD`). `tests/Host.Tests/YonetimYazmaSirasiTests.cs` bu PR'da değişmez
  (`git diff --quiet origin/main...HEAD -- tests/Host.Tests/YonetimYazmaSirasiTests.cs`) ve yeşildir.
  `0036`'nın tanınmayan dilli satırları (AC-8 P11/P12, AC-9 H1, AC-17 S05/G03/P06) PM kararıyla `field`/
  `fields`/`locale`'yi VAR eşinden alıyor, literal sabitlemiyor. *Geri dönüş notu:* uygulanmış testte yine de
  literal bir yansıyan anahtar çıkarsa o satır "Bilerek değişecek eski testler"e T10 olarak eklenir ve PR'a
  yazılır (AP-08).

- **AC-19.** *(CLARIFY B1, gerçek istek.)* `hazır` bir medya varlığını yeniden denemek
  (`POST /api/admin/media/assets/{id}/retry`):
  - `409` döner, gövdede `status` = 409 (**tamsayı**);
  - `assetStatus` = `ready`, `errorCode` = `media.not_retryable` (bugünküyle aynı);
  - gövdede `status` adlı bir dize yoktur;
  - isteğin `TraceId`'li günlüğünde `CarGallery.Host.Errors.ProblemParameterDrop` satırı **yoktur** (D9'dan
    sonra düşen parametre yok).

### Sabotaj kataloğu

Her biçim geçici commit'te uygulanır, `git diff` ile doğrulanır ve kırmızı beklenir. Var eşleri (AC-7,
AC-4'ün kontrol satırı) her sabotajda yeşil kalmalı.

| # | Sabotaj | Kırmızıya döndürmesi gereken |
|---|---|---|
| S1 | *AP-08 (PM onayı, 2026-12-02):* `ProblemBody.Create` ayrılmış üyeleri önce, parametreleri sonra yazar **ve** `Reserved` süzgeci yalnız olayı ekler, yazmayı engellemez (yalnız sırayı çeviren biçim eşdeğerdir, D1 Bedel'i) | AC-1, AC-3. *AP-08 (PM onayı, 2026-12-02):* ölçülen yakalayan AC-1, AC-2, AC-17; AC-3 değil (süzgeç düşürdüğü için sonuç aynı; Q1, D1 Bedel'i) |
| S2 | `Reserved` kümesinden `traceId` çıkar | AC-1, AC-3 (`traceId` satırı). *AP-08 (PM onayı, 2026-12-02):* ölçülen yakalayan AC-1'in `traceId` satırı |
| S3 | `Reserved` büyük/küçük harf duyarsız yapılır ve `Status` parametresi düşer | AC-1 (ayrılmış olmayan `Status` yazılmalı) |
| S4 | *(şart (d))* `IdentityProblems.From` `ProblemBody`'yi atlar, eski satır içi `foreach` | **yalnız** Identity.Tests'in AC-2 testi ve AC-4; öbür yedi yazıcı testi yeşil |
| S5 | `LeadProblems.From` aynı | yalnız Leads.Tests AC-2 + AC-4 |
| S6 | `ContentProblems.From` aynı | yalnız Content.Tests AC-2 + AC-4 (AC-3 yeşil kalabilir: D3'ten sonra Content anahtarı `locales`; AC-3 yazıcıyı değil uçtan uca sonucu ölçer) |
| S7 | `ReferenceProblems.From` aynı | yalnız VehicleReference.Tests AC-2 + AC-4 |
| S8 | `CatalogProblems.From` aynı | yalnız VehicleCatalog.Tests AC-2 + AC-4 |
| S9 | `DealershipProblems.From` aynı | yalnız Dealership.Tests AC-2 + AC-4 |
| S10 | `NewsletterProblems.From` aynı | yalnız Notifications.Tests AC-2 + AC-4 |
| S11 | `MediaProblems.From` aynı | yalnız Media.Tests AC-2 + AC-4. *(B9)* AC-19 bu sabotajda **yeşil kalır**: D9'dan sonra Media çakışan ad üretmiyor, eski `foreach` de `status`'u ezemez. AC-19'u kırmızıya çeviren S11e'dir |
| S11b | *(şart (a))* `ProblemBody` parametreyi düşürür ama olay eklemez | AC-1 (olay), AC-17 (Warning satırı yok) |
| S11c | *(şart (a))* Ara katman iletiye parametrenin değerini de yazar | AC-17 (`ISARET0037DEGER` günlükte). *AP-08 (PM onayı, 2026-12-02):* AC-1 de yakalar |
| S11e | *(B1)* Beş Media yerinden biri `status` adıyla kalır (`RetryMediaAssetCommand.cs:38`) | AC-19 (Warning satırı çıkar), T10 testi |
| S11f | *(B3 ii)* Bir yazıcı `error.Parameters!.Count` okur (döngüsüz erişim) | AC-4 |
| S11g | *(B3 iii)* Bir yazıcı gövdeyi başlatıcıda değişken dizinle kurar (`{ [anahtar] = deger }`) | AC-4. *Temiz eş:* sabit gövdelerin `{ ["status"] = 429 }` ve `body["field"] = field` biçimleri yeşil |
| S11h | *(B3 iv)* Bir modül ucu `TypedResults.Problem(…)` döner | AC-4. *Temiz eş:* `Program.cs:221` `AddProblemDetails()` yeşil |
| S11i | *(B3 i)* `ProblemBody`'ye `public const string AboutBlank` eklenir | AC-4 |
| S11j | *(B5 i)* Ara katmanın okuması `finally` dışına alınır ve uç istisna fırlatır | AC-17'nin istisna satırı: test ucu ayrıca bir istisna yolu taşır, Warning satırı yine beklenir |
| S11d | *(şart (a))* Olay ayrılmış ad taşımayan hatada da eklenir | AC-1 var eşi, AC-17 var eşi. *AP-08 (PM onayı, 2026-12-02):* AC-19 da yakalar (düşme satırı yok maddesi) |
| S12 | Yeni bir modül yazıcısı listeye eklenmeden `"errorCode"` dize sabitini yazar (geçici dosya; *delta N2:* seçici bu dizeyle seçer, `"about:blank"` yetmez) | AC-4 (seçici) |
| S12b | *AP-08 (PM onayı, 2026-12-02; Q4):* Listede olmayan yeni bir dosya gövdeyi anonim nesneyle kurar (`new { type = "about:blank", status = 422, errorCode = kod }`; `"errorCode"` dize sabiti yok) | AC-4 (seçici). *Temiz eşler:* `VehicleAdminEndpoints.cs:495` kayıt özelliği `ErrorCode` ve `errorCode` üyesiz anonim nesne yeşil |
| S13 | Sabit gövdeli bir kapıya `body[key] = value` (değişken dizin) eklenir | AC-4 |
| S14 | Content'te dil hatası yeniden çıplak dil koduyla yazılır | AC-3, AC-5 |
| S15 | `DealershipLocales.Filter` tanınmayan dili yeniden `name.<kod>` yazar | AC-5, AC-9 |
| S16 | `OpeningHours` tanınmayan günü yeniden `openingHours.<gün>` yazar | AC-5, AC-9 |
| S17 | `Gallery` tanınmayan platformu yeniden `socialLinks.<kod>` yazar | AC-5, AC-9 |
| S18 | Opsiyonel alan tanınmayan anahtarı yeniden `field`'a yazar | AC-5, T1 satırı |
| S19 | Renkte dil denetimi yeniden metin kuralından sonra | AC-10 (ilk satır), AC-5 (renk `locale`), AC-6 (`\u0001` ham) |
| S20 | Renk bütün değerlere önce uzunluk bakar | AC-10 (ikinci/üçüncü satır), AC-11 karşılaştırması. *AP-08 (PM onayı, 2026-12-02):* ölçülen yakalayan AC-10 (tr NUL + en uzun) ve AC-11. AC-11 "kodlar satır satır aynı" iddiasını artık iki yolda da gözler (aynı gövde renkte de gönderilir); tablo sabitiyle karşılaştırma yok. Eski kodda AC-11 3/4 kırmızı; satır 3 yeşil, çünkü o satırda sıra zaten doğruydu (gerileme bekçisi) |
| S21 | Medya tanınmayan dilde `locale` parametresini yazmayı sürdürür | AC-5 (medya satırı) |
| S22 | Tanınan küme "etkin diller" yerine "biçimi geçerli dil" (`Locale.Create`) olur | AC-5'in `de` satırları (marka, içerik, medya): biçimi geçerli ama etkin olmayan dil yansır |
| S23 | Temel ad yerine boş dize | AC-5, AC-9 |
| S24 | Günlüğe `LogWarning("Bilinmeyen anahtar {Anahtar}", kod)` eklenir | AC-8 |
| S25 | Var eşini kıran aşırı düzeltme: tanınan dil de temel ada düşer | AC-7 (S25 var eşlerini kırmızıya çevirmeli; bu satır yanlış düzeltmeyi yakalar) |
| S26 | İşaret araması gövde yerine yalnız `field` üyesine bakar | AC-5'in kontrol satırı: işaret `fields` listesinde ya da alan anahtarında da aranır, testin kendi pozitif kontrolü (işaretli sabit metin) |
| S27 | *AP-08 (PM onayı, 2026-12-02):* `FieldErrors.ToError` özeti ham istemci anahtarlarından kurar: alan başına üyeler temel ada düşer, özet düşmez (ayrı bir ham anahtar listesi tutulur) | AC-5'in küme eşitliği ve eleman başına işaret araması; gövde geneli işaret araması. *Temiz eş:* AC-7'nin özet maddesi yeşil |
| S28 | *AP-08 (PM onayı, 2026-12-02):* Özet tekilleştirmez: iki tanınmayan dil → `fields=name,name` | AC-5 küme eşitliği (aynı ad iki kez), AC-9. *AP-08 (PM onayı, 2026-12-02):* ölçülen yakalayan AC-9 (tekilleştirmenin kendi kriteri; AC-5 matrisi tek anahtar gönderir). *Temiz eş:* AC-7'nin özet maddesi yeşil |

### Ölçülemeyen (bilerek)

- `ProblemBody`'nin `title`, `detail`, `instance` ve `traceId` için davranışı ürün yolundan gerçek istekle
  ölçülemez: bugün hiçbir site o adla parametre üretmiyor. *(B1)* `status`'u bugün Media üretiyor; D9'dan
  sonra o da üretilmez. AC-1, AC-2 birim düzeyinde, AC-17 test ucuyla ölçer.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi.
      Sabotaj kataloğu komutuyla ve sonucuyla yazıldı. — 19/19; kriter → test tablosu #176 gövdesinde. Sabotaj kataloğu 40/40 (spec'in 38'i + S29/S30 var eşleri), aynı trx'lerden; eski kod kontrolü 152 kırmızı, hepsi amaçlanan nedenle (K10 renk satırları `B\u0000` ile düzeltildikten sonra).
- [x] <!-- DoD:T2 --> Görsel kanıt **yok**: arayüz değişmiyor (C2, AC-15). — `frontend/` farkı boş; `docs/evidence/` değişmedi.
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`); D5 matrisi ve D6'nın sekiz testi dahil. — Host 1371 (YansitmaMatrisiTests 107, DusmeGunluguTests 4), Content 176, Leads 172, Media 120, Identity 213, Notifications 180, VehicleReference 73, VehicleCatalog 600, Dealership 302; sekiz yazıcı testi sekiz projede.
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok; AC-4 kapısı dahil. — Architecture 415 (AC-4 `ProblemYazicisiKapisi`); kapanış commit'inde yeniden koşuldu.
- [x] <!-- DoD:T5 --> Yeni migration **yok** (C5). — yok.
- [x] <!-- DoD:T6 --> Çeviri anahtarı **yok**: hata kodları değişmiyor (C1). — yok.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok**. — yok.
- [x] <!-- DoD:T8 --> Mimari karar **yok**; `docs/conventions.md` § 5 D7 ile güncellendi. — `docs/conventions.md` § 5: ayrılmış üye, istemci anahtarı (D7, AC-13).
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). — head `c21caad`: CI 46867632885 deneme 1/2/3 yeşil (Backend, E2E; Frontend farksız atlandı) + Performans 46867632840 yeşil.
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2 tek tur @c21caad: 1 gerçek (BULGU-1 D2 kapısının görmediği yedi biçim → Bedel, düzeltme yok), 0 gürültü; bağımsız ayrıştırıcıyla trx yeniden okuması ve ağaç kimliği kanıtı doğrulandı.
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. — karşılanmayan kriter yok. Ölçülemeyen: D2 Bedel'indeki biçimler (QA 2 BULGU-1 dahil). AC-14: .cs yalnız T1–T11; dokuz `.csproj` PR'da ayrı (AP-08).
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-12-02, `55babc1`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 55babc1^:specs/0037-hata-govdesi-temizligi.md` → var; #171 → `003b703`, #173 → `de49d15`. |
| **Kriter sayısı: önce → bugün** | 16 → 19 | Spec PR'ında 16 → PM şartları (a)–(d) ve CLARIFY ile 19; uygulamada yeni kriter yok, AP-08 mevcut kriterleri netleştirdi. |
| **Spec revizyon sayısı** | 4 | CLARIFY (QA 1, B1–B9) + delta (N1–N3) + AP-08 #173 (`fields` özeti, K12) + uygulamada AP-08 turu (K10 `B\u0000`, C1 istisnası, AC-14 .cs/dokuz csproj, sabotaj yakalayanları AP-1…6, AC-11 iki yolu gözler). |
| **Düzeltme turu sayısı** | 0 | QA 2 bulgusu Bedel'e gitti; #176'ya düzeltme commit'i girmedi. |
| **Dış bulgu (gerçek/gürültü)** | 1 / 0 | BULGU-1: D2 kapısı yedi biçimi görmüyor (yardımcı sınıf/ayrıştırma ile `Parameters`, `Add`/`TryAdd`, `{ {k,v} }`, `u8` literali) → D2 Bedel'i. Prettier md uyarısı main'de de var, sayılmadı. |
| **Uygulama içi bulgu** | 4 | K10 renk satırları temiz değer gönderdiği için eski kodda yeşildi (`B\u0000`) · AC-11 kod eşitliğini tablo sabitine karşı ölçüyordu, renk yolu hiç gözlenmiyordu (S20 yeşil kaldı) · AC-4 pozitif kontrol/temiz eş tüm dosyayı boş istiyordu, yazıcı sabotajı onları da kırmızıya çekiyordu · koşucu eşleyicisi xunit'in kısalttığı theory parametresinde dosya adını göremedi (11 sahte BEKLENMEDİK). |
| **Regresyon sayısı** | 0 | Bilerek değişen eski testler spec'te listeli (T1–T11); öbürleri değişmedi; `frontend/` farkı boş. |
| **Kaçan hata** | **izleniyor** | Merge 2026-12-02 (`55babc1`). |

**Bu spec'ten çıkarılan ders:**

1. **Karşılaştırma, karşılaştırılan iki tarafı da ölçmeli.** AC-11 "renk ile başlık aynı kodu döner" iddiasını
   başlığı gözleyip tablo sabitiyle karşılaştırarak ölçüyordu; renk yolunu bozan sabotaj (S20) yeşil kaldı.
   Tablo sabiti bir tarafın yerine geçemez (0036 BULGU-1'in akrabası).
2. **Eski kodda yeşil satır, ölçünün kör olduğunu gösterebilir.** K10 renk satırları temiz değer gönderdiği için
   hatanın yoluna hiç girmiyordu; eski kod kontrolü bunu yakaladı. Her satır, iddia ettiği hatayı tetikleyen
   girdiyi taşımalı.
3. **Var eşi, dar ölçülmeli.** Bütün dosyayı "temiz" isteyen pozitif kontrol, aynı dosyadaki başka sabotajla da
   kırmızıya döner ve kendi hedefini görüp görmediği belirsizleşir. Var eşi yalnız kendi ifadesine bakmalı;
   dosya geneli iddia ayrı testte durur.
4. **Sabotaj koşucusu da ölçü aletidir.** Eşleyici kısaltılmış test adlarını göremeyince 11 sahte "beklenmedik"
   verdi; fazla kırmızıyı denetlemiyordu (QA 2 notu). Koşucu düzeltmesi aynı trx'lerin yeniden okunmasıyla ve
   bağımsız bir ayrıştırıcıyla doğrulanır.
