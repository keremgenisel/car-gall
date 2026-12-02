# Konvansiyonlar

Bu dosya **nasıl yazılacağını** tanımlar. **Ne yazılacağı** `specs/`, **nereye yazılacağı**
`docs/architecture.md`, **arayüz tarafı** `docs/frontend.md`.

---

## 1. Çözüm ve Klasör Yapısı

```
src/
  Host/                         → Minimal API host. Modül kaydı, auth, hata haritalama, BFF kompozisyonu.
  BuildingBlocks/               → Primitive'ler. İş kuralı YOK.
  Modules/
    <Modül>/
      <Modül>/                  → Domain + Application + Infrastructure + Endpoints. TAMAMI internal.
      <Modül>.Contracts/        → Tek public yüzey: DTO, query/command arayüzü, entegrasyon olayı.
tests/
  <Modül>.Tests/                → Birim + entegrasyon testleri.
  Architecture.Tests/           → Sınır ihlallerini kıran mimari testler.
frontend/                       → React + Vite + TypeScript. → docs/frontend.md
docs/    specs/
```

Modül içi klasörler (proje değil, klasör):
```
<Modül>/
  Domain/            → Agregatlar, değer tipleri, domain event'leri, invariantlar.
  Application/       → Use-case handler'ları, doğrulama, contract arayüz implementasyonları.
  Infrastructure/    → DbContext, EF yapılandırması, migration'lar, dış sistem adaptörleri.
  Endpoints/         → Minimal API endpoint grupları.
  <Modül>Module.cs   → DI kaydı ve endpoint kaydı için tek giriş noktası.
```

---

## 2. Adlandırma

### C#
| Öğe | Kural | Örnek |
|---|---|---|
| Proje / namespace | `CarGallery.Modules.<Modül>` | `CarGallery.Modules.VehicleCatalog` |
| Contracts namespace | `CarGallery.Modules.<Modül>.Contracts` | — |
| Agregat / entity | PascalCase, tekil | `Vehicle`, `Branch`, `Lead` |
| Değer tipi | PascalCase, tekil | `Money`, `VehicleCondition` |
| Arayüz | `I` öneki | `IVehicleQueries` |
| Entegrasyon olayı | **Geçmiş zaman**, `record` | `VehiclePublished`, `LeadCaptured` |
| Komut | Emir kipi | `PublishVehicle`, `AssignLead` |
| Sorgu | `Get…` / `Find…` / `Search…` | `GetVehicleSummary` |
| Async metot | `Async` soneki | `PublishAsync` |
| Test sınıfı | `<Test edilen>Tests` | `VehiclePublishingTests` |

- Domain terimleri **`docs/domain.md`** sözlüğünden alınır. Sözlükte olmayan yeni bir terim
  koda girmeden önce sözlüğe girer.
- Kısaltma kullanılmaz (`veh`, `br`, `cfg` yok). İstisna: yaygın ve tek anlamlı olanlar
  (`Id`, `Url`, `Vin`).
- Türkçe/İngilizce karışımı yok: **kod İngilizce**, domain terimleri sözlükteki İngilizce
  karşılığıyla. Kullanıcıya görünen metin koda hiç girmez (§ 6).

### Veritabanı
| Öğe | Kural | Örnek |
|---|---|---|
| Şema | Modül adının snake_case hâli | `vehicle_catalog`, `dealership` |
| Tablo | snake_case, **çoğul** | `vehicles`, `vehicle_translations` |
| Kolon | snake_case | `branch_id`, `published_at` |
| Çeviri tablosu | `<tekil>_translations` | `page_translations` |
| Outbox | `outbox_messages` (her şemada kendi) | — |
| Migration | `<UTC timestamp>_<PascalCase açıklama>` | `20260115_AddBranchToVehicle` |

Bir modülün migration'ı **yalnızca kendi şemasına** dokunur; CI bunu kontrol eder.

### API
- Rota kökü modül başına: `/api/catalog`, `/api/leads`, `/api/dealership`, …
- Public site rotaları locale önekli: `/{locale}/…`. API rotaları locale öneki **taşımaz**;
  dil `Accept-Language` başlığı veya açık `locale` parametresiyle gelir.
- Kaynak adları çoğul ve kebab-case: `/api/catalog/vehicles`, `/api/catalog/field-settings`.
- Fiil rotada değil, HTTP metodunda. İstisna: gerçek durum geçişleri
  → `POST /api/catalog/vehicles/{id}/publish`.

---

## 3. Endpoint'ler — Minimal API

- Controller **kullanılmaz**. Tüm endpoint'ler Minimal API.
- Her modül kendi endpoint'lerini kendi içinde tanımlar; host yalnızca `MapXModule()` çağırır.
- Endpoint gövdesi **ince**: bağlama (binding), handler çağrısı, sonuç eşleme. İş mantığı yok.
- Her endpoint `TypedResults` döner ve `.Produces<T>()` ile şemasını bildirir.
- Sayfalama tek tip: `?page=&pageSize=` + `PagedResult<T>` (`items`, `page`, `pageSize`,
  `totalCount`). `pageSize` üst sınırı sabittir; aşan istek üst sınıra kırpılır, hata dönmez.
- Yazma endpoint'leri idempotency gerektiriyorsa `Idempotency-Key` başlığı kabul eder.

---

## 4. Katmanlar ve Bağımlılık Yönü

```
Endpoints → Application → Domain
Infrastructure → Application, Domain
Domain → (hiçbir şey; yalnızca BuildingBlocks primitive'leri)
```

- `Domain` EF Core'u, HTTP'yi, `IConfiguration`'ı bilmez.
- `Application` dış dünyayı arayüzle bilir, implementasyonla değil.
- Başka modülün `Contracts`'ı yalnızca `Application` katmanından tüketilir; `Domain`
  başka modülü hiç bilmez.

---

## 5. Hata Yönetimi

**Kural: istisna akış kontrolü için kullanılmaz.**

- Beklenen başarısızlıklar (doğrulama hatası, bulunamadı, geçersiz durum geçişi)
  → `Result<T>` / `Result` ile döner.
- Gerçekten beklenmeyen durumlar (veritabanı erişilemiyor, bozuk yapılandırma)
  → istisna. Yakalanmaz, global handler'a gider.
- `catch (Exception) { }` yasaktır. Yutulan istisna yoktur.

**Hata sözleşmesi:**
- Tüm hata yanıtları `ProblemDetails` (RFC 7807).
- Gövde **stabil bir `errorCode`** taşır (`vehicle.not_found`, `vehicle.cannot_publish.no_media`)
  ve gerekirse yapısal parametreler (`{ "field": "price" }`).
- **Çevrilmiş metin dönülmez.** Uç, `errorCode`'u kendi katalogundan çevirir.
  Bilinmeyen kod için uç genel bir mesaj gösterir.
- `500` yanıtı asla iç detay taşımaz: stack trace, SQL, dosya yolu, tip adı yok.
  Yalnızca bir `traceId` döner; detay loga yazılır.
- Doğrulama hataları `422`, bulunamadı `404`, yetki `403`, kimlik `401`,
  durum çakışması `409`, **hız sınırı `429`**.
- **Dosya yüklemede:** desteklenmeyen dosya türü `415`, boyut sınırı aşıldı `413`.
  İkisi `422`'ye toplanmaz — istemcinin yapacağı şey farklı: biri **başka bir dosya**
  seçmek, diğeri **aynı dosyayı küçültmek**. Tür, dosya adından veya istemcinin
  `Content-Type` başlığından değil **içerikten** belirlenir; adına güvenen bir kontrol
  `.jpg` diye adlandırılmış herhangi bir dosyayı kabul eder.
  *(Spec `0011` / D4, Takım Yöneticisi onayı 2026-10-10.)*

- **Çok kayıtlı (toplu) eylemde:** istek başarıyla işlendiyse yanıt **`200`** ve gövdesi
  **kayıt başına sonuç listesidir** — kayıtların **hepsi** başarısız olsa bile. `ProblemDetails`
  istek düzeyi hatalar içindir; "hangi kayıt neden olmadı" bilgisi gövdeye aittir ve her
  başarısız satır kendi `errorCode`'unu taşır. Boş seçim ve üst sınırın aşılması **istek
  düzeyi** hatadır (`422`). *Bedel, açıkça:* istemci başarıyı HTTP kodundan okuyamaz, gövdeyi
  okumak zorundadır. *(Spec `0012b` / D6, Takım Yöneticisi onayı 2026-10-11.)*
  - **Bulunamayan kayıt** istek düzeyi hata **değildir**: o satır kendi `errorCode`'uyla
    düşer, istek `200` kalır. Aynı durum **tek kayıtlı** uçta `404`'tür. *Neden:* bu durumun
    normal sebebi bayat listedir; on dokuz geçerli kaydı bir bayat satır yüzünden reddetmek
    kısmi başarı kararını anlamsız kılar.
  - Kayıt başına sonuç satırı, kaydın **güncel durum kodunu** da taşır — **başarılı
    satırlarda da**. *Neden:* tek başına bir red kodu *"zaten o durumda"* ile *"koşulu
    sağlamıyor"*u ayırt ettirmez ve cümleyi kuran uçtur (§ 6); güncel durumun başarılı
    satırda da gelmesi istemciyi listeyi yeniden çekmekten kurtarır.
  - **Başarısız satır, tekil ucun döndüğü gerekçenin AYNISINI taşır:** `errorCode` **ve**
    onun **yapısal parametreleri**. *Neden:* bir red birden çok nedeni parametresinde
    taşıyabiliyor (örn. yayın reddi `reasons`); parametre düşerse toplu uç *"olmadı"* der,
    tekil uç aynı kayıt için *"şu üçü eksik"* der ve `docs/frontend.md` § 3'ün kısmi başarı
    kuralı ("uygulanmayanlar tek tek, **gerekçesiyle**") karşılanamaz.
    *(Spec `0012c` / D45, Takım Yöneticisi onayı 2026-10-11.)*
  - **Seçim kırpılmaz.** Üst sınırı aşan seçim reddedilir; sınır **dâhildir** ve yinelenen
    kimlikler **sınır kontrolünden önce** teklenir. *Neden:* § 3'ün `pageSize` kırpması
    adres çubuğundan gelen bir **ipucu** içindir; seçim personelin açık eylemidir ve
    kırpmak "17 kayıt uygulanmadı"yı sessizce üretir.
  *(Üç madde: spec `0012b` / D27, D28, D29; Takım Yöneticisi onayı 2026-10-11.)*

- **Çok adımlı bir akışın ADIMI hata değildir.** Parola doğru ama ikinci adım bekleniyor
  gibi bir ara hâl `4xx` ile değil **`200` + ayrıştırıcılı gövde** ile döner ve gövde
  **hangi adımın geldiğini** söyler. *Neden:* uç 2xx dışını hata olarak işliyor ve normal
  bir adımı hata metni olarak basardı; `401` ayrıca kabuğu giriş ekranına yollar (`0006`
  C19/AC-27) ve personel adım atamaz. **Bekleyen gövde kimlik taşımaz:** adım geçilmeden
  kullanıcının adı, rolü ve dili dönmez — aksi hâlde yarım geçilmiş bir kimlik doğrulama,
  tam bir kimlik ifşası olurdu. *(Spec `0013` / D15, Takım Yöneticisi onayı 2026-10-15.)*

- **Okunamayan gövde `422` `request.invalid_body`'dir.** Minimal API'nin bağlama hatası (bozuk JSON,
  tip uyuşmazlığı, boş gövde, eksik zorunlu sorgu parametresi) **her ortamda** aynı biçimde Host'ta
  çevrilir: `{type, status, errorCode, field?, traceId}`, `application/problem+json`; `title` ve `detail`
  yok. `field` bağlanamayan değerin JSON yoludur (`specialHours.0.from`); yol gövdenin tipiyle yürünür ve **sözlük anahtarı (istemciden gelir) yazılmaz**, yol ilk sözlük segmentinde kesilir (`openingHours.X` → `openingHours`). Sonuç yalnız
  `^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9_]+)*$` ve ≤ 128 karakterse yazılır; istek değeri gövdeye ve
  günlüğe hiçbir yoldan girmez. `415` ve `413` bu koda toplanmaz. Uç bu kodu **alan hatasına çevirmez**:
  her form genel satırında "gönderilen bilgi okunamadı" der (`field` geliştirici ve günlük içindir).
  *(Spec `0029` / D8, D9, D10.)*
- **Metin kuralı: `text.invalid_characters`.** Panelin ve vitrin formlarının her metin alanı modülün
  kapısında `BuildingBlocks/Text/TextRule`'dan geçer: C0 (U+0000–U+001F), DEL, C1 (U+0080–U+009F) ve
  eşleşmeyen yarım vekil yasaktır; çok satırlı alanda sekme, LF ve CR serbesttir (CR → LF), tek satırlı
  alanda yalnız kenarda (kırpılır). Yalnız boşluk/biçim karakteri (ve Hangul doldurucusu, Braille
  boşluğu) olan değer **boştur**. Kural uzunluk ve zorunluluktan **önce**, veritabanından önce koşar;
  biçimli alanda (telefon, e-posta) önce alanın kendi ayrıştırıcısı. Hata, modülün bugünkü alan
  biçimiyle döner (yanıtta karakter, konum ya da sayı yok; istemci anahtarının alan anahtarına girmesi `0037`
  ile değişti, aşağıdaki "İstemci anahtarı" maddesi). Sunucu temizlemez, reddeder; panel
  yapıştırılan ve yüklenen metni temizler (`shared/lib/cleanText`). Parola kural dışıdır.
  *(Spec `0029` / D1–D7, D11.)*

- **Ayrılmış üyeler.** Problem gövdesinin `type`, `title`, `status`, `detail`, `instance`, `errorCode` ve
  `traceId` üyeleri yalnız yazıcının kendi değerini taşır; bu adlardan birini taşıyan hata parametresi
  gövdeye **yazılmaz** (büyük/küçük harf duyarlı: `Status` ayrılmış değil). Modüllerin problem yazıcıları
  gövdeyi tek kurucudan alır (`BuildingBlocks/Errors/ProblemBody.Create`): önce parametreler, ayrılmış üyeler
  en son. Düşen parametre sessiz değildir: Host isteğin `TraceId`'siyle bir `Warning` yazar
  (`CarGallery.Host.Errors.ProblemParameterDrop`, hata kodu ve parametrenin **adı**; değer asla). Satır bir kod
  kusuru işaretidir: hiçbir site ayrılmış adlı parametre üretmez (Media'nın durumu `assetStatus`). Yeni bir modül
  yazıcısı `ProblemBody`'yi kullanır ve mimari kapının listesine eklenir (`ProblemYazicisiKapisi`).
  *(Spec `0037` / D1, D1a, D2, D9.)*
- **İstemci anahtarı.** Hata yanıtı (`field`, `fields` listesi, alan başına anahtar, `locale` parametresi)
  istemciden gelen bir anahtarı (dil kodu, gün, sosyal platform, opsiyonel alan anahtarı) **yalnız sunucunun
  tanıdığı kümenin üyesiyse** taşır: etkin diller, yedi gün, bilinen platformlar, alan defteri. Kümede olmayan
  anahtar yerine alanın **temel adı** yazılır (`displayNames`, `name`, `address`, `displayName`, `socialLinks`,
  `openingHours`, `locales`/`locale`, `optionalValues`); `locale` parametresi o zaman hiç yazılmaz, hata kodu
  değişmez. Aynı temel ada düşen birden çok tanınmayan anahtar listede **tek** girdidir (ilk hatanın kodu).
  Sınırlama ya da biçim denetimi bunun yerine geçmez: istemcinin seçtiği bir ad yanıta girmez. Kayıtlı veriden
  gelen anahtar (ör. korunan etkin olmayan dilin kayıtlı adı) istemci anahtarı değildir. Yeni bir site bu kuralı
  kendi kümesiyle uygular ve yansıtma matrisine (`YansitmaMatrisiTests`) bir satır ekler (yazarın işi; yapısal
  kapı yok). *(Spec `0037` / D3, R2, R3.)*

- **Alan ayarı: `field_setting.*`.** Panelin "Araç alanları" yazma ucu (`0030` D6):
  `field_setting.not_found` (`404`, defterde olmayan anahtar; çekirdek alanlar dahil),
  `field_setting.invalid_form_state` (`422`, `field: "formState"`), `field_setting.invalid_visibility`
  (`422`, `field: "publicVisibility"`), `field_setting.public_unsupported` (`422`,
  `field: "publicVisibility"`; vitrin kanalı olmayan alan Görünür yapılamaz). Sıra: bağlama →
  defter → form durumu → görünürlük → kanal → sürüm (`409 concurrency.lost`, değer karşılaştırmasından
  önce). *(Spec `0030` / D3, D6, D7.)*

- **Yazma ucunda hata sırası.** Bir yazma ucu hataları şu sırayla verir: (1) bağlama
  (`request.invalid_body`); (2) gövdenin **yalnız kendisine bakarak** verilebilen hatalar (metin kuralı,
  biçim, aralık, boş kimlik, dilin etkinliği); (3) hedefin varlığı (`404`), ardından sürüm (`409
  concurrency.lost`); (4) hedefe ya da veritabanına bağlı hatalar (`409`/`422`: değişmez alan, referansın
  varlığı, kapalılık, yayındaki dilde zorunlu alan, tekillik); sürüm bunların önündedir. Tek hata döndüren
  uçta yanıt **tek** hata taşır; aynı istekte iki hata varsa önce gelen döner, bellek içi hatalar arasındaki
  sıra komutun yorumunda yazılıdır. Liste döndüren uçta (`fields`) bir aşamanın hataları birlikte döner;
  sonraki aşamanın hataları yalnız önceki aşamalar boşsa hesaplanır, aşama içindeki alt adımlar komutun
  yorumunda yazılıdır. Sıra komut katmanında kurulur, uca "önce var mı" sorgusu eklenmez. Yeni bir yazma
  ucu ya da yeni bir kural bu sırayı iki hatalı bir gövdeyle ölçen teste eklenir (yazarın işi; mimari kapı
  yok). Alan ayarı bu kuralın örneğidir.
  *(Spec `0035` / D1–D4, D7, D8; `0036` / D1–D3.)*

**`errorCode` adlandırması:** `<alan>.<durum>[.<ayrıntı>]`, hepsi snake_case, nokta ayraçlı.
Kod bir kez yayınlandıktan sonra **anlamı değişmez**; gerekirse yeni kod eklenir.

---

## 6. Metin, Dil, Biçimlendirme

- **Kullanıcıya görünen hiçbir metin koda gömülmez.** Sunucu tarafında bu şu anlama gelir:
  API metin değil **kod** döner (§ 5). Sunucunun ürettiği metin (e-posta, PDF) alıcının
  locale'iyle, `Notifications` şablonlarından üretilir.
- Çeviriler içeriğin sahibi modülde durur; merkezi çeviri tablosu yasaktır
  (`docs/architecture.md` § 3).
- Dize birleştirmeyle cümle kurulmaz. ICU mesaj formatı kullanılır (Arapça'da altı çoğul
  biçimi vardır).
- Metin karşılaştırma ve arama **ham kolon üzerinde yapılmaz**: yazma anında üretilen
  normalize arama kolonu + locale FTS konfigürasyonu kullanılır. `ILIKE`/`lower()` ile
  Türkçe/Arapça arama yasaktır.

---

## 7. Para ve Sayılar

- **Para ve yüzde her zaman `decimal`.** `double`/`float` yasaktır — istisnasız.
- Para `Money` ile taşınır: tutar + ISO 4217 kodu + minor unit üssü.
  Çıplak `decimal` bir parayı temsil edemez.
- Saklama `decimal(19,4)`. `decimal(_,2)` yasaktır: KWD/BHD/JOD/OMR üç ondalıklıdır.
- Para birimi kurulum yapılandırmasından gelir, veritabanından değil, panelden değiştirilemez.
- Yuvarlama açıkça belirtilir (`MidpointRounding`); varsayılana güvenilmez.
- Biçimlendirme **uçta** yapılır. Sunucu ham sayı + para birimi kodu döner.

---

## 8. Tarih ve Saat

- Saklama **her zaman UTC** (`timestamptz`).
- `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now` doğrudan kullanılmaz;
  `IClock` soyutlaması enjekte edilir (test edilebilirlik).
- Gösterim uçta, ilgili şubenin saat diliminde.
- "Şu an açık mı?" hesabı her zaman şubenin saat dilimiyle (`docs/domain.md` B4).

---

## 9. Kimlikler

- Agregat kimlikleri modül **içinde** güçlü tiplidir (`VehicleId`, `BranchId`).
- `X.Contracts` sınırında **çıplak `Guid`** olarak geçer — güçlü tipli id sızdırılmaz.
- Modüller arası referanslar **soft reference**'tır: foreign key kısıtı yoktur.
- Üretim: `Guid` v7 (sıralanabilir), veritabanı değil uygulama tarafında üretilir.
  **İstisna:** veriyi uygulama değil bir migration doğuruyorsa kimlik migration SQL'inde yine
  **v7** olarak kurulur (PostgreSQL 17'de `uuidv7()` yok; v4'ün ilk 48 biti milisaniye
  damgasıyla, sürüm alanı `0111`). *(Spec `0019` P6, Takım Yöneticisi (ajan) onayı 2026-11-19.)*

---

## 10. EF Core

- Her modülün kendi `DbContext`'i, kendi şeması, kendi migration zinciri.
- Yapılandırma `IEntityTypeConfiguration<T>` sınıflarıyla; data annotation kullanılmaz.
- Okuma sorgularında `AsNoTracking()` varsayılan.
- Lazy loading **kapalı**. `Include` açıkça yazılır.
- Ham SQL yalnızca **performans** veya **LINQ ile ifade edilemeyen doğruluk** gerekçesiyle
  (satır kilidi gibi) ve **kendi şeması üzerinde**; gerekçe kod yorumunda yazılır.
- `SaveChanges` çağrısı istek başına bir kez, bir modülde (`docs/architecture.md` § 2.D).
- Entegrasyon olayı **iş verisiyle aynı transaction'da** outbox'a yazılır.
- Çeviriler owned collection olarak agregatın parçasıdır; ayrı agregat değildir.

---

## 11. Yapılandırma

- Güçlü tipli options sınıfları + başlangıçta doğrulama (`ValidateOnStart`).
  Eksik yapılandırmayla uygulama **ayağa kalkmaz**, çalışma anında patlamaz.
- Sır (connection string, API anahtarı) repoda durmaz. Geliştirmede user-secrets,
  üretimde ortam değişkeni.
- **Kurulum parolası repoda SABİT olarak durmaz** — geliştirme ve CI dâhil. Değer koşuyu
  başlatandan gelir: `scripts/dev-up.sh` üretip ekrana yazar, iş akışları üretip
  maskeler. Depo herkese açık olduğundan sabit bir dize, parolası kamuya açık bir
  Yönetici hesabı demektir; geçmişte yayınlanmış üç dizeyi uygulama **koşulsuz**
  reddeder ve yenisinin doğmasını `YayinlanmisParolaTests` engeller
  (ADR `0011`).
- Kurulum bazlı değerler (para birimi, varsayılan locale, etkin locale listesi, ülke kodu)
  **dağıtım yapılandırmasıdır** — veritabanı kaydı değildir.

---

## 12. Loglama

- Yapılandırılmış log (structured logging). Dize interpolasyonu ile log yazılmaz.
- Her istek `traceId` taşır; hata yanıtındaki `traceId` ile log eşleşir.
- **Loga kişisel veri yazılmaz**: telefon, e-posta, ad, şase/plaka. Kimlik yerine `Id`.
- Log seviyeleri: `Information` iş olayları, `Warning` beklenen ama dikkat gerektiren,
  `Error` beklenmeyen. `Debug` üretimde kapalı.

---

## 13. Kod Hijyeni

- `nullable` etkin, uyarılar hata. `TreatWarningsAsErrors` açık.
- `var` yalnızca tip sağ tarafta açıkça görünüyorsa.
- Yorum **neden**i anlatır, **ne**yi değil. Kodu tekrar eden yorum silinir.
- **Bir üyenin üstünde tek doküman yorumu bulunur.** Yeni bir üyeyi var olan bir yorumla
  sahibi arasına eklemek, yorumu yanlış üyeye bağlar ve asıl üyeyi yorumsuz bırakır;
  derleyici bunu söylemez. `0012a`–`0012c` arasında **dört kez** tekrarladı, bu yüzden
  mimari bir kapı denetliyor (`YorumKapisiTests`).
- `TODO` yazılmaz. Yapılacak iş varsa spec'e girer (`AGENTS.md` Altın Kural 1).
- Ölü kod, kullanılmayan using, yoruma alınmış blok bırakılmaz. Geçmiş git'tedir.
- Bir dosya bir kavram. 400 satırı aşan dosya gözden geçirilir.
