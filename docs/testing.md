# Test Stratejisi

Temel ilke: **her kabul kriteri en az bir testle karşılanır** ve bu eşleme izlenebilirdir.
Bir kriterin testi yoksa o kriter karşılanmamıştır — kod çalışıyor görünse bile.

---

## 1. Backend — xUnit

### Test projeleri
```
tests/
  <Modül>.Tests/             → modül başına bir proje
  Architecture.Tests/        → sınır ihlallerini kıran mimari testler
  Host.Tests/                → host davranışı ve modüller arası uçtan uca akış
```

Bir test projesi **yalnızca kendi modülüne** ve o modülün `Contracts`'ına referans verir.
Başka modülün iç tipine test üzerinden erişmek de yasaktır (`docs/architecture.md` § 5/6).

**`Host.Tests` bunun istisnası değil, kapsayıcısıdır.** Host zaten tüm modülleri kaydeder;
locale yönlendirmesi, hata haritalama gibi host davranışları ve **iki modülü birlikte kapsayan
uçtan uca akışlar** burada test edilir — modül test projeleri bunları yazamaz, çünkü yazarlarsa
sınırı ihlal ederler. Buraya iş kuralı testi konmaz; iş kuralı kendi modülünün projesinde
kalır.

### "Her kriter bir test"

Spec'teki her kabul kriterinin (`AC-n`) karşılığı olan en az bir test bulunur ve test
kriteri **adıyla** belirtir:

```csharp
[Fact(DisplayName = "0001/AC-3: Görseli olmayan araç yayına alınamaz")]
public void Yayinlanamaz_GorselYoksa() { … }
```

- `DisplayName` **`<spec-no>/AC-<n>: <kriterin metni>`** biçimindedir. Metin spec'ten
  **kopyalanır**, yeniden yazılmaz — böylece spec değişince test çıktısı yalan söylemez.
- **Spec numarası zorunludur.** Kriter numaraları spec'ler arasında tekrar eder: altı spec
  biriktiğinde `AC-17` on beş ayrı testin adı oldu ve kriter → test eşlemesi izlenemez hâle
  geldi. Önek olmadan "bu kriterin testi var mı" sorusu cevaplanamaz.
- Bir test birden çok spec'in kriterini karşılıyorsa her biri kendi önekiyle yazılır
  (`0002/AC-12, 0002/AC-13: …`). İki FARKLI spec'in kriterini karşılayan tek test ise
  genellikle yanlış yazılmış bir testtir.
- Bir kriter birden çok test gerektirebilir; hepsi aynı `AC-n` önekini taşır.
- Bir test birden çok kriteri karşılamaz. Karşılıyorsa kriterler yanlış yazılmıştır.

### Adlandırma deseni

```
<Sınıf>Tests.<Davranış>_<Koşul>
```

Metot adı **Türkçe**, sonuç önce koşul sonra:

```csharp
Yayinlanamaz_GorselYoksa
Yayinlanamaz_ZorunluAlanBossa
Yayinlanir_TumKosullarSaglandiginda
FiyatGecmisineYazilir_FiyatDegistiginde
TalepKapanmaz_RezervasyonIptalEdildiginde
AcikDenir_SubeSaatDiliminde_MesaiIcindeyse
```

- `Should`, `Test`, `Verify` gibi gürültü kelimeleri kullanılmaz.
- Metot adı **ne olduğunu** söyler; `DisplayName` **hangi kriteri** karşıladığını söyler.
- Arrange / Act / Assert blokları boş satırla ayrılır; yorumla etiketlenmez.

### Test türleri ve kapsam

| Tür | Nerede | Ne test eder |
|---|---|---|
| **Domain birim testi** | `<Modül>.Tests/Domain/` | Invariant'lar, durum geçişleri, değer tipleri. Veritabanı yok, mock yok. |
| **Use-case testi** | `<Modül>.Tests/Application/` | Handler davranışı, doğrulama, `Result` dönüşleri. Bağımlılıklar sahte. |
| **Entegrasyon testi** | `<Modül>.Tests/Integration/` | EF yapılandırması, migration, gerçek sorgular. **Testcontainers ile gerçek PostgreSQL.** |
| **Endpoint testi** | `<Modül>.Tests/Endpoints/` | Durum kodu, hata sözleşmesi (`errorCode`), yetki. |
| **Mimari test** | `Architecture.Tests/` | Yasak listesi (§ 3). |
| **Sözleşme testi** | `<Modül>.Tests/Contracts/` | Entegrasyon olayının şeklinin kırılmaması. |

**Bağlama kriterleri Production ve Development'ta ayrı koşar.** Minimal API'nin bağlama davranışı
ortama bağlıdır (`ThrowOnBadRequest`, geliştirici istisna sayfası): tek ortamda yeşil olan bir bağlama
testi öbüründe `500` gizleyebilir. Bu tür kriter iki ortamlı teori ile yazılır (`BaglamaHatasiTests`)
ve testte üretimin değeri elle kurulmaz. *(Spec `0029`, tuzak 4.)*

**SQLite in-memory ile EF testi yapılmaz.** Şema davranışı, collation, `jsonb`, FTS ve
`decimal` hassasiyeti farklıdır — yeşil test yanlış güven verir.

### Öncelik

Her şey test edilmez; **kırılması pahalı olan** test edilir:
1. Domain invariant'ları ve durum geçişleri — **her zaman**.
2. Para, yüzde, yuvarlama hesapları — **her zaman**.
3. Çok dil / normalizasyon / collation davranışı — **her zaman** (sessizce bozulur).
4. Saat dilimi ve çalışma saati hesapları — **her zaman**.
5. Yetki kontrolleri — **her zaman**.
6. Basit CRUD eşlemesi — endpoint testi yeterli, birim testi gereksiz.

---

## 2. Mimari Testler

`Architecture.Tests` ilk gün yazılır, son gün değil. En az şunları kırar:

- Bir modül projesi başka modülün `X` projesine referans veremez (yalnızca `X.Contracts`).
- `X.Contracts` dışında `public` tip bulunamaz.
- `Domain` katmanı EF Core, HTTP veya `IConfiguration` tiplerine referans veremez.
- `BuildingBlocks` hiçbir modüle referans veremez.
- Entegrasyon olayları `record` olmalı ve yalnızca primitive/DTO taşımalı.
- `double` veya `float` ile tanımlanmış para/yüzde alanı bulunamaz.
- `DateTime.Now` / `DateTime.UtcNow` doğrudan kullanılamaz (`IClock` zorunlu).
- `catch (Exception)` boş gövdeyle bulunamaz.
- CSS'te fiziksel yön özellikleri (frontend lint tarafında — § 4).

Ayrıca CI'da: **migration şema kontrolü** — modül X'in migration'ı yalnızca `x` şemasına
dokunur.

Kaynağı ayrıştırması gereken kapılar Roslyn kullanır (`Microsoft.CodeAnalysis.CSharp`, sürüm sabit,
yalnız `Architecture.Tests`'te, üretim bağımlılığı değil): yorumlar trivia olduğu için kendiliğinden
sayılmaz ve dize belirteci tanımlayıcıdan ayrılır (`OkumaModeliKapisiTests`, `AyarYalitimiKapisiTests`;
`0030` P5). `Ayristirilir_Hatasiz` paketin dil sürümü geride kalırsa kırmızı verir.

---

## 3. Arayüz Testleri

Detaylı konvansiyonlar: **`docs/frontend.md`**. Burada yalnızca kanıt ve kapı kuralları.

### Görsel kanıt — her mini-spec kriteri için

Arayüz işlerinde her kabul kriteri için **ekran görüntüsü** üretilir ve PR'a eklenir.

**Kanıt yazma açıkça istenir:**

```
npm run evidence      # yalnız bu komut dosyaya yazar
npm run test:e2e      # assert'ler koşar, hiçbir dosya değişmez
```

*Neden:* Ekran görüntüsü üretimi deterministik **değil**. Ölçüldü: aynı Host, aynı
veritabanı ve hiç değişmeyen veriyle art arda koşulan iki turda 78 görselin **8'i**
yine değişti. Kaynak seed verisi değil, tarayıcı render'ı ve PNG kodlaması — sabit
tohum bunu çözmez. Her e2e koşusu çalışma ağacını kirletiyordu ve **gerçek** bir görsel
değişikliği bu gürültünün içinde görünmüyordu.

Testlerin assert'leri her koşuda çalışır; değişen tek şey dosyaya yazılıp yazılmadığıdır.
Kanıt üretimini kapatmak hiçbir kriteri kapısız bırakmaz.

- Konum: `docs/evidence/<spec-no>-ac<n>.png`
  (birden çok görsel gerekiyorsa `-a`, `-b` soneki).
- Görüntü **kriterin karşılandığını gösterir**, ekranın genel görünümünü değil.
- Bir ekranın **üç durumu** varsa (yükleniyor / boş / hata) ve kriter bunları kapsıyorsa,
  **üçünün de** görüntüsü gerekir — "boş durum" ve "hata durumu" en sık atlanan ve en sık
  bozuk olanlardır.
- **RTL kriteri olan her ekran için Arapça görüntü zorunludur.** LTR görüntü RTL kriterini
  kanıtlamaz.
- Kanıt PR açıklamasındaki kriter → kanıt tablosunda referanslanır (`docs/git.md` § 5).

### Smoke test — kritik akışlar

Uçtan uca otomatik test yalnızca **kritik akışlar** için yazılır. V1 kritik akış listesi:

1. Ziyaretçi vitrinde araç listeler → filtreler → detay sayfasını açar.
2. Ziyaretçi bir araç için talep bırakır → talep panelde görünür.
3. Personel giriş yapar → araç ekler → yayına alır → vitrinde görünür.
4. Dil değiştirme: `/tr` → `/ar` geçişi, sayfa RTL'e döner, içerik Arapça gelir.

Bu dört akış kırıldığında ürün kullanılamaz hâle gelir; gerisi görsel kanıtla yürür.
Smoke test sayısını artırma önerisi öneri kuralına tabidir.

**Üçüncü akışın girişi 2026-10-16'dan beri iki fazlıdır** (spec `0013`): personel parolayı
girer, kendi cihazının ürettiği kodu yazar, panel açılır.

> **Oturum paylaşma kuralı — ölçülmüş bir tavanın sonucu.** Zamana bağlı kod **tek
> kullanımlıktır** ve tolerans bir adımdır (`0013` D10/D11); bu ikisi birlikte hesap
> başına **otuz saniyede bir giriş** veriyor. Ayrıca yanlış kod, parola denemesiyle
> **aynı** kilitlenme sayacını artırıyor (`0013` R8), yani "sıradaki adımı dene" bir
> başarısız giriş demek ve beşincisi hesabı on beş dakika kilitliyor. Ölçüldü: her testin
> gerçek giriş yaptığı bir koşuda **246 vakanın 105'i** bu zincirden düştü.
>
> Kural: **panele girmesi yeterli olan test gerçek giriş yapmaz.** Gerçek giriş
> `global-setup`'ta bir kez yapılır ve oturum çerezi paylaşılır (`e2e/giris.ts`). Giriş
> **akışını** ölçen testler kendi hesabını kurar — kendi sayacı, kendi adım geçmişi.
> Kullanıcı değiştirmek isteyen test **çıkış yapmaz**, oturumu bırakır
> (`oturumuBirakAsync`): çıkış paylaşılan oturumu sunucuda düşürür ve zinciri yeniden
> başlatır. Çıkışın kendisi `0006` AC-18/AC-19'un konusudur ve onu `Host.Tests` sunucu
> tarafında ölçer.

### Ortak ayarı değiştiren e2e — ayrı projede, en sonda, tek işçiyle

Tüm yığının paylaştığı bir ayarı (bugün alan ayarı) değiştiren e2e öbür e2e'lerle paralel koşarsa
onların gördüğü vitrini değiştirir ve hata başka bir testte görünür. Bu yüzden böyle bir dosya
`frontend/e2e/ortak-ayar/` altında durur ve `playwright.config.ts`'in `ortak-ayar` projesinde koşar:
yalnız masaüstü, `workers: 1`, `dependencies` ile öbür projelerin hepsinden sonra. Öbür projeler bu
klasörü `testIgnore` ile dışarıda bırakır. Her dosya `afterAll`'da ayarı **uçtan**, okunan güncel
sürümle tohuma döndürür. Kapı `Architecture.Tests`'te (`AyarYalitimiKapisiTests`): alan ayarı yazan
(`field-settings`'e `PUT` ya da `vehicle_field_settings`'e SQL) her e2e dosyası bu klasörde olmalıdır.
Host ve modül testlerinin eşi aynı kapıdadır: ayara yazan test dosyası `finally` içinde
`ResetSettingsAsync`'i çağırır ya da kendi veritabanını kurar. *(Spec `0030` D15, D17.)*

### Paylaşılan yığında e2e — başka testin verisine dayanma

e2e dosyaları paralel koşar ve yerel yığın koşular arasında birikir; bir testin gördüğü sayfa başka
testlerin verisini de taşır. Üç kural *(spec `0034` D11)*:

- **Negatif iddia ölçtüğü bölgeye daraltılır** ve bölgenin önce görünür olduğu doğrulanır
  (`toBeVisible()`). `locator('body')` içinde "409" yok demek, başka bir testin aracının "98.409 km"
  kilometresiyle kırmızı verir; var olmayan ya da gizli bir bölgede negatif iddia ise boşuna yeşil geçer.
- **İki istemcili test iki istemcinin yüklenmesini bekler.** `goto` load olayında döner, form verisi
  bir etkide gelir; çakışmayı ölçen test yarışı kendi kurar (iki sekmede de eski değer görünene kadar
  bekler), şansa bırakmaz.
- **Sayfanın ilk sayfasına dayanan test verisini kendi kurar.** "İlk sayfada fiyatı sorulan bir kart
  var" gibi bir iddia birikmiş veriyle düşer: test ilanını panel ucundan kurar, koşuya özgü bir
  süzgeçle (ör. `mileageMin=mileageMax`) ona gider ve kartı kendi adresiyle bulur. Beklenen sırayı
  ayrı bir API okumasından değil sayfanın kendi yanıtından alır (`waitForResponse`). Ayrı bir okuma yalnız
  sayfa açılmadan önce kurulması gereken veri için kalabilir: `iletisim.spec`'in özel günü şubenin yerel
  tarihine göre hesaplanıp sayfadan önce yazılmalı; o okuma tarihi verir, sırayı vermez.

*Bilinen sınır (PM kararı, 2026-12-01):* dokuz dosya (`arac-duzenleme`, `arac-medyasi`, `evidence-0012a/b/c`,
`evidence-0023`, `parca-haritasi`, `toplu-eylem`, `yayin-akisi`) az önce kurduğu aracı tek bir
`/api/admin/vehicles?…&pageSize=100&sort=recently-added` okumasında şasesiyle arar. Araç saniyeler önce kurulur
ve kimliği zamana göre sıralı (UUID v7) olduğundan ilk 100'ün dışına düşmesi için arada 100'den fazla araç
kurulmalıdır; sıralama değişirse test yüksek sesle düşer. Sayfa döngüsü olan yerler sona dek okur ve 200 sayfada
"sayfalama bitmedi" ile düşer (`0034` D4).

### Bilinen, ölçülmüş kırılgan testler

Kırılgan bir test yeniden denemeyle, atlamayla ya da karantinayla **gizlenmez**: olduğu gibi kalır ve
haber vermeye devam eder. Burada adı, ölçülen oranı ve tanısıyla durur; kökü ayrı bir kartta düzeltilir.

| Test | Oran (yük altında, 150 tekrar × tur) | Tanı | Kart |
|---|---|---|---|
| `ComparePage.test.tsx` — "frontend-003 QA 2 BULGU-5: … çözülünce odak o sütunun model bağlantısına" | `0034` öncesi 4/600; `0034`'ten sonra 1/600, 3/450, 1/300; `0038` ölçüsü (aynı yöntem): düzeltmeden önce 5/600 (`FavoritesPage` 0/600), sonra 0/600 (`FavoritesPage` 0/600) | **Düzeltildi, `0038`; izleniyor.** Kök mekanizma 1: "tekrar dene" `pending`'i yazdıktan sonra, `retry`'nin commit'inden önce eski sonuçlarla koşan bir etki `pending`'i odaklamadan tüketiyordu. Tarayıcıda (Chromium, CPU 4×) hedefli tetikleyicilerle 800/800 yeniden üretildi, hepsi mekanizma 1; mekanizma 2 (bağlantının yeniden bağlanması) 0. `0038` D2: bekleyen yalnız `retrying` görüldükten sonra tüketilir; D4: `scope`/`fallback` `useEffectEvent` ile. Bir sonraki kapanışta yeniden ölçülür; 0 ise satır kalkar (D5). | `0038` |
| `Pano.test.tsx` — "0031/AC-11: her rol için bir kutu yalnız, kaydındaki ekran o role açıksa görünür …" | **aday, ölçülmedi** — `0034` QA 2'nin yük altındaki koşusunda 1/11 | Tanı yok: tekrar ölçüsü yapılmadı. Bu satır gözlemi kaydeder; ölçü ve tanı ayrı kartta. | — |
| `Talepler.test.tsx` — "0033/AC-43: 409 → görünüm kapanır, detay yeniden okunur, \"zaten silinmiş\" notu" | **aday** — `0034` QA 2'nin yük altındaki koşusunda 1/11; `0035` QA 2'nin yüksüz koşusunda 2/4 | Tanı yok. Yüksüz de düştüğü için sıradaki bakım kartının ilk işi. | sıradaki test bakımı |
| `VehicleCatalog.Tests` `YonetimListesiTests` — "0010b/AC-28: Ekleme ve güncelleme sıraları birbirinden farklı olan en az üç araçla, son güncellenen ve yeni eklenen sıralamaları farklı sıralar üretir" | **aday** — `0037` DEV'in yerel koşusunda 3/15 (`0037` dalı 2/10 trx'li + 1 trx'siz; `19ce47c` 0/10) | "Yeni eklenen" sıralaması `Vehicle.Id` azalan (`VehicleAdminQueries.cs:48-49`); kimlik `Guid.CreateVersion7()`, milisaniye altı rastgele. Test üç aracı art arda kaydediyor; ikisi aynı milisaniyeye düşünce sıraları rastgele. İki kırmızıda da yer değiştiren iki kimlik aynı milisaniye önekini taşıyor (`…da71…`, `…4a15…`). `0037` bu kodu değiştirmiyor; `19ce47c`'nin 0/10'u zamanlama. Ürün sorusu da var: aynı milisaniyede eklenen iki araç panelde kararsız sırada. | ürün kartı açıldı: "yeni eklenen sıralaması kararsız" |
| `e2e/evidence-0022.spec.ts:534` — "0022/AC-22 … mobil görünümde form iskeletinden gerçek forma geçiş sayfayı kaydırmaz" | CI'da 1 kırmızı (run 46683181197 deneme 2); yerelde 1,5 sn font bekletmesiyle 7/10 | Ana sayfa hero'sunda font değişimi düzeni kaydırıyor (CLS 0,13–0,18); test değil ürün. | ürün kartı açıldı: "ana sayfa hero font değişimi CLS" |

### CI kapıları — frontend

Pipeline'da frontend için **lint + build** zorunludur:
- tip kontrolü (`tsc --noEmit`) — hatasız,
- lint — hatasız (fiziksel CSS yön özellikleri ve hardcoded metin kuralları dâhil),
- production build — başarılı,
- **eksik çeviri anahtarı kontrolü** — `tr`/`ar`/`en` katalogları anahtar bazında eşit.

**Bu kontrolün ölçmediği şey:** katalogları birbirine karşı ölçüyor, yani **üçünde de**
eksik olan bir anahtar yeşil geçer. Ölçüldü: tek opsiyonel alanın etiketi üç katalogdan da
silindiğinde `check:locales` *"3 katalog, 274 anahtar — hepsi eşit"* dedi ve **0 ile**
çıktı. Eksikliğin ölçüsü katalogda değil, anahtarı ÜRETEN yerde yaşıyor.

Böyle bir anahtar kümesi kodda tanımlıysa kapısı **backend tarafındadır** ve kayıt
defterinin kendisini okur — ara bir temsil (düzenli ifadeyle kaynak tarama) kurulmaz.
Emsal: `VehicleCatalog.Tests/Domain/AlanEtiketiKapisiTests` — `VehicleFieldDefinitions`
üzerinden geçip her dilin kataloğunda (vitrin + panel dosyasının birleşimi, ADR `0013`)
`vehicle.field.<anahtar>` arar.

> **Bir testin `frontend/` altındaki bir dosyayı okuması bu durumda meşrudur.** Kuralın bir
> yanı kodda, bir yanı katalogta olduğunda tek taraftan ölçmek mümkün değildir. Koşulu:
> **hiçbir dil varsayılmaz** — `BuildingBlocks/Locale` etkin dil listesini dağıtım
> yapılandırmasına bırakıyor, bu yüzden diller sabit yazılmaz, var olan katalog dosyaları
> taranır. İkinci koşul: **kök yukarı yürünerek bulunur**, sabit sayıda `..` ile değil —
> sabit sayı derleme çıktısının derinliğine bağlıdır ve değiştiğinde test eksik çeviriyi
> değil kendi yolunu bildirir.
>
> Bu tür bir kapı `Theory` ile yazıldığında **vaka listesinin boşalmadığı ayrıca sınanır**:
> sıfır vakayla koşan bir `Theory` yeşildir ve kapı sessizce açılmış olur.

Birim testi frontend tarafında zorunlu değildir; saf mantık (biçimlendirme, hesaplama,
durum makinesi) içeren yardımcılar için yazılır.

---

## 4. Test Verisi

- Test verisi **her testte kendi içinde** kurulur. Paylaşılan seed'e bağımlı test yazılmaz.
- Object mother / builder deseni kullanılır; nesne kurulumu testin gövdesini boğmaz.
- Rastgele veri (`Faker`) yalnızca alakasız alanlar için. Test edilen alan **açıkça yazılır**.
- Tarih ve saat testlerinde `IClock` sabitlenir; gerçek saate bağlı test yazılmaz.
- **Sahte saatin başlangıcı takvimde sabit bir güne yazılmaz** — sabitlenen şey geçen
  SÜREDİR, mutlak tarih değil. Başlangıç gerçek saatten alınır (`DateTimeOffset.UtcNow`),
  ilerletme `Advance` ile yapılır. *Gerekçe ölçülmüş bir hatadır (2026-10-10):*
  `OturumBoruHattiTests`'in saati `2026-09-22`'ye sabitti; oturum çerezinin `Expires`
  değeri o saatten üretiliyor ama onu `HttpClient`'ın `CookieContainer`'ı **gerçek
  sistem saatiyle** değerlendiriyor. Takvim o tarihi geçince çerez doğar doğmaz ölü
  sayıldı ve sekiz test, kod beş gündür değişmediği hâlde kırmızıya döndü.
- Genel kural: **sahte saatten üretilen bir değer gerçek saatle karşılaştırılıyorsa,
  sahte saat gerçek saatten kopuk olamaz.** Çerez `Expires`, `Retry-After`, HTTP
  önbellek başlıkları ve imza geçerlilikleri bu sınıfa girer; yalnızca veritabanına
  yazılan domain zaman damgaları girmez.
- Para testlerinde **KWD (3 ondalık)** en az bir kez kullanılır — `decimal(_,2)` hatası
  yalnızca orada görünür.

---

## 5. Kırmızı Test

- Kırmızı test **atlanmaz** (`Skip` ile susturulmaz) ve geçici olarak silinmez.
- `Skip` kullanımı gerekçesini ve bir spec numarasını taşır; gerekçesiz `Skip` PR'ı reddeder.
- Kırmızı pipeline ile merge yapılmaz (`docs/git.md` § 4).
- Bir test kırıldıysa: önce **testin haklı olup olmadığı** sorulur. Test haklıysa kod
  düzeltilir; kriter değiştiyse **önce spec güncellenir**, sonra test, sonra kod.
  Test sessizce kodun yeni davranışına uydurulmaz.

---

## 6. Raporlama

Bir iş "bitti" denmeden önce PR açıklamasında şunlar bulunur:
- kriter → test eşleme tablosu,
- arayüz kriterleri için görsel kanıt bağlantıları,
- karşılanmayan kriterler ve nedenleri (varsa; "yok" yazılır, boş bırakılmaz),
- çalıştırılan test sayısı ve sonucu.

Test kırmızıysa **kırmızı denir, çıktısıyla birlikte.** Atlanan adım atlandı denir.
