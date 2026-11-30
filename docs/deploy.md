# Canlıya Alma

Bir galeriyi canlıya almanın tek yolu. Kararların gerekçesi ADR `0012`'de; burada
yalnız **ne yapılacağı** yazılı.

> **Bugün canlıya çıkışı engelleyen iki şey var** (ADR `0012` § Açık engeller):
> kurulum adımı her veritabanına bir **demo galeri ve iki uydurma şube** yazıyor ve
> bunları değiştirecek bir panel ekranı yok; barındırma da seçilmedi. Aşağıdaki adımlar
> paketin kendisini çalıştırır, ama siteyi ziyaretçiye açmadan önce § 5 okunmalı.

---

## 1. Gerekenler

| Bileşen | Not |
|---|---|
| Konteyner çalıştırabilen bir sunucu ya da platform | İmaj yalnız `linux/arm64`'te ölçüldü; `amd64` için § 7 |
| PostgreSQL 17 | Tek veritabanı; modüller kendi şemalarını kurar |
| S3-uyumlu nesne deposu + herkese açık okuma adresi (CDN) | R2, MinIO, S3. Kova önceden açılır |
| SMTP | Talep bildirimleri ve personel e-postaları buradan gider |
| TLS'i sonlandıran ters proxy | **Zorunlu** — oturum çerezi `Secure`, HTTP'de panele girilemez |

## 2. İmajı derle

Depo kökünde:

```bash
docker build -t cargall:<sürüm> .
```

İmajda sır ve galeriye özel değer **yoktur** (ADR `0012` / K2); aynı imaj her
kurulumda çalışır.

## 3. Yapılandırma

Bütün değerler ortam değişkenidir. `__` iki nokta yerine geçer
(`Identity__SeedAdmin__Password` = `Identity:SeedAdmin:Password`).

`appsettings.json`'daki değerler **geliştirme varsayılanlarıdır** (`localhost`). Aşağıdaki
"zorunlu" satırların bir kısmı orada bir değer taşıyor ve verilmezse uygulama
`localhost`'a bağlanmaya çalışır — o yüzden hepsi açıkça verilir.

### Sırlar — bir sır deposunda tutulur, hiçbir dosyaya yazılmaz

| Değişken | Değer |
|---|---|
| `ConnectionStrings__VehicleCatalog` | PostgreSQL bağlantı dizesi |
| `Identity__SeedAdmin__Password` | İlk Yönetici'nin parolası. Üretin: `openssl rand -hex 16`. İlk girişte değiştirilmesi zorunludur. Depodaki geliştirme parolaları reddedilir (ADR `0011`) |
| `Identity__TwoFactor__EncryptionKey` | 32 bayt, Base64: `openssl rand -base64 32`. **Kaybolursa bütün ikinci adım kurulumları çözülemez** — yedeklenir |
| `Notifications__Smtp__User`, `Notifications__Smtp__Password` | SMTP hesabı |
| `Notifications__Newsletter__UnsubscribeSigningKey` | Bülten çıkış bağlantılarının imza sırrı; 32 bayt, Base64: `openssl rand -base64 32`. **Değişirse eski bütün çıkış bağlantıları ve bekleyen teyit bağlantıları geçersiz olur** — eski bir bültenden çıkmak isteyen kişi "bağlantı geçerli değil" görür (teyit anahtarı da bu sırla türetilir, `0018` D28). Yedeklenir ve döndürülmez (`0018` D25) |
| `Media__Storage__AccessKey`, `Media__Storage__SecretKey` | Nesne deposu anahtarı |

### Kuruluma özel — zorunlu

| Değişken | Örnek |
|---|---|
| `Identity__SeedAdmin__LoginId` | `yonetici@galeri-alanadi.com` (giriş kimliği bir e-postadır) |
| `Notifications__PublicBaseUrl` | `https://galeri-alanadi.com` — **sitenin kökü** (`0004` D2): kanonik adres, dil alternatifleri, paylaşım önizlemesi, sitemap, robots.txt ve e-postalardaki bağlantılar. Yalnız `http`/`https`, **yol bölümü yok** (sondaki `/` önemsiz); geçersizse uygulama başlamaz. Site alan adının kökünde yaşar; alt dizinde barındırma desteklenmez |
| `Notifications__SetupNotificationAddress` | Yeni taleplerin bildirileceği adres |
| `Notifications__SenderAddress` | Gönderen adres; SMTP sağlayıcısında doğrulanmış olmalı |
| `Notifications__Smtp__Host`, `Notifications__Smtp__Port` | Sağlayıcının STARTTLS portu, genelde **587**. **Örtük TLS (465) desteklenmez** — uygulama yalnız STARTTLS ya da şifresiz bağlanır; 465 verilirse bağlantı kurulamaz ve bildirimler denemeleri tükenene kadar kuyrukta bekler |
| `Notifications__Smtp__UseStartTls` | `true` — geliştirme varsayılanı `false`; `false` ile kimlik bilgileri düz metin gider |
| `Media__Storage__ServiceUrl` | Deponun API adresi |
| `Media__Storage__Bucket`, `Media__Storage__Region` | |
| `Media__PublicBaseUrl` | Kovanın herkese açık okuma adresi, sonda `/` ile |
| `Media__WatermarkObjectKey` | Filigranın kovadaki anahtarı, ör. `private/brand/watermark.png` — **dosya önceden yüklenir** (galerinin logosu, saydam PNG) |
| `ForwardedHeaders__KnownProxies__0` ya da `ForwardedHeaders__KnownNetworks__0` | Ters proxy'nin adresi ya da ağı (`10.0.0.0/8`). Verilmezse panele girilemez, ve iki hız sınırı herkesi tek kişi sayar: talep sınırı bütün ziyaretçileri, giriş sınırı (10 dakikada 20 istek) bütün personeli (ADR `0012` / K4) |

### Kuruluma özel — varsayılanı olan

| Değişken | Varsayılan |
|---|---|
| `Localization__DefaultLocale` | `tr` |
| `Localization__EnabledLocales__0..n` | `tr`, `ar`, `en` |
| `Currency__Code`, `Currency__MinorUnitExponent` | `TRY`, `2` (KWD için `KWD`, `3`) |
| `Theme__…` | Varsayılan palet (ADR `0005`; ya tam ya hiç) |
| `GoogleMaps__EmbedApiKey` | *(yok)* — iletişim sayfasının tıkla-yükle haritası için Maps Embed API anahtarı (`0028` D7). Yoksa ya da boşsa harita kutusu basılmaz, her şubede yalnız "Google Haritalar'da aç" bağlantısı görünür. Kurulum ve kısıtlar § 5'te |
| `Logging__LogLevel__…` | `Microsoft.AspNetCore` için `Warning` (`appsettings.json`). **Çerçevenin istek günlüğü** (`Microsoft.AspNetCore.Hosting.Diagnostics`, "Request starting/finished") isteğin URL'sini **sorgu dizesiyle** yazar; talep formu anonimdir ve sorgu parametresindeki bir değer günlüğe girerdi. Bu yüzden uygulama o kategoriyi **her sağlayıcı için** `Warning`'e sabitler (`0029` AC-54; QA 2 BULGU-1): `Microsoft` ya da `Microsoft.AspNetCore` **önekiyle** yazılan kural, sağlayıcısız ya da sağlayıcıya özgü (`Logging__Console__LogLevel__Microsoft.AspNetCore`), onu açamaz (ölçüldü). Yalnız **tam kategori adıyla** (`Logging__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics` ya da `Logging__<Sağlayıcı>__LogLevel__Microsoft.AspNetCore.Hosting.Diagnostics`) bilerek açılır; o zaman kayıt **sorgu dizesini taşır** ve talep formu anonim olduğu için sorgudaki değerler günlüğe girer. İstek kaydı gerekiyorsa ters vekilin erişim günlüğü kullanılır ve sorgu dizesinin saklama süresi kısa tutulur (§ 5 "Erişim günlüğü") |
| `Identity__TwoFactor__Issuer` | `CarGallery` — personelin kimlik doğrulayıcı uygulamasında görünen ad; galerinin adı verilir |
| `Media__Storage__ForcePathStyle` | `true` (MinIO/R2 için doğru); sanal-host adresleme isteyen sağlayıcıda `false` |
| `Notifications__Newsletter__SendDayOfWeek`, `…__SendTimeUtc` | `Monday`, `07:00` — bültenin haftalık gönderim anı, **UTC** (yerel saat yaz saatinde kayar). Panelden değiştirilmez (`0018` D2, D13) |
| `Notifications__Newsletter__ConfirmationLinkHours` | `72` — teyit bağlantısının süresi |
| `Notifications__Newsletter__RequestLimit`, `…__RequestWindowMinutes` | `30`, `10` — aynı IP'den abonelik ucuna her istek (`0018` D9) |
| `Notifications__Newsletter__ValidRequestLimit`, `…__ValidRequestWindowMinutes` | `5`, `10` — aynı IP'den geçerli abonelik isteği |
| `Notifications__Newsletter__AddressConfirmationLimit`, `…__AddressWindowHours` | `3`, `24` — aynı adrese teyit iletisi |

Bülten değerlerinin hepsi `appsettings.json`'da durur; biri **boşaltılırsa** uygulama ayağa
kalkmaz (koda gömülü varsayılan yok — `0018` C14).

**Asla verilmeyecekler:** `Development__SeedShowcase`, `Development__SeedListingCount`,
`Development__SeedHomeTexts`, `Development__SeedGalleryProfile`. İlk ikisi demo ilan ve
`/seed-media` uçlarını açar; `Development__SeedHomeTexts` her başlangıçta galerinin panelden
yazdığı ana sayfa metinlerini her dilde 120/500 karakterlik ölçüm dolgusuyla EZER (`0022` D11,
yalnız `perf.yml`). `Development__SeedGalleryProfile` (galeri profili tohumu) her başlangıçta
galerinin panelden girilen profil verisini ölçüm dolgusuyla EZER: gerçek sosyal hesapları sınır
uzunlukta dolgu adreslerle, her aktif şubenin çalışma programını yirmi bir aralıklı dolgu
programla değiştirir; `0026` aynı bayrağa logoyu ekler; `0027` her aktif şubenin penceresine
üçer aralıklı 12 özel gün yazar ve şubenin özel günlerini EZER; `0028` e-postası ya da koordinatı
boş her aktif şubeye ölçüm dolgusu bir e-posta (`sube{n}@galeri.example.com`) ve koordinat yazar
(`0024` P9, `0025` P9, `0027` P10, `0028` P12, yalnız `perf.yml`). `Identity__PasswordIterations`'ı da
düşürmeyin; geliştirme betiği bunu hız için 1000'e çeker, üretim değeri 210.000'dir.

## 4. Sıra: önce kurulum adımı, sonra uygulama

```bash
# 1) Şema — her yeni sürümde, uygulamadan ÖNCE. Biter ve 0 ile çıkar.
docker run --rm --env-file <sır-dosyası> cargall:<sürüm> --migrate

# 2) Uygulama — 8080'de dinler, kök olmayan kullanıcıyla çalışır.
docker run -d --restart unless-stopped -p 8080:8080 --env-file <sır-dosyası> cargall:<sürüm>
```

> **`0019` (izin metni sürümü) içeren sürüme geçerken: eski uygulama `--migrate`'ten ÖNCE
> durdurulur.** Bu sürümün migration'ı `privacy`'nin yayındaki her dili için bir başlangıç
> sürümü yazar ve canlı metni o sürüme bağlar (`published_version_id`). Migration'dan sonra
> çalışmaya devam eden ESKİ uygulama sürüm yazmaz ve iki ayrı arıza bırakır:
>
> - **Bir dili taslaktan yayına alırsa** o dilin işaretçisi boş kalır: yeni uygulama o dilde
>   bırakılan her talebi reddeder (`500`, `0019` D14 — yanlış bir "yayında değildi"
>   yazılmaz).
> - **Yayındaki metni düzenlerse** işaretçi hâlâ başlangıç sürümünü gösterir ama canlı metin
>   artık o değildir: yeni uygulama bu uyuşmazlığı okuma anında yakalar ve o dilde talebi
>   yine reddeder (`0019` P13 — talep canlı metinle aynı olmayan bir sürüme bağlanmaz).
>
> **Kurtarma:** yeni uygulama çalışırken panelden o dilin metnini değiştirip kaydet **ya da**
> dili yayından kaldırıp yeniden yayına al; ikisi de yeni bir sürüm yazar ve talepler yeniden
> kabul edilir. **Bu sürümden sonra eski uygulama imajına dönülmez:** migration'lar geri
> alınamaz (`0019` D23) ve eski imaj aynı iki arızayı yeniden üretir. Sıra: (1) eski uygulamayı
> durdur, (2) `--migrate`, (3) yeni uygulamayı başlat. Bedel kısa bir kesinti penceresidir
> (`0019` C10, D15).

Kurulum adımı atlanırsa uygulama **başlamaz** ve hangi modüllerin eksik olduğunu yazıp
134 ile çıkar (ADR `0002`). Bu bir arıza değil, korumadır: yeniden başlatmak çözmez,
`--migrate` çözer.

Ters proxy `Host` başlığını değiştirmeden ve `X-Forwarded-For` + `X-Forwarded-Proto`
ekleyerek 8080'e iletir. Caddy örneği:

```
galeri-alanadi.com {
    reverse_proxy app:8080
}
```

## 5. Ziyaretçiye açmadan önce

1. **Galeri profili ve şubeler.** Kurulum adımı "Oto Galeri" adında, `1234567890` vergi
   numaralı bir demo galeri ve iki uydurma İstanbul şubesi yazar (ADR `0012` § Açık
   engeller 1). Spec `0020`'den beri bunlar **panelden** düzeltilir; site ziyaretçiye
   açılmadan önce, aşağıdaki ilk Yönetici girişinin hemen ardından:
   - **Panel → Galeri** (`/admin/gallery`): ticari unvan, vergi ve ticaret sicil numarası;
     görünen ad (varsayılan dilde zorunlu, diğer diller opsiyonel). Görünen ad sitenin
     üstünde ve ana sayfada görünür; ticari unvan görünmez.
   - **Panel → Şubeler** (`/admin/branches`): galerinin gerçek şubelerini açın, sonra demo
     şubeleri ("Kadıköy Şubesi", "Ataşehir Şubesi") **kalıcı olarak kapatın**. Başka aktif
     şube yokken hiçbir şube kalıcı kapatılamaz (B5): önce gerçek şubeyi açın. Demo
     şubenin adresini düzenleyip gerçek şube olarak kullanmak da mümkündür; adres
     kısaltması (`kadikoy-subesi`) kapatılan şubede de kullanılmış sayılır.
   - Bu adım atlanırsa ana sayfanın altlığında başkasının adresi ve telefonu görünür.
2. **Bülten — hukuki sorular (`0018` SS1–SS5).** Bülten aboneliği ana sayfada açık gelir ve
   teyit eden aboneye haftalık bülten gönderilir; kodda ayrı bir açma/kapama anahtarı yoktur.
   Site ziyaretçiye açılmadan önce galeri sahibi (gerekirse hukukçu) şunları cevaplar:
   ticari elektronik ileti / İYS kaydı yükümlülüğü, iletide zorunlu gönderici kimliği
   (unvan, adres, MERSİS), teyit etmemiş ve çıkmış adreslerin saklama süresi ve KVKK silme
   talebi, "üçüncü kişilerle paylaşılmaz" cümlesinin e-posta sağlayıcısıyla uyumu, bülten
   izninde metin sürümü kaydı. Kod izni, teyidi ve çıkışı zaman damgasıyla kaydeder; İYS'ye
   bildirim, saklama süresi ve yasal kimlik metni kodda YOKTUR.
3. **İlk Yönetici girişi.** `https://<alan-adı>/admin` → `Identity__SeedAdmin__LoginId`
   ve parola → parola değişikliği zorunlu → ikinci adım kurulumu zorunlu.
4. **Erişim günlüğü (`frontend-003` D15, D17).** Ters vekil ya da CDN erişim günlüğü tutuyorsa
   şu yolların saklama süresi **kısa** tutulur: `/api/catalog/showcase-listings/*` (ilan okumaları),
   `/{locale}/compare?listing=…` (karşılaştırma belgesi; en çok üç ilan adresi taşır) ve görsel
   okumaları (`Media__PublicBaseUrl`'in kökü ya da önündeki CDN). Favoriler
   ekranı aynı ziyaretçiden aynı anda 24'e kadar ilan okuması yapar; bu okumaların zamanlaması
   ziyaretçinin hangi araçlarla ilgilendiğini gösterir ve IP adresiyle birlikte KVKK açısından
   kişisel veriyle ilişkilendirilebilir. Uygulamanın kendisi istek yolu günlüğü yazmaz.
5. **Galeri okuması kenarda önbelleğe alınmaz (`0027` D8, D17).** Önde bir CDN ya da önbellekli
   ters vekil varsa `/api/dealership/gallery` için kenar önbelleği kapatılır ve uygulamanın
   `Cache-Control: no-store` başlığı korunur. Yanıt zamana bağlıdır ("şu an açık" ve "Bugün");
   kenarda önbelleğe alınırsa altlık bayat bir "açık" basar.
6. **Harita anahtarı (`0028` D7, D18, SS1).** İletişim sayfasının haritası Google'ın resmî Maps Embed
   API'siyle gömülür. Anahtar olmadan sayfa çalışır; her şubede yalnız "Google Haritalar'da aç"
   bağlantısı görünür.
   - Google Cloud'da bir proje ve faturalandırma hesabı açın; **Maps Embed API**'yi etkinleştirin
     (Google bu kullanım için ücret almıyor, ama faturalandırma hesabı istiyor).
   - Anahtarı oluşturun ve iki kısıtla daraltın: **HTTP yönlendiren (referrer)** ile sitenin köküne
     (`https://<alan-adı>/*`) ve **API kısıtı** ile yalnız Maps Embed API'ye. Anahtar sır değildir
     (harita açan her ziyaretçi iframe adresinde görür), ama kısıtsız bir anahtar başka sitelerde
     kullanılabilir.
   - Anahtarı `GoogleMaps__EmbedApiKey` olarak verin. Uygulama anahtarı yalnız gömme adresine
     yazar; hiçbir belgeye, yapısal veriye ya da günlüğe yazmaz.
   - **CSP:** ters vekil bir `Content-Security-Policy` eklerse `frame-src https://www.google.com`
     gerekir; yoksa harita kutusu boş kalır. Uygulamanın kendisi CSP başlığı yazmaz.
   - **Çerez politikası (sahip işi):** harita tıklanınca Google çerez bırakabilir. Çerez politikası
     buna göre güncellenmelidir; örnek metin "üçüncü taraf çerez yok" diyorsa artık doğru değildir
     (`0028` X8). Haritayı açmak ziyaretçinin eylemidir ve onay hiçbir yerde saklanmaz.
   - **Şube e-postası herkese açıktır** (`0028` D8, SS2): iletişim sayfasında görünür ve talep
     bildirimleri de bu adrese gider.
7. **Alan ayarına bağlı vitrin yolları kenarda önbelleğe alınmaz (`0030` D9).** Önde bir CDN ya da
   önbellekli ters vekil varsa `/api/catalog/field-settings` ve `/api/catalog/showcase-listings/{slug}`
   (ilan detayı) için kenar önbelleği kapatılır ve uygulamanın `Cache-Control: no-store` başlığı
   korunur. Yönetici panelden bir alanı gizlediğinde ya da açtığında değişiklik bir sonraki istekte
   görünmelidir; kenarda önbelleğe alınırsa gizlenen bilgi önbellek süresince vitrinde kalır.
8. **Talepler — KVKK (`0032` D11, D12, D19; `0033` D10, D11, D15, D23).** Panelde talep listesi ve detayı açıldı
   (Yönetici ve Satış Danışmanı). Kuruluma açmadan önce:
   - **Saklama süresi bir sahip sorusudur.** Talebin kişisel verisinin ne kadar tutulacağına hukuk karar
     verir; avukata sorulacaklar listesine girer. Otomatik silme yok (`0033` X1).
   - **Kişisel bilgileri silme** (`0033`). Bir kişi verisinin silinmesini isterse **Yönetici** talebin
     sayfasında "Kişisel bilgileri sil" düğmesine basar ve onaylar. Ad, telefon, e-posta ve mesaj kalıcı olarak
     silinir; talep kaydı (araç, şube, tarih) kalır. Silme geri alınamaz; kimin ve ne zaman sildiği talepte ve
     günlükte (`lead.anonymized`) kalır. Aynı kişinin diğer talepleri detayda bağlantı olarak listelenir ve her
     biri ayrı silinir. Satır silinmez: `leads` tablosunda silme tetikleyicisi var.
   - **Sistem dışındaki kopyalar** (`0033` D11) — silme bunlara ulaşmaz:
     - SMTP sağlayıcısının gönderim günlüğü ve gönderilmiş kopyaları alıcı adresini taşır. Sağlayıcının saklama
       ayarı kısa tutulur; silme talebinde sağlayıcıya ayrıca başvurulur.
     - Ziyaretçinin ve şubenin gelen kutusu sistemin dışındadır. Galeri iletisi ziyaretçinin bilgisini taşımaz;
       ziyaretçi iletisi yalnız ziyaretçinin kendisine gider.
     - Ters vekilin erişim günlüğünde silme ucu (`POST /api/admin/leads/{id}/anonymize`) yalnız talep kimliği
       taşır.
     - Mailpit yalnız geliştirme ve CI ortamıdır; canlıda yoktur.
     - **PostgreSQL sunucu günlüğü:** kısıt ihlallerinde sunucu `DETAIL: Failing row contains (…)` satırını yazar ve
       bu satır kolon değerlerini taşır. Sunucu günlüğünün saklama süresi kısa tutulur; `log_min_error_statement`
       ayarı (hangi hatanın komut metniyle yazılacağı) operatör kararıdır.
   - **Güvencenin sınırı** (`0033` D3): anonimleştirme güvencesi DML'e karşıdır. Uygulama rolü tablo sahibi olduğundan
     DDL ile (`DISABLE TRIGGER`, `session_replication_role`) aşılabilir; ayrı migration rolü barındırma kararıyla gelir.
   - **Diskteki eski sürümler** (`0033` D10): `UPDATE` PostgreSQL'de eski satır sürümünü hemen silmez; `VACUUM`
     çalışana kadar veri dosyasında, ayrıca WAL'de ve varsa WAL arşivinde (yedek zinciri) durur. Uygulama
     `VACUUM` çalıştırmaz. Silme talebinden sonra operatör `VACUUM leads.leads` komutunu elle çalıştırabilir. WAL
     arşivinin saklama süresi yedek saklama süresiyle aynı avukat sorusudur.
   - **Günlük saklama süresi** (`0033` D23): silmeden önce yazılmış günlük satırları silinemez; günlük
     barındırmanın dosyası ya da toplayıcısıdır. `0032` D11'den beri talep yüzeyleri günlüğe kişisel değer
     yazmaz. Günlük saklama süresi kısa tutulur ve avukat sorusudur. `lead.anonymized` satırları geri yükleme
     yordamı için (§ 6) o süre boyunca gerekir.
   - **Avukata sorulacaklar** (`0033` D15): talep saklama süresi; yedek ve WAL arşivi saklama süresi; bülten
     kaydının silinip silinmeyeceği (`0033` X2: bülten aboneliğine bu düğme dokunmaz); `lead.detail_viewed` ve
     `lead.anonymized` günlük satırlarının saklama süresi.
   - **Erişim kaydı:** bir talep detayı her açıldığında uygulama günlüğüne `lead.detail_viewed` olayı
     yazılır (yalnız talep ve personel kimliği). Bu satırların saklama süresi barındırmanın günlük
     ayarına bağlıdır ve kişisel verinin saklama süresiyle birlikte kararlaştırılır.
   - `/api/admin/leads/{id}` adresi erişim günlüğünde yalnız bir kimlik taşır; liste adresi yalnız
     `?page=`. Ada göre arama yok (`0032` X4, D23).
   - **`Microsoft.AspNetCore` `Debug`'a açılırsa istek yolu günlüğe girer;** panel yolları yalnız kimlik
     taşır. Sorun giderme için açılan seviye iş bitince geri alınır.
9. **Duman testi:**

   | İstek | Beklenen |
   |---|---|
   | `GET /tr/` | `200` |
   | `GET /ar/` | `200`, `<html lang="ar" dir="rtl">` |
   | `GET /tr/contact` | `200`, şubelerin adresi, telefonu ve "Google Haritalar'da aç" |
   | `GET /seed-media/cover-1.svg` | `404` — geliştirme yüzeyi kapalı |
   | Tarayıcıdan panel girişi (`https`) | Parola değiştirme ekranı |

## 6. Yedek

- **Veritabanı:** düzenli `pg_dump`; geri yükleme en az bir kez denenmiş olmalı.
- **Nesne deposu:** orijinal fotoğraflar `private/` önekinde ham saklanır (`docs/architecture.md`
  § Karar Defteri); türevler onlardan yeniden üretilebilir, orijinaller üretilemez.
- **`Identity__TwoFactor__EncryptionKey`:** veritabanı yedeğiyle **ayrı** yerde. Anahtarsız
  yedek, ikinci adımı kurulmuş her hesabı kilitli geri getirir.
- **`Notifications__Newsletter__UnsubscribeSigningKey`:** aynı biçimde ayrı yerde. Yeni bir
  sırla geri yüklenen kurulumda gönderilmiş bütün bültenlerin çıkış bağlantısı çalışmaz.
- **Silinen talep bilgisi** (`0033` D10): yedek, silinen kişisel bilgiyi yedeğin saklama süresi boyunca taşır;
  yedek saklama süresi avukat sorusudur (§ 5 madde 8).
- **Geri yükleme yordamı** (`0033` D5, D10): yedekten geri dönüldüyse, yedek anından SONRAKİ `lead.anonymized`
  günlük satırlarının `LeadId`'leri panelde yeniden silinir (talep sayfası → "Kişisel bilgileri sil"). Geri yükleme
  denemesinde ("en az bir kez denenmiş") bu adım da denenir.
- **Sürüm geri alma — talep silme kayıtları** (`0033` D22): `LeadAnonymization` migration'ı geri alınacaksa
  (`Down`) önce silme kayıtları dışa aktarılır:

  ```sql
  COPY (SELECT id, anonymized_at, anonymized_by_staff_id FROM leads.leads WHERE anonymized_at IS NOT NULL)
    TO '/yedek/talep-silme-kayitlari.csv' WITH CSV HEADER;
  ```

  `Down` tetikleyiciyi, iki kısıtı ve iki kolonu kaldırır; silinen iletişim bilgisi geri GELMEZ, yalnız "kim, ne
  zaman" kaybolur. Migration yeniden ileri alındığında kayıtlar `UPDATE leads.leads SET anonymized_at = …,
  anonymized_by_staff_id = … WHERE id = …` ile geri yazılır (tetikleyici bu yazıma izin verir: satırın
  `anonymized_at`'i o an `NULL`'dır). Yalnız kod geri alınıp migration bırakılırsa eski kod iki kolonu okumaz;
  tetikleyici ve kısıtlar eski kodun hiçbir yazımını reddetmez.

## 7. Doğrulandı / doğrulanmadı

2026-11-18'de imaj yerelde canlıya benzer koşuldan geçirildi: boş veritabanı,
geliştirme bayrakları kapalı, üretim parola maliyeti, önde TLS'i sonlandıran Caddy.

**Doğrulandı:** kurulum adımı 0 ile çıkıyor · kurulum adımı atlanınca uygulama 2 sn'de
134 ile çıkıyor · `/tr/`, `/ar/`, `/en/`, `/tr/cars` 200 · `/seed-media` 404 · brotli
sıkıştırması açık · imajda tzdata ve ICU var · `https` üzerinden tarayıcıyla giriş ve
zorunlu parola değişikliği çalışıyor, oturum çerezi `Secure` + `SameSite=Strict`.

**Doğrulanmadı:** gerçek bir barındırma sağlayıcısı · gerçek SMTP ile e-posta teslimi ·
gerçek R2/S3 ile fotoğraf yükleme · `linux/amd64` derlemesi (ölçüm `arm64` makinede) ·
şema başına ayrı veritabanı rolü (`docs/architecture.md` § Karar Defteri; bugün iki adım
aynı bağlantı dizesiyle çalışıyor) · yük altında davranış.
