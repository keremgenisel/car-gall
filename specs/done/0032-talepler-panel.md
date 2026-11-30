# 0032 — Panelde talepler ve Pano'nun talep/bülten kutusu

| | |
|---|---|
| **Durum** | Tamamlandı (2026-11-30) — kararlar ve kriterler #158 → `ee861fe`, uygulama #159 → `4abfa21` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `Leads`: iki yeni yönetim okuma ucu (liste, detay), erişim günlüğü satırı · `Notifications`: bülten özeti ucu · `VehicleCatalog.Contracts`: ilan → araç kimliği okuması · `Identity.Contracts`: yeni `LeadsPolicy` · Frontend: panel rotası `shared/lib/route.ts`, `shared/lib/adminAccess.ts`, yeni Talepler ekranları (`features/leads/admin`), Pano kayıt defterine dördüncü kayıt · `docs/architecture.md` § 1 ve § 7 · `docs/deploy.md` |
| **Bağımlı spec'ler** | `0005` (**D1**, R13, X4, **X5**) · `0006` (C18/AC-23 rota taraması, C19) · `0009` (D1 dar projeksiyon, AC-25) · `0017` (AC-111, AC-113) · `0018` (abonelik durumları, X6, AC-99 yaprak) · `0019` (L8, **AC-55** bağımlılık haritası) · `0029` (AC-53 "değer günlüğe girmez", iki hata biçimi) · `0030` (D9 `no-store`, kapı dersleri) · `0031` (**D2**, **D4**, D8, D16, D18, AC-11, **AC-61**, AC-72) |
| **Karar bekliyor** | yok — D1–D22 Proje Yöneticisi kararı (2026-11-30, dört ek şartla: (a)–(d); şartların karşılığı D23, D24; CLARIFY kararlarının karşılığı D25, D26); SS1–SS6 sahip kararı (2026-11-30). |

> **Sahibin cevapları (2026-11-30):** altısı da önerilen seçenek. D'ler zaten bunlara göre yazılmıştı;
> kriter değişmedi.
> - **SS1 (a):** Yönetici ve bütün satış danışmanları, bütün şubeler; İçerik Editörü hiçbir talebi
>   görmez (D2, D3).
> - **SS2 (a):** listede ad var, telefon, e-posta ve mesaj yalnız detayda; Pano kutusunda ad yok
>   (D4, D16).
> - **SS3 (a):** durum akışı bu kartta yok (X1).
> - **SS4 (a):** anonimleştirme sonraki kartta; saklama süresi avukata sorulacaklar listesine girer
>   (X2, X3, D19).
> - **SS5 (b):** erişim kaydı sistem günlüğüne (D12).
> - **SS6 (a):** bülten için etkin abone ve teyit bekleyen (D8).
>
> **Proje Yöneticisi kararı (2026-11-30):** D1–D22 onaylandı. Dört ek şart işlendi ve her biri bir
> kritere döndü:
> - **(a)** adres satırında kişisel veri yok; liste ucu yalnız `page` ve `pageSize` alır, tanımadığı
>   parametreye `422` döner: D4, D23 → **AC-94**, **AC-95**, **AC-96**;
> - **(b)** Pano kutusunun isteği ad ve iletişim bilgisi taşımaz; kutunun kendi dar ucu var, sözleşme
>   ve SQL'de ölçülür: D16, D24 → **AC-97**, **AC-98**, **AC-99**, **AC-100**;
> - **(c)** `pageSize` üst sınırı Leads'te sabit (100) ve kırpılır; detay ucu yetkisiz role her
>   kimlikte aynı `403`'ü döner: D4, D5 → **AC-101**, **AC-102**, **AC-103**;
> - **(d)** sabotaj kataloğu en az 20 satır; DEV kendi biçimleriyle genişletir, QA 2 ayrıca dener:
>   D11 → **AC-104**.
>
> Ek karar (2026-11-30): kılavuz olmayan kimlik yetkili role `404` döner: D5 → **AC-105**.
>
> Ek karar (2026-11-30, CLARIFY'dan sonra): `EmailAddress.ToString` değişikliğinin riski. Adresin tek
> yolu `Value`; depo taraması D25'te; teslimat Mailpit'te uçtan uca ölçülür: **AC-113–AC-116**. D21'in
> "e2e teyit iletisini okuyamaz" cümlesi yanlıştı ve düzeltildi; AC-88 teyidi de ölçer.
>
> **CLARIFY (QA 1, 2026-11-30):** 6 bulgu (0/2/4). Proje Yöneticisi kararıyla hepsi işlendi:
> - B1: Context ve Tuzak 1 düzeltildi; kişisel veri taşıyan kayıtların `ToString`'i "[gizli]" basar,
>   bunu çalışma anında bir kapı ölçer: D25 → **AC-106**, **AC-107**, **AC-108**; AC-44 yeniden
>   yazıldı; S6 ve S11 DTO'lara yönlendirildi;
> - B2: D11'in yakalayıcısı üretim filtreleriyle tanımlandı: **AC-109**; `docs/deploy.md` notu (D19,
>   AC-91);
> - B3: D10'a `422` ve `404` kodları ile eşlemeleri;
> - B4: D14'ün sayfalama metni;
> - B5: `canAccess` kapalı başlar ve her görünüm açık bir kümededir: D26 → **AC-110**, **AC-111**,
>   **AC-112**; test tablosuna satır;
> - B6: D12'de kaydın yazılma yeri; AC-43'e satır.
>
> Var olan numaralar değişmedi. AC-1–AC-4, AC-6, AC-12, AC-13, AC-22, AC-23, AC-72, AC-74 ve AC-75
> şartlara göre yeniden yazıldı.

> **Kaynak:** `0031` SS1'de sahibin seçtiği dördüncü kutu, "son gelen talepler ve bülten abone sayısı"
> (sahip kararı, 2026-11-29). Proje Yöneticisi kutuyu `0031`'den ayırdı. Gerekçe: talepler bugün
> panelde hiç yok; kişisel veri okuma yetkisi, KVKK ve liste ekranı kendi spec'ini istiyor.
> `0031` main'de: #156 → `3d91092`, Pano kutu kayıt defteri `0031` D4.

---

## Intent

Bir ziyaretçi araç sayfasından talep bıraktığında, bugün galeri bunu yalnız şubeye giden e-postadan
öğreniyor. Panelde talepleri görecek bir yer yok. E-posta kaybolursa ya da şube adresi yanlışsa talep
de kayboluyor; geçen hafta kaç talep geldiğine kimse bakamıyor.

Bu kartla galeri yöneticisi ve satış danışmanı panelde talepleri en yenisi üstte görür, birini açıp
müşteriyi arar. Girişte Pano'da son talepler ve bültenin kaç kişiye gittiği görünür.

Talepte müşterinin adı, telefonu ve e-postası var. Bunları yalnız işi gereği görmesi gerekenler
görür. Liste ekranı gerekenden fazlasını göstermez. Bu bilgiler sistem günlüklerine yazılmaz.

Başarının ölçüsü: yöneticinin tek bir e-postaya bakmadan son talebi panelde bulup müşteriyi
arayabilmesi, ve içerik editörünün hiçbir talep bilgisine ulaşamaması.

---

## Requirements

- **R1.** Yönetici ve Satış Danışmanı panelde **talep listesini** görür (SS1). En yeni talep üstte
  durur, liste sayfalara bölünür.
- **R2.** Listede her talebin tarihi, tipi, ilgilenilen araç, şube, müşterinin adı ve talebin durumu
  görünür. Telefon, e-posta ve mesaj listede görünmez (SS2).
- **R3.** Bir talep açıldığında **talep detayı** görünür:
  - müşterinin adı, telefonu, e-postası ve mesajı;
  - talebin tipi, durumu, tarihi, dili ve şubesi;
  - iletişim izni ve aydınlatma metni kaydı (L7, L8);
  - talep anındaki araç bilgisi ve fiyatı (L2); araç hâlâ kayıtlıysa onun düzenleme ekranına bağlantı.
- **R4.** Kişisel bilgileri anonimleştirilmiş bir talep listede ve detayda **kalır** (L6). Kişisel
  alanların yerinde "anonimleştirildi" yazar.
- **R5.** İçerik Editörü talep listesini, detayı ve Pano'nun talep kutusunu görmez. Sunucu bu üç
  okumayı ona reddeder (SS1).
- **R6.** Pano'ya bir **talep ve bülten kutusu** eklenir (`0031` D4: tek kayıt). Kutuda en çok beş
  son talep ve bülten sayıları görünür. Kutuya müşterinin adı ve iletişim bilgisi hiç gelmez. Kutu yalnız Talepler ekranını görebilen role görünür;
  görünmeyen kutunun isteği gitmez (`0031` AC-11 deseni).
- **R7.** Bülten sayısı iki sayıdır (SS6). **Etkin abone**, teyit etmiş ve çıkmamış kişidir; bülten
  ona gider. **Teyit bekleyen**, teyit bağlantısının süresi hâlâ geçerli kişidir.
- **R8.** Talebin kişisel bilgileri hiçbir uygulama günlüğüne yazılmaz (`docs/conventions.md` § 12,
  `0029` AC-53).
- **R9.** Bir talep detayı her açıldığında uygulama günlüğüne kimin hangi talebi açtığı yazılır
  (SS5). Kayıtta yalnız kimlikler bulunur.
- **R10.** Talep durumu panelden değiştirilmez, talep panelden silinmez ve anonimleştirilmez (SS3,
  SS4). Bu kart yalnız okuma yüzeyidir.

---

## Constraints

### Uyulması zorunlu

- **C1.** Talep verisinin tek yazma sahibi `Leads`'tir (`docs/architecture.md` § 2). Bu kart yazma
  yolu açmaz. Yeni uçlar yalnız `GET`'tir.
- **C2.** `Notifications` yaprak kalır: hiçbir modül ona senkron bağımlı olmaz (`0018` AC-99,
  § 1 haritası). Bülten sayısını `Notifications`'ın kendi ucu verir. `Leads` bülteni bilmez.
- **C3.** Modüller arası okuma yalnız `X.Contracts` üzerinden ve tek atlamadır (Yasak Listesi 7,
  13). `Leads → Dealership` bağı `0019`'da kaldırıldı; geri gelmez (D7).
- **C4.** Rol kısıtı politikaların tek kaynağındadır: `AdminSurface` ve `IdentityModule`. Modüller
  rol kodu karşılaştırmaz (`0017` AC-113 deseni).
- **C5.** Liste sorgusu bütün `Lead` agregatını belleğe indirmez. Projeksiyon SQL'dedir ve listenin
  göstermediği kişisel kolonları (`phone`, `email`, `message`) seçmez (`0009` D1).
- **C6.** Yanıtlar `Cache-Control: no-store` taşır (`0030` D9). Kişisel veri öndeki bir önbellekte
  durmaz.
- **C7.** Kişisel veri günlüğe girmez: mesajda, parametrede, kapsamda (scope) ya da istisna metninde
  (`docs/conventions.md` § 12). Ölçü çalışma anındaki işaret değeridir (D11).
- **C8.** Sayfalama tek tiptir: `?page=&pageSize=` ve `PagedResult<T>`. Üst sınırı aşan istek kırpılır,
  hata dönmez (`docs/conventions.md` § 3).
- **C9.** Yeni migration yok. `leads` ve `notifications` şemaları değişmez (D4).
- **C10.** Personelin şubesi bir yetki sınırı değildir (`Staff.cs` C2). Danışman bütün şubelerin
  taleplerini görür (D3, SS1).
- **C11.** Adres satırı ve sorgu dizesi kişisel veri taşımaz (D23).

### KAPSAM DIŞI

- **X1.** **Talep durumu akışı ve danışman ataması** (L4, L5: `Yeni → Atandı → İletişimde →
  Sonuçlandı`). *Neden:* SS3. L4 atamayla başlar, L5 pasifleştirilen personelin taleplerini yeniden
  atar. Tek bir "görüşüldü" düğmesi L4'te olmayan bir anlam üretirdi. Kendi kartı olur.
- **X2.** **KVKK anonimleştirme eylemi** (`0005` X4). *Neden:* SS4. Geri alınamaz bir eylem; onay
  adımı, yalnız Yönetici yetkisi ve kendi kaydını ister. Öneri: hemen sonraki kart. Bu kart
  anonimleştirilmiş talebi doğru basar (R4).
- **X3.** **Saklama süresi ve otomatik silme.** *Neden:* SS4. Süreyi hukuk belirler. Kurulum listesine
  sahip sorusu olarak girer (D19).
- **X4.** **Filtre ve arama** (tipe, şubeye, tarihe, ada göre). *Neden:* bugünkü hacimde sıralı
  liste yeterli. Ada göre arama kişisel veriyi sorgu dizesine, yani erişim günlüğüne taşırdı
  (`docs/deploy.md` § 5 madde 4).
- **X5.** **Abone listesi ve dışa aktarma** (`0018` X6). *Neden:* kutu yalnız sayı gösterir. Abone
  e-postası panele gelmez.
- **X6.** **Panelde erişim geçmişi ekranı.** *Neden:* SS5. Kayıt uygulama günlüğüne yazılır. Panelde
  okumak `Audit` modülünü ister ve o modül yok.
- **X7.** **Danışmanı kendi şubesiyle sınırlama.** *Neden:* C10. Şube bazlı yetki V1'de yok. Bu, rol
  modelini bir izin motoruna çevirmek demek (`Staff.cs`).
- **X8.** **Dışa aktarma (CSV, Excel) ve yazdırma görünümü.** *Neden:* kişisel veriyi panelin dışına
  çıkarır. Ayrı bir KVKK değerlendirmesi ister.
- **X9.** **Araçsız genel talep** (`0005` X11). *Neden:* bugün talep her zaman bir ilana bağlı.
- **X10.** **Yeni talep için panel içi bildirim, sayaç rozeti ya da canlı güncelleme.** *Neden:* Pano
  açılışta okur (`0031` D16). Anlık bildirim e-postada var (`0009`).

---

## Context

### Bugünkü durum (kodda doğrulandı, main @ `3d91092`)

**Leads modülü**
- Tek uç `POST /api/leads` (`LeadEndpoints.cs:17`). Okuma yüzeyi bilerek yok: `0005` D1 / X5 bunu
  "kimlik doğrulama yok, korumasız liste kişisel veriyi açar" diye kapattı. `Identity` ve
  `/api/admin` koruması artık var (`0006`); X5'in nedeni kalktı.
- `Lead` (`Domain/Lead.cs`) şu alanları taşır:
  - `Type`, `Status` (her zaman `New`; geçiş kodu yok), `BranchId`, `SubmittedLocale`, `ConsentGiven`;
  - `PrivacyNoticeStatus` + `PrivacyNoticeVersionId` (L8), `IdempotencyKey`, `CapturedAt`;
  - `Contact`: `FullName`, `Phone`, `Email`, `Message`, hepsi null olabilir;
  - `Vehicle`: `ListingId`, `CanonicalModelName`, `PriceOnRequest`, `PriceAmount` (decimal(19,4)),
    `PriceCurrencyCode`, `PriceMinorUnitExponent`.
- `Anonymize()` dört kişisel alanı boşaltır (`ContactDetails.Erase`). Kodda onu çağıran **yok**.
- `leads` tablosunda bir `DELETE` tetikleyicisi var (`AddLeadDeleteGuard`). Satır silinmez.
  `UPDATE` serbesttir; testler anonimleştirilmiş satırı doğrudan yazabilir.
- İndeksler: `idempotency_key` (tekil) ve `branch_id`. `captured_at` üzerinde indeks yok.
- `LeadStatus` = `New 1, Assigned 2, InContact 3, Concluded 4`.
- `LeadType` altı değer taşır. `TradeIn` kabul edilmiyor (`LeadTypePolicy`), yani veritabanında
  `trade_in` tipli talep olamaz. `LeadTypeCode` kodları `information_request` biçiminde.
- `LeadProblems.From` hız sınırı dışındaki her hatayı `422` yapar (`LeadProblems.cs`). Bir
  `not_found` kodu bugün yok.
- `ContactDetails` ve `VehicleSnapshot` birer `readonly record struct`. Üyeleri `internal`; derleyicinin
  ürettiği `PrintMembers` yalnız **public** üyeleri basar. Bu yüzden `{Contact}` bugün kişisel veri
  basmaz (QA 1 B1, ölçüldü). Bir üye `public` yapıldığı gün basmaya başlar.
- Asıl risk konumsal (positional) kayıtlarda. Konumsal parametreler tür `internal` olsa bile
  **public** özellik olur ve `ToString()` onları basar. Bugün kişisel veri basan kayıtlar:
  - `CaptureLeadRequest` ve `CaptureLeadCommand`: ad, telefon, e-posta, mesaj;
  - `Leads.Contracts`'taki `LeadNotificationDto`: e-posta.
- `EmailAddress.ToString()` elle yazılmış ve **adresin kendisini** döndürür (`EmailAddress.cs:55`).
  Kodda bu dönüşüme dayanan bir yer bulunamadı; çağıranlar `.Value` kullanıyor.
- Bu kartın yeni DTO'ları (`LeadAdminListItemDto`, `LeadAdminDetailDto` ve iletişim alt kaydı) public
  konumsal kayıt olacağından aynı riski taşır (D25).
- Bildirim tarafının dar okuması (`LeadNotificationQueries`) projeksiyonu SQL'e yazıyor. Desen
  aynen kullanılır.

**Notifications (bülten)**
- `NewsletterSubscription.Status` = `PendingConfirmation 1, Active 2, Unsubscribed 3`.
- `normalized_email` tekil, yani **bir satır = bir adres**. `status` üzerinde indeks var.
- Bülten yalnız `Active` olana gider (`NewsletterPeriodProcessor.cs:134`).
- Teyit bağlantısının süresi geçince satır `PendingConfirmation`'da kalır
  (`ConfirmationExpiresAt <= now`). Yeniden abone olmak satırı yeniden beklemeye alır.
- Çıkış `Unsubscribed` yapar; `ConfirmedAt` dolu kalır. "Onaylanmış" ile "etkin" bu yüzden aynı şey
  değil (D8).
- Bugün hiçbir yönetim ucu yok. Uçlar `/api/newsletter/{subscriptions,confirmations,unsubscriptions}`.

**Kimlik ve yetki**
- Politikalar: `AuthenticatedPolicy`, `ManagerPolicy`, `ContentPolicy` (`IdentityModule.cs:201-215`).
  Talep için bir politika yok.
- Oturum `ClaimTypes.NameIdentifier` = `StaffId` taşır (`SessionAuthenticationHandler.cs:62`).
- Rol değişikliği `SecurityStamp`'i döndürmüyor (`0031` Context). Rolü düşürülen danışmanın açık
  oturumu bir sonraki istekte `403` alır.
- `/api/admin` altındaki her ucun oturumsuz `401` döndüğünü **rotaları tarayan** bir test ölçüyor
  (`YonetimYuzeyiKorumasiTests`, `0006` AC-23). Yeni uçlar kendiliğinden bu taramaya girer.

**Modül bağları**
- `Leads.csproj` → `Leads.Contracts`, `VehicleCatalog.Contracts`, `VehicleReference.Contracts`,
  `Content.Contracts`. `Identity.Contracts` **yok**.
- `Notifications.csproj` → `Leads`, `Dealership`, `VehicleCatalog`, `VehicleReference` sözleşmeleri.
  `Identity.Contracts` **yok**.
- `0019/AC-55` (`IzinMetniMimariTests.cs:156`) Leads satırını **sabit bir listeyle** de doğrular:
  `["Content", "VehicleCatalog", "VehicleReference"]`. `Identity.Contracts` eklenince bu satır kırılır
  (test tablosu).
- `VehicleCatalog`, `Content` ve `Dealership` zaten `Identity.Contracts`'a bağlı. § 1 haritası
  bunu göstermiyor; test yalnız Leads satırına ve Dealership'in gelen listesine bakıyor.
- `NoStoreEndpointFilter`, `VehicleCatalog`'un `internal` sınıfı. `BuildingBlocks`'ta ASP.NET Core
  referansı yok (yalnız EF ve `Extensions.*`). `Dealership` başlığı işleyicide yazıyor
  (`PublicGalleryEndpoints.cs:35`).
- `Listing.VehicleId` var (`Domain/Listing.cs:68`). İlan kimliğinden araç kimliğine giden bir
  sözleşme yok.
- Şube adları: `GET /api/admin/branches` `AuthenticatedPolicy` ile açık ve kapalı şubeler dâhil
  **hepsini** döner (`BranchEndpoints.cs:27`, `BranchQueries.ListAsync`).

**Panel**
- `canAccess` bilinmeyen bir ekrana `true` döner (`adminAccess.ts`). Yeni Talepler ekranı listeye
  açıkça girmezse İçerik Editörü ve tanınmayan rol de görür (D2).
- Pano kayıt defteri tam üç kayıt (`registry.ts`). `0031/AC-61` testi "talep ya da bülten kaydı
  yok" diye bunu **bilerek** kilitliyor (`Pano.test.tsx:659`). Bu kart o kilidi açar (test tablosu).
- `lead.type.*` çevirileri vitrin kataloğunda var, `trade_in` hariç. `lead.status.*` hiç yok.
- Panel sayfa boyutu `AdminPaging:PageSize` = 25, `AdminPaging:MaxPageSize` = 100. Host bunları
  bugün yalnız `VehicleCatalog`'a veriyor (`Program.cs:72-74`).
- `scripts/dev-up.sh` talep hız sınırını 500'e açıyor. e2e gerçek talep bırakabilir.

### Tuzaklar

1. **Kayıtların `ToString()`'i.** `logger.LogInformation("{Detail}", detail)` derlenir ve public
   konumsal kaydın bütün kişisel alanlarını basar. `ContactDetails` bugün basmıyor, çünkü üyeleri
   `internal`. Metin taraması iki durumu da adla ayırt edemez (D11, D25).
2. **EF hassas veri günlüğü.** `EnableSensitiveDataLogging()` açılırsa parametre değerleri
   `Microsoft.EntityFrameworkCore.Database.Command`'a girer. Bugün kapalı. Ölçü bunu da kapsamalı.
3. **Metin taraması olağan biçimi kaçırır** (`0030` dersi). Yerel değişkene alınan bir e-posta,
   `BeginScope` sözlüğü ya da kaynak üreticili `[LoggerMessage]` adla taranamaz. Ölçü çalışma
   anındadır (D11).
4. **`canAccess` varsayılanı `true`.** Talepler listeye eklenmezse herkese açılır. AC-82 bunun
   negatif kanıtı.
5. **Ortak test veritabanı.** e2e ve Host testleri aynı veritabanında koşuyor. Bülten ve talep
   sayıları mutlak değil, **fark** olarak ölçülür (`0030` dersi).
6. **Sorgu dizesi erişim günlüğüne girer.** Liste ucunun sorgu dizesi yalnız `page` ve `pageSize`
   taşır; kişisel bir değer taşımaz (X4).

### Verilen kararlar — plan turu (DEV, 2026-11-30)

Bu maddeler R, C ya da AC'ye dokunmayan uygulama kararlarıdır. Bir kararı değiştiren her şey Proje Yöneticisine gider (AP-08).
Kod `main` @ `ee861fe` üzerinde okundu.

- **P1 — AC-116 depo taraması (main @ `ee861fe`, uygulama başında; PR'da uygulama sonunda yinelenir).**
  - **Kapsam:** `EmailAddress`, `LeadNotificationDto`, `CaptureLeadRequest` ve `CaptureLeadCommand` adları
    bütün `src/` ve `tests/`'te tarandı; her eşleşme okundu.
  - **Sonuç:** D25'in tablosuyla aynı. Dizeye çevrilen tek yer `EmailAddress.cs:55`; Leads'in
    `EmailAddress`'i başka yerde dizeye dönmüyor.
  - **Tabloda olmayan ama tarananlar** (hiçbiri dizeye çevirmiyor):
    - `tests/Leads.Tests/Contracts/LeadBildirimSorgusuTests.cs`: DTO okunur, alan adları yansımayla
      sayılır.
    - `tests/Leads.Tests/Integration/TalepOlusturmaHarness.cs`: komut kurulur.
    - `tests/Notifications.Tests/Integration/{BultenSemaTests,DonemDuzeni,GonderimTests}.cs`: DTO taklidi
      kurulur.
    - `Leads/Application/LeadNotificationQueries.cs`: DTO SQL projeksiyonundan kurulur.
  - **Dealership'in ayrı `EmailAddress`'i:** yalnız Dealership testlerinde görünüyor; D25'in kapsamı dışında.
  - **Leads'te tablonun dışındaki kayıtlar** (kapının bulacakları): `ListingSnapshot`, `CaptureLeadResponse`,
    `LeadId`, `PrivacyNoticeLink`, `VehicleSnapshot`, `ContactDetails`, `PriceSnapshot`,
    `LeadWasCaptured`, `Leads.Contracts`'ta `LeadCaptured`.
    - `LeadCaptured` iki kişisel olmayan dize taşıyor (`LeadType`, `SubmittedLocale`). D25 "kişisel olmayan
      dize de kurala girer" dediği için ezme alır.
    - Bunun dışında, kapı hangisini kırmızı bulursa o ezilir; liste kapıdan gelir.
- **P2 — D25 kapısında kayıt türünün tanınması (AP-08 notu).**
  - D25 "`EqualityContract` üyesinden" diyor. Ancak `record struct`'ta `EqualityContract` yok, yalnız
    `record class`'ta var. Bu yüzden K6 (ezmesiz `record struct`) o ölçüyle kaçar.
  - Kapı kayıt türünü derleyicinin her iki biçimde de ürettiği özel
    `PrintMembers(StringBuilder)` yönteminden tanır. Pozitif kontrol: bulunan türler arasında en az bir
    `record struct` var (`ContactDetails`).
  - **Kurulum:** `RuntimeHelpers.GetUninitializedObject`. Bütün örnek alanlarına (özel destek alanları ve
    iç içe kayıt/yapı alanları dâhil, derinlik sınırlı) benzersiz dize işaretleri yazılır, sonra
    `ToString()` çağrılır.
  - **Yer:** `Architecture.Tests`, `Leads` ve `Leads.Contracts` derlemeleri.
  - **K1–K10:** sabotaj kaynakları proje dışı bir klasöre değil, gerçek Leads dosyalarına geçici olarak
    yazılır. Derlenen derleme ölçüldüğü için başka yol yok. `git diff` ile doğrulanır, sonra geri alınır.
- **P3 — Uçlar (D1, D4, D5, D8, D9, D23, D24).**
  - **Leads:** `Endpoints/LeadAdminEndpoints.cs` ve `Application/LeadAdminQueries.cs` (SQL projeksiyonu,
    `LeadNotificationQueries` deseni). Grup `AdminSurface.RoutePrefix + "/leads"`, `LeadsPolicy`.
  - **Rota sırası:** `recent` önce, sonra `{id}` kısıtsız.
  - **Notifications:** var olan `NewsletterEndpoints.cs`'e `/api/admin/newsletter/summary`.
  - **Parametre kuralı (D23):** her işleyici kendi `Request.Query.Keys`'ini sınar. Tanınan adlar büyük/küçük
    harf duyarsız; yinelenen değer `422` döner. `no-store` işleyicide yazılır.
  - **Ortak süzgeç yok:** Leads ve Notifications birbirine bağlanamaz, `BuildingBlocks`'ta ASP.NET yok.
    İki modülde birer küçük yardımcı yazılır.
  - **`LeadAdminPaging`:** sabitler `25` ve `100`, Leads'te. `AdminPaging` yapılandırması okunmaz (AC-101).
  - **`IListingVehicleQueries`:** `VehicleCatalog.Contracts`'a eklenir. Gerçekleştirimi tek sorgudur
    (`listings.id → vehicle_id`).
- **P4 — Politika (D2).** `AdminSurface.LeadsPolicy = "admin.leads"`, `IdentityModule.AddAuthorization`'da.
  `Leads.csproj` ve `Notifications.csproj` → `Identity.Contracts`. `0019/AC-55`'in sabit listesi ve
  `architecture.md` § 1 aynı commit'te güncellenir.
- **P5 — D11 yakalayıcısı (AC-39–AC-41, AC-105, AC-109).**
  - **Ortam:** Host testinde kendi `BaglamaOrtami`'yla ve `EkHost` ile kurulan ayrı bir Production Host.
  - **Seviyeler:** `appsettings.json` ve `RequestLogSuppression` olduğu gibi çalışır. Üstüne yapılandırmayla
    `Logging:LogLevel:CarGallery=Trace`, `Microsoft.EntityFrameworkCore=Trace` ve
    `Microsoft.AspNetCore=Information` verilir.
  - **Dikkat (`kod-filtresi-saglayici-kuralina-yenilir` dersi):** sağlayıcı önekli kurallar ölçülür. AC-109
    tam olarak bunun pozitif kontrolü.
  - **Yakalayıcı:** mesaj, şablon argümanları (`IReadOnlyList<KeyValuePair>` durum), kapsamlar ve istisna
    zinciri (`ToString()`) metin olarak saklanır.
  - **İşaretler:** ad, telefon, e-posta ve mesaj; sorgu parametresi için ayrı bir işaret.
  - **S17:** talebin bildirim işleyicisi outbox'tan dağıtılır. Test, outbox satırının işlendiğini
    veritabanında bekler (`processed_at`), sonra kayıtları okur.
  - **S20:** `RequestLogSuppression`'ın kaldırılması Host kaynağında geçici bir değişikliktir. İstek
    satırını yakalayan bu kategori olduğu için AC-109'un "Hosting.Diagnostics'ten kayıt yok" ölçüsü de
    kırmızı verir.
  - **Katalog:** S1–S20 ve DEV'in 15–20 satırı. Her biri geçici kaynak değişikliği → `git diff` → kırmızı →
    geri al → yeniden derle (`--no-build` yok).
  - **Betik:** katalog bir Python betiğiyle koşar; her satır assert'li değiştirme yapar. Tablo PR'a girer.
- **P6 — Erişim kaydı (D12).** `[LoggerMessage]` ile `lead.detail_viewed`, olay kimliği adı aynı.
  - Alanlar yalnız `LeadId` ve `StaffId`.
  - Yanıt nesnesi kurulduktan sonra, dönüşten hemen önce yazılır.
  - AC-43'ün `500` yolu: Host testinde `IListingVehicleQueries` istisna atan bir taklitle değiştirilir.
- **P7 — Panel (D13–D18, D26).**
  - **`ADMIN_VIEWS`:** panel parçasında yeni `shared/lib/adminViews.ts` modülünde (`as const` dizi ve
    kümeler). `route.ts` `AdminView`'ı oradan **yalnız tip olarak** alır (`import type`). Böylece dizi ilk
    pakete girmez (D20 bütçesi +48 B).
  - **`canAccess`** varsayılanı `false`.
  - **Ekranlar:** `features/leads/admin/{LeadListPage,LeadDetailPage}.tsx`, API
    `shared/api/leadsAdmin.ts`.
  - **Pano kutusu:** `features/dashboard/admin/LeadsTile.tsx`. İki `useTileData`, iki `DashboardTile` benzeri
    parça, tek kayıt.
  - **Kapılar:** her hata dalı `leaveIfSessionLost`'tan geçer (P12 kapısı, `0031`). Adreste yalnız `?page=`
    (AC-28 kapısının izin listesine `LeadListPage` girer, gerekçesiyle).
- **P8 — Ölçümler.**
  - **D4:** 10 000 satır yerelde Host testinin veritabanına doğrudan yazılır. Liste ve son talepler
    uçlarının süresi PR'a girer; test commit'lenmez.
  - **AC-92:** ilk paket head commit'inde ölçülür, main `ee861fe` ile aynı komutla. Panel parçası farkı da
    yazılır.
- **P9 — e2e.** Yeni `e2e/talepler.spec.ts`, iki projede: AC-83–AC-88, AC-100, AC-113, AC-114.
  - Mailpit: `E2E_MAILPIT_URL`, `bulten.ts` yardımcıları.
  - Kanıt: `EVIDENCE_WRITE` yalnız bu spec ile; `0031` kanıtları yeniden üretilmez.
  - Tam koşu iki proje + ortak-ayar. Yığın 5134, `cargall-0032-*`. Env: `E2E_MEDIA_PUBLIC_BASE_URL` ve
    `E2E_MAILPIT_URL`.
  - **AC-115 negatif kanıtı:** `ContactDetails.Create` değişir, Host yeniden kurulur, AC-113 e2e'si kırmızı
    görülür.
- **P10 — Yerel doğrulama:** CI Frontend adımlarının hepsi aynı sırayla (`ci.yml` 187–236). Backend: Host,
  Leads, Notifications, Architecture tam.

### Uygulama planı

1. Plan (bu bölüm).
2. Politika, proje referansları, `0019/AC-55`, § 1 haritası (P4).
3. D25: kayıt ezmeleri, `EmailAddress`, kapı ve K1–K10 (P2).
4. Uçlar ve sorgular; Host testleri (AC-1–AC-38, AC-94–AC-105) (P3, P6).
5. D11 yakalayıcısı, AC-39–AC-44, AC-109; S1–S20 + DEV katalogu (P5).
6. Panel: rota, `ADMIN_VIEWS`, `canAccess`, ekranlar, kutu, çeviriler; vitest ve negatif kanıtlar (P7).
7. e2e, Mailpit, AC-115, kanıtlar; tam koşu (P9).
8. Ölçümler ve belgeler (P8, D19).

---

## Verilen kararlar

> Hepsi **önerdir**, Proje Yöneticisi onayı bekler. Her birinde *gerekçe* ve *bedel* var.

**D1 — Talebin okuma yüzeyi panelde açılır.** `0005` D1'in "okuma yüzeyi yok" kararı X5'in nedenine
dayanıyordu: korumasız liste. `/api/admin` koruması (`0006`) o nedeni kaldırdı. Dört uç açılır:
- `GET /api/admin/leads`: liste (`Leads`);
- `GET /api/admin/leads/recent`: Pano'nun dar son talepler okuması (`Leads`, D24);
- `GET /api/admin/leads/{id}`: detay (`Leads`);
- `GET /api/admin/newsletter/summary`: bülten sayıları (`Notifications`).

Karar Defteri'ne bir satır girer (D19).
*Gerekçe:* her uç kendi modülünün verisini okur. `0031` D16'nın gerekçesi aynen geçerli: modül başına
politika ve hata yalıtımı. Pano'ya ayrı bir toplama ucu yazılmaz.
*Bedel:* Pano iki istek atar.

**D2 — Yeni politika `AdminSurface.LeadsPolicy` = `"admin.leads"`** (SS1 (a)).
- Roller: `manager`, `sales_advisor`. Politika `IdentityModule.AddAuthorization`'da tanımlanır (C4).
- Dört ucun **dördü de** bu politikayı taşır. Bülten özeti dâhil: kutunun görünürlüğü tek bir yükleme
  bağlı. Kutu görünüyorsa iki isteği de `200` almalı, görünmüyorsa ikisi de reddedilmeli.
- `Leads.csproj` ve `Notifications.csproj` `Identity.Contracts`'a bağlanır. Bu bir sözleşme projesi;
  `0009` AC-31'in "yalnız `X.Contracts`" kuralına uyar.
- Panelde `adminAccess.ts` `LEADS_VIEWS = {'leads', 'lead-detail'}` kümesini alır.
  `canAccess(role, 'leads')` = `role === 'manager' || role === 'sales_advisor'`. Tanınmayan rol
  `false` alır. Kümelerin düzeni D26'da.

*Gerekçe:* bülten sayısı kişisel veri değil ama ticari bir bilgi. Ayrı ölçüt koymak "kutu görünür ama
yarısı `403`" hâlini doğururdu.
*Bedel:* `Notifications`'ta "leads" adlı bir politika kullanılır. Adı rolü anlatmıyor, ama tek kaynak
ilkesi ad uygunluğundan önce gelir.

**D3 — Şube kapsamı yok** (C10, X7). Danışman bütün şubelerin talebini görür.
*Gerekçe:* `Staff.BranchId` bağlantı bilgisidir, yetki değildir. L3 yönlendirmeyi anlatır (e-posta
şubeye gider), görünürlüğü değil.
*Bedel:* çok şubeli bir galeride danışman başka şubenin müşterisini görür. Sahibe SS1'de soruluyor.

**D4 — Liste ucu.** `GET /api/admin/leads?page=&pageSize=` → `PagedResult<LeadAdminListItemDto>`.
- **Sıra:** `captured_at` azalan, eşitlikte `id` azalan. Sıra seçeneği yok.
- **Sayfa** (şart (c)):
  - varsayılan 25, üst sınır **100**. İkisi de `Leads`'te **sabittir**
    (`LeadAdminPaging.DefaultPageSize`, `LeadAdminPaging.MaxPageSize`); `AdminPaging` yapılandırması
    onları değiştirmez;
  - aşan değer üst sınıra **kırpılır**, hata dönmez (`docs/conventions.md` § 3);
  - `page < 1` ya da sayı değilse 1 olur; `pageSize < 1` ya da sayı değilse varsayılan olur;
  - son sayfanın ötesi `200`, boş `items` ve doğru `totalCount` döner.
- **Sorgu parametreleri** (şart (a), D23): yalnız `page` ve `pageSize`. Başka her parametre `422`
  döner.
- **Satır, tam olarak** şu alanlar:
  - `id`, `type` (kod), `status` (kod: `new`, `assigned`, `in_contact`, `concluded`);
  - `capturedAt`, `branchId`, `vehicleModelName`;
  - `fullName` (anonimse `null`), `isAnonymized`.
- **Sorgu:** projeksiyon SQL'dedir (C5). `phone`, `email`, `message`, `idempotency_key` kolonları
  seçilmez. İstek başına `leads` şemasında en çok **2** komut (sayım + sayfa).
- **Anonimlik:** `isAnonymized`, `full_name`, `phone`, `email` ve `message`'ın dördü de `null`
  olduğunda `true` (`Contact.IsErased()` ile aynı tanım). SQL'de kolonların `IS NULL` sınamasıdır;
  değerleri seçmez.
- **İndeks yok** (C9).

*Gerekçe:* galeri hacminde (yılda binlerle ölçülür) sıralama tam tarama da olsa milisaniyeler sürer.
İndeks bir migration ve şema değişikliği demek.
*Gerekçe (sabit sınır):* sınır yapılandırmadan gelseydi, araç listesi için büyütülen
`AdminPaging:MaxPageSize` tek istekte binlerce kişinin adını döndürürdü. Kişisel veri taşıyan
listenin sınırı yapılandırmayla gevşemez. Kırpma, kurala uyar ve panelin kendi isteğini kırmaz.
*Bedel:* hacim büyürse indeks ayrı bir kartla gelir. Uygulama planı yerelde 10 000 satırla süreyi
ölçüp PR'a yazar. Leads'in sınırı yöneticinin ayarından bağımsız.

**D5 — Detay ucu.** `GET /api/admin/leads/{id}` → `LeadAdminDetailDto`:
- `id`, `type`, `status`, `capturedAt`, `submittedLocale`, `branchId`;
- `consentGiven`, `privacyNoticeStatus` (kod: `published`, `not_published`, `not_recorded`);
- `contact`: `{ fullName, phone, email, message }`; her alan `null` olabilir;
- `isAnonymized`;
- `vehicle`: `{ listingId, vehicleId | null, modelName, price: { onRequest, amount, currencyCode,
  minorUnitExponent } | null }`.

Kurallar:
- `IdempotencyKey` ve `PrivacyNoticeVersionId` dönmez. Panelde karşılıkları yok.
- Bilinmeyen kimlik `404` döner, gövde Leads'in tek alanlı biçiminde:
  `{ type, status: 404, errorCode: "lead.not_found" }`, `application/problem+json`.
  `LeadProblems.From` `lead.not_found`'u `404`'e eşler; geri kalan eşleme değişmez.
- **Rota kısıtı yok** (şart (c)). `{id}` dize olarak bağlanır ve işleyicide ayrıştırılır. Kılavuz
  olmayan kimlik yetkili role aynı `lead.not_found` `404`'ünü döner.
- **Varlık sızmaz:** yetki politikası işleyiciden önce çalışır. Yetkisiz rol var olan, olmayan ve
  kılavuz olmayan kimlik için **aynı** `403`'ü alır; oturumsuz istek her durumda `401`.
  `{id:guid}` kısıtı kalsaydı kılavuz olmayan kimlik yönlendirmede eşleşmez ve yetkisiz role de
  `404` dönerdi: biçim bilgisi sızardı ve "her durumda `403`" kuralı bozulurdu.
- **Kılavuz olmayan kimlik** (Proje Yöneticisi kararı, 2026-11-30): yetkili role `abc`, `%01x` ve
  2 000 karakterlik bir dize `404 lead.not_found` döner. `400`, `422` ya da `500` dönmez.
  - Ayrıştırma `Guid.TryParse` ile olur ve sorgudan önce durur: EF komutu çalışmaz.
  - Gövde ve günlük kimliği yansıtmaz. Gövde AC-22'ninkiyle bayt bayt aynıdır.
  - `%00` uygulamaya ulaşmaz: Kestrel isteği `400` ile reddeder (`0029` AC-67; TestServer bu isteği
    kuramaz, ölçü Kestrel'li Host'ta).
  - Kestrel'in istek satırı sınırını (8 KB) aşan bir adres `414` alır. Bu, uygulamanın davranışı
    değildir; 2 000 karakter bu yüzden sınırın altında seçildi.
- `recent` sabit bir parçadır ve parametreli `{id}` rotasından önce eşleşir (ASP.NET Core rota
  önceliği). `recent` adlı bir talep kimliği olamaz.
- Komut sınırı: `leads` şemasında 1, `vehicle_catalog` şemasında en çok 1.

*Bedel:* kimliğin ayrıştırılması işleyicide tek satır.

**D6 — Araç bağlantısı için dar sözleşme.** `VehicleCatalog.Contracts`'a
`IListingVehicleQueries.FindVehicleIdAsync(Guid listingId, CancellationToken)` → `Guid?` eklenir.
Gerçekleştirimi yalnız `vehicle_catalog` şemasını okur (tek atlama, Yasak Listesi 13). `Leads`
yalnız detayda çağırır; liste araç kimliği taşımaz. Bulunamazsa `vehicleId: null` olur ve panel
bağlantı basmaz. Aracın arşivli olması kimliği değiştirmez.
*Gerekçe:* talebin ilan kimliği var, panelin düzenleme adresi araç kimliğiyle kurulur.
*Bedel:* `VehicleCatalog`'a bir arayüz ve bir sorgu.

**D7 — Şube adı istemcide çözülür.** Liste ve detay ekranı, talep isteğine paralel olarak var olan
`GET /api/admin/branches`'i çağırır ve `branchId`'yi ada çevirir. Kapalı şubeler de listede, yani
eski talebin şubesi de adıyla görünür.
- Bilinmeyen kimlik ya da şube isteğinin hatası: hücrede "—". Hata bandı yok, talep verisi basılır.

*Gerekçe:* sunucuda çözmek `Leads → Dealership.Contracts` bağını geri getirirdi; `0019` onu bilerek
kaldırdı (C3).
*Bedel:* ekran başına bir istek daha.

**D8 — Bülten özeti.** `GET /api/admin/newsletter/summary` → `{ activeCount, pendingCount }`.
- `activeCount` = `status = Active`.
- `pendingCount` = `status = PendingConfirmation AND confirmation_expires_at > now` (saat: `IClock`).
- Süresi geçmiş bekleyen hiçbir sayıya girmez. "Teyit bekliyor" demek bağlantının hâlâ çalışması
  demek; süresi geçmiş bağlantıyı kimse teyit edemez.
- `Unsubscribed` hiçbir sayıya girmez ve uçta da yoktur (X5). Önceden teyit etmiş olması bunu
  değiştirmez: "onaylanmış" ≠ "etkin".
- Tek komut: koşullu iki sayım (`COUNT(*) FILTER (WHERE …)` ya da eşdeğer tek `GroupBy`).
  `notifications` şemasında 1 komut.
- Uç `Notifications`'ın kendi endpoint dosyasındadır. `Notifications` yaprak kalır (C2).

*Bedel:* yok.

**D9 — `no-store` işleyicide yazılır.** Dört uç da `Cache-Control: no-store` başlığını kendi
işleyicisinde yazar (`Dealership` deseni). `VehicleCatalog`'un filtresi taşınmaz.
*Gerekçe:* filtreyi `BuildingBlocks`'a taşımak oraya ASP.NET Core referansı getirirdi. Onu bugüne
kadar yalnız primitive'ler taşıyor (`docs/architecture.md` § 2).
*Bedel:* dört yerde birer satır. Her biri bir Host testiyle ölçülür.

**D10 — Hata biçimi.** Bu kartın uçlarında gövde ya da doğrulanan bir alan yok. Dönebilecekler:
- `200`;
- `401` (oturum yok);
- `403` (rol);
- `404 lead.not_found` (detay, D5);
- `422 lead.unknown_query_parameter` ve `422 newsletter.unknown_query_parameter` (D23).

Eşlemeler:
- **`LeadProblems.From`:** `lead.not_found` → `404`, `lead.rate_limited` → `429`, geri kalan her kod
  → `422`. `lead.unknown_query_parameter` bu varsayılana düşer.
- **`NewsletterProblems.From`:** bugünkü `switch` değişmez; `newsletter.unknown_query_parameter`
  varsayılan `422`'ye düşer.
- İki kodun gövdesinde `field` ya da başka bir parametre **yok** (D23). Bu, `0029`'un tek alanlı
  biçiminin (`errorCode` + `field`) bilinçli eksik hâlidir: alan adı istemciden gelen anahtardır.

Bir gün filtre gelirse filtre değerinin hatası Leads'in tek alanlı biçimini (`errorCode` + `field`)
kullanır.
*Bedel:* yok.

**D11 — Kişisel veri günlüğe girmez: çalışma anında işaret değeriyle ölçülür.** Bu kartın tek kapısı
budur. Yetki ve şema kuralları kaynak metni taramaz; kayıtlı politikayı, uç listesini ve proje
referanslarını ölçer (AC-5, AC-6, AC-38). Yazılış biçimi olmadıkları için sabotaj kataloğu
gerektirmezler.
- **Ölçü:** Host testi işaret değerli bir talep bırakır. Ad, telefon, e-posta ve mesaj benzersiz
  işaretler taşır. Test sonra listeyi, Pano okumasını ve detayı okur; bir liste isteğine de işaretli,
  tanınmayan bir sorgu parametresi koyar (`422` alır, D23). Yakalanan her kayıtta mesaj, şablon
  argümanları, kapsamlar ve istisna metni aranır. Hiçbir kayıt işaretlerden birini taşımaz.
- **Yakalayıcının seviyeleri** (QA 1 B2):
  - **Üretim filtre kuralları korunur.** `appsettings.json` (`Microsoft.AspNetCore: Warning`) ve
    `RequestLogSuppression` (`Microsoft.AspNetCore.Hosting.Diagnostics` her sağlayıcıda `Warning`,
    `0029` AC-54) aynen çalışır. Test sağlayıcısı bu kurallardan muaf değildir.
  - Üstüne `CarGallery.*` ve `Microsoft.EntityFrameworkCore` `Trace`'e açılır.
  - `Microsoft.AspNetCore` `Information`'a açılır. Gerekçe: operatörün makul yükseltmesi
    `Information`'dır; `Debug` sorun giderme seviyesidir.
  - **Bilinçli istisna:** `Microsoft.AspNetCore.Routing.Matching.DfaMatcher`'ın `Debug` kaydı istek
    yolunu yazar. Bu kartın panel yolları yalnız kimlik taşır (C11), kişisel veri taşımaz. Bu yüzden
    yakalayıcı `Microsoft.AspNetCore`'u `Debug`'a açmaz. Not `docs/deploy.md`'ye girer (D19).
  - "Bütün kategoriler `Trace`" tanımı bırakıldı. O tanım üretim kurallarını da ezerdi; S20'yi
    anlamsızlaştırırdı.
- **Pozitif kontrol** (`0030` dersi): aynı yakalayıcı D12'nin erişim satırını ve en az bir EF komut
  kaydını görür. Yakalayıcı kopuksa test kırmızı verir; boşta yeşil kalmaz.
- **Sabotaj kataloğu** (Proje Yöneticisi şartı (d), 0030/0031 dersi): negatif kanıt aşağıdaki 20
  olağan biçimin **her birini** ayrı ayrı uygular, testin kırmızı verdiğini ölçer ve geri alır. Sonuç
  PR'da tablo olarak verilir. Sabotaj geçici bir dosyadır, commit'lenmez (`git diff` ile
  uygulandığı doğrulanır; "negatif kanıtta sabotaj atlanabilir" dersi). Biçimler:

  | # | Biçim |
  |---|---|
  | S1 | `logger.LogInformation("… {Phone}", contact.Phone)` |
  | S2 | `logger.LogWarning(ex, …)`; `ex.Message` e-postayı taşır |
  | S3 | `logger.Log(LogLevel.Debug, "… {Name}", contact.FullName)` |
  | S4 | `logger.LogTrace("… {Message}", contact.Message)` |
  | S5 | kaynak üreticili `[LoggerMessage]` yöntemi, `string email` parametresiyle |
  | S6 | kaynak üreticili `[LoggerMessage]` yöntemi, `LeadAdminDetailDto detail` parametresiyle; DTO'nun ezmesi (D25) kaldırılmış |
  | S7 | `logger.BeginScope(new Dictionary<string, object> { ["phone"] = … })` |
  | S8 | `logger.BeginScope("{Email}", contact.Email)` |
  | S9 | dize enterpolasyonu: `logger.LogInformation($"… {contact.Email}")` |
  | S10 | takma ad: `var e = contact.Email; logger.LogInformation("{E}", e)` |
  | S11 | `{Contact}` ile iletişim alt kaydı (`LeadAdminContactDto`); kaydın ezmesi kaldırılmış |
  | S12 | `{@Detail}` ile yanıt DTO'su |
  | S13 | anonim nesne: `new { contact.Message }` |
  | S14 | `LeadsDbContext`'te `EnableSensitiveDataLogging()` |
  | S15 | işlenmeyen istisna; metni adı taşır, Host'un hata işleyicisi günlüğe yazar |
  | S16 | başka bir kategoriden yazım (Host ara katmanı), değer `HttpContext.Items` üzerinden |
  | S17 | arka planda yazım: talep olayının bildirim işleyicisi e-postayı günlüğe yazar; test dağıtımın bitmesini bekler |
  | S18 | `EventId`'nin adına değer: `new EventId(1, contact.Email)` |
  | S19 | önceden serileştirilmiş metin: `logger.LogInformation("{Body}", JsonSerializer.Serialize(dto))` |
  | S20 | `RequestLogSuppression`'ın kaldırılması; `Microsoft.AspNetCore` `Information`'da olduğu için istek günlüğü işaretli sorgu parametresini yazar (D23) |

  **Katalog en az 20 satırdır** (şart (d)). Sırası:
  1. bu spec'in S1–S20'si;
  2. DEV, uygulamada kendi bulduğu 15–20 olağan biçimi satır olarak ekler;
  3. QA 2 merge öncesi turunda kendi denemelerini ayrıca yapar ve sonucunu PR'a yazar.

  Kırmızı vermeyen her satır bir bulgudur: ölçü genişletilir, satır silinmez.

  S6 ve S11 iki kez koşar. Ezme yerindeyken aynı günlük çağrısı **yeşil** kalır; bu D25'in savunmasını
  gösterir. Ezme kaldırılınca **kırmızı** verir; bu da çalışma anındaki ölçünün onu gördüğünü
  gösterir.

- **Kayıtların metni:** D25 ve onun kapısı.
- **İki katman (QA 2 BULGU-1, Proje Yöneticisi kararı):**
  - **Katman 1** çalışma anındadır (`TalepGizlilikTests`). İşaretler ortak bir rastgele çekirdek taşır ve
    çekirdek büyük/küçük harf duyarsız aranır. Arama metnin kendisinde, URL-çözülmüş ve JSON-çözülmüş
    hâlinde yapılır. Telefon ayrıca yalnız rakamlara indirgenmiş metinde, ülke kodu olmadan son 10 hanesiyle
    aranır; ulusal (`0532…`) ve gruplanmış ulusal biçim de yakalanır (QA 2 BULGU-5a).
  - Katman 1'in yakalama alanı: `Console.Out` ve `Console.Error`, ortamın bütün Host'ları, danışmanla
    okuma, ilansız talebin detayı, reddedilen talep bırakma; anlık görüntüden önce 4 sn boşaltma beklenir.
  - **Katman 2** yapısaldır (`Architecture.Tests` `GunlukKisiselVeriKapisiTests`, Roslyn; `Leads` ve
    `Notifications`). Yasak olanlar şu argümanlarda aranır: günlük, konsol (`Console.Out`/`Console.Error`
    dâhil), `Debug`/`Trace`, `Activity`, `[LoggerMessage]`, `LoggerMessage.Define` ve `throw`. Yasak olanlar:
    kişisel üye, kişisel ad, takma ad ve kişisel tür. `EnableSensitiveDataLogging` her yerde yasak.
  - Katman 2 iki dosya arası yolu da görür (QA 2 BULGU-5a). `[LoggerMessage]` yöntem adları bütün
    dosyalardan toplanır; başka sınıftaki yöntemin nitelikli çağrısı (`Log.X(logger, …)`) sink sayılır.
    `LoggerMessage.Define`'dan kurulan alanın çağrısı da sink sayılır.
  - **Bilinçli sınır:** Base64 ya da `ToCharArray` gibi dönüşümler çalışma anında yakalanmayabilir. Onları
    katman 2 kapatır; o da yalnız ad üzerinden görür. DTO'nun bütününü yazan biçim (S6, S12, S19) adla
    görünmez; onu D25'in ezmesi ve katman 1 yakalar.
  - **Katman 2'nin bilinen sınırı (QA 2 BULGU-5b, AP-08, Proje Yöneticisi onayı):** takma ad yalnız yerel
    değişken bildirimi ve atama üzerinden izlenir. Şu yollar katman 2'de yeşildir:
    - lambda parametresi;
    - ayrıştırma (`var (a, b) = …`);
    - özellik deseni (`is { Email: var x }`);
    - `foreach` değişkeni;
    - `out var`;
    - `StringBuilder.Append`.

    Bu yollarda değerin kendisi yazılır ve katman 1 onu yakalar (katalog Y4–Y7, Y11, Y12).

*Gerekçe:* `0009` AC-25'in metin taraması `Notifications`'ta kalır. Leads için metin taraması S6,
S10, S11, S16 ve S19'u göremezdi (Tuzak 3).
*Bedel:* Host testi biraz yavaş. `Microsoft.AspNetCore`'un `Debug` kayıtları ölçülmez (bilinçli istisna).

**D12 — Erişim kaydı uygulama günlüğüne** (SS5 (b)).
- Detay ucu, `200` döndüğünde bir kayıt yazar:
  - seviye `Information`;
  - olay adı `lead.detail_viewed`;
  - yapılandırılmış alanlar yalnız `LeadId` ve `StaffId` (oturumun `NameIdentifier`'ı).
- `404`, `403`, `401` ve liste isteği kayıt yazmaz.
- **Yazılma yeri** (QA 1 B6): kayıt, başarılı yanıt nesnesi kurulduktan **sonra**, işleyicinin
  dönüşünden hemen önce yazılır. Araç kimliği okuması (D6) ya da başka bir adım istisna atarsa
  (`500`), kayıt yazılmaz. Böylece kayıt, gerçekten gösterilen bir talebi anlatır.
- Kategori Leads'in endpoint sınıfıdır.

*Gerekçe:* KVKK'nın teknik tedbirleri kişisel veriye erişimin izlenebilmesini ister. Bugün en ucuz,
değer taşımayan yol bu. Saklama süresi barındırmanın günlük ayarına bağlı; kurulum listesine yazılır
(D19).
*Bedel:* panelde görünmez (X6). Ancak günlüğe erişen biri okuyabilir.

**D13 — Panel rotaları ve gezinme.**
- `/admin/leads` → `'leads'`; `/admin/leads/{id}` → `'lead-detail'` (`id` ile).
- Daha uzun alt yol tanınmaz. `0031` D3 gereği Pano basılır ve `replaceState('/admin')` yapılır.
- Gezinmede "Talepler" bağlantısı **Araçlar'dan hemen sonra** gelir. Yalnız
  `canAccess(role, 'leads')` doğruysa basılır.
- Detay ekranında da "Talepler" bağlantısı `aria-current="page"` taşır.

*Bedel:* `route.ts` ilk pakette; birkaç bayt (D20).

**D14 — Liste ekranı** (`features/leads/admin/LeadListPage`).
- **Sütunlar:** tarih (`formatDateTime`), tip, araç, şube (D7), müşterinin adı, durum.
- **Anonim talep:** ad hücresinde "Anonimleştirildi".
- **Satır:** detaya bağlantıdır (`/admin/leads/{id}`).
- **Durumlar:**
  - yükleniyor;
  - boş: "Henüz talep yok";
  - hata: "Talepler getirilemedi" ve "Yeniden dene". Durum kodu, `traceId` ya da uç yolu görünmez
    (`0031` AC-62 deseni);
  - `403` → `admin-no-access` (D17);
  - `401` → `0031` D8'in oturum düştü yolu.
- **Sayfalama:**
  - "Önceki" / "Sonraki" düğmeleri ve sayfa göstergesi araç listesinin bugünkü bileşeniyle aynı;
  - tek sayfada denetim basılmaz;
  - sayfa değişince adres `replaceState` ile `?page=<n>` olur; adreste başka parametre olmaz (D23);
    geçmiş büyümez;
  - 1. sayfanın adresi `/admin/leads`'tir, `?page=1` taşımaz.
- **320 px:** her satır alt alta bir karttır; yatay kaydırma yok.
- **RTL:** `dir="rtl"`, Latin rakam (`intlLocale`).

*Bedel:* yok.

**D15 — Detay ekranı** (`features/leads/admin/LeadDetailPage`).
- **Alanlar:** R3'ün alanları.
  - Tip ve durum etiketle, dil adıyla basılır.
  - İzin "Var" / "Yok".
  - Aydınlatma metni üç koddan birinin etiketiyle: "Kaydedildi" / "O dilde yayında değildi" /
    "Kayıt tutulmuyordu".
- **Telefon ve e-posta:**
  - telefon `tel:`, e-posta `mailto:` bağlantısıdır;
  - ikisi de `dir="ltr"`, RTL'de yalıtılmış (`<bdi>`).
- **Mesaj:** satır sonları korunur (`white-space: pre-wrap`), `dir="auto"`.
- **Anonim talep:** dört kişisel alan yerine tek bir "Bu talebin kişisel bilgileri
  anonimleştirildi" notu. `tel:` / `mailto:` yok.
- **Araç:**
  - model adı ve fiyat görüntüsü; fiyat para biriminin üssüyle biçimlenir (KWD üç ondalık);
  - `onRequest` → "Fiyat sorunuz", fiyat yoksa "—";
  - `vehicleId` varsa `vehicleEditPath(vehicleId)` bağlantısı; yoksa bağlantı yok.
- **Durumlar:**
  - yükleniyor;
  - `404` → "Talep bulunamadı" ve Talepler'e bağlantı;
  - hata → "Talep getirilemedi" ve "Yeniden dene";
  - `403` / `401` → D14 ile aynı.

*Bedel:* yok.

**D16 — Pano kutusu: tek kayıt, iki bağımsız parça.**
- Kayıt defterine dördüncü ve son kayıt eklenir:
  `{ key: 'leads', view: 'leads', Component: LeadsTile }`.
- Kutu (`data-testid="dashboard-leads"`) iki parça taşır. Her parçanın kendi `useTileData`'sı ve
  dört durumu var. İki istek paralel gider (`0031` D18):
  1. **Son talepler** (`dashboard-leads-recent`):
     - `GET /api/admin/leads/recent` (D24); liste ucu **kullanılmaz** (şart (b));
     - en çok 5 satır; her satırda tip, araç modeli ve zaman;
     - müşterinin **adı yok** (SS2 (a)); ad kutuya hiç gelmez, gizlenmez;
     - satır `/admin/leads/{id}` bağlantısıdır; altta "Tüm talepler" (`/admin/leads`);
     - boşsa "Henüz talep yok".
  2. **Bülten** (`dashboard-leads-newsletter`): "Etkin abone" ve "Teyit bekleyen" sayıları.
     Bağlantı yok (bülten ekranı yok, X5).
- **Parça durumları:**
  - bir parçanın hatası yalnız o parçada "Yeniden dene" basar; öbür parça hazır kalır;
  - bir parça `403` alırsa yalnız o parça gizlenir; ikisi de `403` alırsa kutu hiç basılmaz
    (`0031` D18: `403` kutuyu gizler);
  - `401` → D8.

*Gerekçe:* sahip "talepler ve bülten" dedi, Proje Yöneticisi tek kayıt istedi. İki parça,
`0031` D18'in "bir kutunun hatası öbürünü düşürmez" kuralını kutunun içine taşır. Pano kutusunda ad
yok: Pano her girişte açılan ekran ve omuz üstünden okunur. Ad arayüzde gizlenseydi yine de
tarayıcıya inerdi (geliştirici araçları, önbellek); bu yüzden sözleşmede de yok (D24).
*Bedel:* `DashboardTile` iki kez kullanılır ya da kutu kendi çerçevesini çizer. Kutu sona eklenir;
sıralamayı sahip isterse sonra değiştirir.

**D17 — Oturum içinde rol düşerse.** `SecurityStamp` dönmediği için (`0031` Context) rolü İçerik
Editörü'ne çevrilen danışman Talepler ekranındayken bir sonraki istekte `403` alır. Liste ve detay
`admin-no-access` basar; Pano parçası gizlenir (D16). Gezinme bir sonraki `me` okumasında düzelir.
*Bedel:* yok.

**D18 — Çeviriler.** Panel kataloğuna (`locales/panel/*.json`) TR, AR ve EN olarak eklenir:
- `admin.nav.leads` ve ekran metinleri;
- `lead.status.{new,assigned,in_contact,concluded}`;
- `lead.type.trade_in`: yalnız güvenlik için; kod tabloda var, kabul edilmiyor. `codeKey` ham anahtar
  basmasın.

Tip etiketleri vitrin kataloğundan okunur.
*AP-08 notu (DEV, 2026-11-30):* `trade_in` etiketi panel kataloğunda `leads.type.trade_in` adıyla durur;
anahtarı `leadTypeKey()` seçer. Gerekçe: `lead.type.` önekiyle panelde durunca vitrin sınırı kapısı
(`check:locales`) vitrinin tembel bir anahtar okuduğunu söylüyor, çünkü vitrin formu aynı öneki kuruyor.
Davranış aynı: ham anahtar basılmaz.
*Bedel:* yok.

**D19 — Belgeler.**
- `docs/architecture.md` § 1 haritası:
  - Leads satırı `VehicleCatalog, VehicleReference, Content, Identity` olur;
  - Notifications satırı `Identity`'yi de gösterir.
- `0019/AC-55`'in sabit listesi buna göre güncellenir (test tablosu).
- § 7 Karar Defteri'ne satır: "Panelde talep okuma yüzeyi | `0032` | `0005` D1'in koşulu (koruma)
  sağlandı; `LeadsPolicy`, okuma yalnız; yazma ve anonimleştirme ayrı kart".
- `docs/deploy.md` § 5'e "Talepler — KVKK" maddesi:
  - saklama süresinin sahip sorusu olduğu;
  - panelde anonimleştirme olmadığı ve gerekirse nasıl yapılacağı;
  - `lead.detail_viewed` satırlarının saklama süresi;
  - `/api/admin/leads/{id}` erişim günlüğünde yalnız kimlik taşıdığı;
  - "`Microsoft.AspNetCore` `Debug`'a açılırsa istek yolu günlüğe girer; panel yolları yalnız kimlik
    taşır" (D11, QA 1 B2).
- `docs/domain.md`: yeni terim yok.

*Bedel:* yok.

**D20 — İlk paket.** Talepler ekranları ve kutu panelin tembel paketindedir. Vitrinin ilk paketine
yalnız `route.ts`'in iki görünümü girer. Sınır: ilk paket main'e göre **≤ +48 B** gzip. Panel
paketinin farkı ölçülür ve PR'a yazılır.
*Bedel:* yok.

**D21 — Test verisi.**
- e2e gerçek talebi `POST /api/leads` ile bırakır; ilan, yönetim ucundan açılıp yayınlanan bir
  araçtandır.
- Sayılar fark olarak ölçülür (Tuzak 5).
- Anonim satır ve süresi geçmiş bekleyen abone Host testlerinde doğrudan veritabanına yazılır.
  Anonimleştirme komutu yok; süre için `FixedClock` kullanılır.
- e2e teyit iletisini Mailpit'ten okur (`e2e/bulten.ts`, `0018`; CI'da `mailpit` servisi). Bülten için
  hem "teyit bekleyen +1"i hem teyitten sonra "etkin +1, teyit bekleyen −1"i ölçer. *(Düzeltme: ilk
  metin "e2e teyit bağlantısını okuyamaz" diyordu; yanlıştı.)*

*Bedel:* yok.

**D22 — `0031/AC-61`'in kilidi bilerek açılır.** `0031/AC-61` "kayıt defteri tam üç kayıt; talep ya
da bülten kaydı yok" diyordu. Bu, kutunun `0031`'e sızmamasının kanıtıydı. Test `0032/AC-73`'e
döner: tam dört kayıt, sırası belli. `0031` spec metnine dokunulmaz; o kartın kaydıdır.
*Bedel:* yok.

**D23 — Adres satırında kişisel veri yok; tanınmayan sorgu parametresi `422`** (şart (a)).
- Liste ucu yalnız `page` ve `pageSize` tanır. `recent`, `summary` ve detay ucu hiç parametre
  tanımaz.
- Tanınmayan herhangi bir parametre (değeri boş olsa bile, adı ne olursa olsun) `422` döner:
  `{ type, status: 422, errorCode: "lead.unknown_query_parameter" }`. Bülten ucu aynı kuralla
  `newsletter.unknown_query_parameter` döner.
- Gövde parametrenin **adını da değerini de** taşımaz. Kimin ne gönderdiği yanıtla geri yansımaz
  (`0029` dersi: hata yolu gelen anahtarı taşıyabilir).
- Ad parametresinin büyük/küçük harfi tanınır (`Page`, `PAGESIZE` geçerli); yinelenen `page` geçerli
  değildir ve `422` döner.
- Panel adresi de aynı kurala uyar: liste ekranının adresinde yalnız `?page=` olabilir, detayın
  adresinde yalnız kimlik.

*Gerekçe:* adres tarayıcı geçmişine, `Referer` başlığına ve ters vekilin günlüğüne girer. Bir gün biri
ada göre arama eklemek isterse `?q=Ayşe` sessizce yok sayılıp günlüğe giden bir değer olmamalı; ilk
testte `422` ile kırılmalı. Araç listesinin "yok say" kuralı (`0010b`) ipucu taşıyan bir adresi
korumak içindi; burada korunacak bir ipucu yok, korunacak bir kişi var.
*Bedel:* araç listesiyle davranış farkı. Panel kendi isteğine fazladan parametre eklerse `422` alır;
bu bilerek istenen kırılmadır (AC-96).

**D24 — Pano için dar uç: `GET /api/admin/leads/recent`** (şart (b)).
- Yanıt: en çok 5 öğeli dizi, `captured_at` azalan, eşitlikte `id` azalan. Her öğe tam olarak
  `{ id, type, capturedAt, vehicleModelName }`.
- `fullName`, `isAnonymized`, `branchId` ve `status` **yok**. Kutu bunları basmıyor.
- Sayı sabittir (5); parametre almaz (D23).
- Projeksiyon SQL'dedir. Komut metni `full_name`, `phone`, `email`, `message` ve `idempotency_key`
  kolon adlarını içermez. `leads` şemasında tam 1 komut.
- `LeadsPolicy`, `no-store`.

*Gerekçe:* liste ucunun `fullName`'i kutunun istemcisine inerdi. "Arayüzde gizlemek yetmez" şartı
sözleşmede ölçülmek istiyor. Dar uç, kutunun ihtiyacını tam olarak tanımlar.
*Bedel:* `Leads`'te bir uç ve bir sorgu daha. `0031` D16'nın "var olan uç" ilkesinden bilinçli
ayrılış: var olan uç kişisel veri taşıyor.

**D25 — Kişisel veri taşıyan kayıtların `ToString`'i "[gizli]" basar; bunu bir kapı ölçer** (QA 1 B1).
- **Kural:** derleyicinin ürettiği `ToString()`'i bir dize üyesini basacak olan her kayıt (`record`,
  `record struct`), `ToString()`'i ezer ve sabit `"<TürAdı> [gizli]"` döner. Kapsam `Leads` ve
  `Leads.Contracts` derlemeleri.
- **Bugün etkilenenler** (Context):
  - `CaptureLeadRequest`, `CaptureLeadCommand`, `LeadNotificationDto`;
  - bu kartın `LeadAdminListItemDto`, `LeadAdminDetailDto`, `LeadAdminContactDto`,
    `LeadAdminRecentItemDto` kayıtları.
- **`EmailAddress.ToString()`:** adresi döndürmeyi bırakır ve aynı sabit metni döner (Proje Yöneticisi
  kararı, 2026-11-30, risk notuyla).
  - **Adresin tek erişimi `Value`'dur.** Bugünkü `internal string Value { get; }` kalır. Adresi
    bekleyen her çağrı onu kullanır; `ToString`, enterpolasyon, `string.Concat`, `string.Format`,
    sözlük anahtarı ve günlük şablonu adresin yolu değildir.
  - **`Obsolete(error)` yetmez.** `object` üzerinden yapılan sanal çağrı (`$"{email}"`,
    `email + ""`, `string.Format`, sözlük anahtarı) uyarı üretmez. Ölçü uçtan uca teslimattır (AC-113).
  - **Depo taraması** (main @ `3d91092`; `EmailAddress`, `LeadNotificationDto`, `CaptureLeadRequest`,
    `CaptureLeadCommand` adları için bütün `src/` ve `tests/`; her eşleşme okundu):

    | Yer | Kullanım | Dizeye çevrilme |
    |---|---|---|
    | `Leads/Domain/ContactDetails.cs:105–117` | `EmailAddress.Create(emailInput)` → `storedEmail = parsed.Value.Value` | yok; `Value` |
    | `Leads/Domain/ContactDetails.cs:100`, `Leads/Infrastructure/Configurations/LeadConfiguration.cs:79` | `EmailAddress.MaximumLength` sabiti | yok |
    | `Leads/Domain/EmailAddress.cs:55` | `ToString() => Value` | **bu kartta değişir** |
    | `Notifications/Application/NotificationDispatcher.cs:115, 203–235` | `LeadNotificationDto` → `lead.Email` (dize özelliği) | yok; özellik |
    | `Notifications/Application/LeadCapturedNotificationHandler.cs:42–81` | `talep.Email` | yok; özellik |
    | `Leads/Endpoints/LeadEndpoints.cs:48–58`, `Leads/Application/CaptureLead.cs:47` | istek ve komut özellik özellik kopyalanır | yok |
    | `tests/Notifications.Tests/Integration/{DonemTests,GercekSmtpTests,KuyrukTests,GizlilikTests}.cs` | `LeadNotificationDto` kurulur, `.Email` okunur | yok |
    | `Dealership/Domain/EmailAddress.cs` (ayrı tür) | şube e-postası | **kapsam dışı**: başka modülün türü, D25 dokunmaz |

    `ContactDetails` adresi `string` olarak saklar; `EmailAddress` hiçbir yerde saklanmaz,
    taşınmaz ya da günlüğe verilmez. Bildirimin alıcısı veritabanındaki `email` dizesidir.
  - Tarama uygulama sırasında main'in o anki hâlinde yinelenir ve sonucu PR'a yazılır.
- **Kişisel olmayan dize** (para birimi kodu, model adı) taşıyan kayıt da kurala girer. Ad ya da tipe
  bakarak ayırmak kapının olağan biçimi kaçırmasına yol açardı (0030 dersi).
- **Kapı (çalışma anında, ad bağımsız):** bir mimari test iki derlemedeki her kayıt türünü yansımayla
  bulur. Her birini başlatılmamış nesne olarak kurar ve bütün dize alanlarına benzersiz işaretler
  yazar: `internal` ve özel destek alanları dâhil, iç içe kayıtların alanları da. Sonra `ToString()`'i
  çağırır. Hiçbir sonuç işaret taşımaz. Kayıt türü, derleyicinin ürettiği `EqualityContract`
  üyesinden tanınır.
- **Pozitif kontrol:** kapı en az 7 kayıt türü bulur ve sayıyı raporlar. `LeadAdminDetailDto`'nun
  ezmesi kaldırılınca kırmızı verir. `ContactDetails`'in bir üyesi `public` yapılınca kırmızı verir.
- **Sabotaj kataloğu** (kapı olduğu için; en az 10 satır):

  | # | Biçim |
  |---|---|
  | K1 | ezmenin silinmesi |
  | K2 | `ToString() => base.ToString()` |
  | K3 | `PrintMembers` ezilir ve e-postayı ekler |
  | K4 | yeni, ezmesiz public konumsal kayıt; alan adı kişisel görünmüyor (`string? Note`) |
  | K5 | ezmesiz iç içe kayıt (üst kayıt ezilmiş, alt kayıt ezilmemiş) |
  | K6 | ezmesiz `record struct` |
  | K7 | `internal` bir üyenin `public` yapılması (`ContactDetails.Email`) |
  | K8 | ezme, işaretli alanı dize enterpolasyonuyla döndürür |
  | K9 | `Leads.Contracts`'ta ezmesiz yeni kayıt |
  | K10 | `init` özellikli (konumsal olmayan) public dize üyeli kayıt |

  Kırmızı vermeyen satır bulgudur; tablo PR'dadır (AC-108).

*QA 2 BULGU-2 (Proje Yöneticisi kararı):*
- Kapı tanınmayan üye türünü de işaretli değerle doldurur: `object`, `StringBuilder`, `Uri`, `MailAddress`,
  dize dizisi ve dize koleksiyonu arayüzleri, değer demetleri, `KeyValuePair` ve `BuildingBlocks` türleri
  (`PhoneNumber`, `Error`…).
- Generic kayıtlar her tür parametresi `string` olarak kapatılıp taranır; `struct` kısıtlı parametre `int`
  ile kapatılır. Kapatılamayan tanım kapıyı kırmızıya düşürür, sessizce atlanmaz (QA 2 BULGU-6a).
- Ölçülemeyen üye türü temiz sayılmaz (QA 2 BULGU-6b).
  - Ek doldurulanlar: `Tuple<…>`, `JsonElement`, `Exception`, `ReadOnlyMemory<char>`/`Memory<char>`,
    `IPAddress`.
  - İzin listesi: sayısal ilkel türler, `decimal`, `Guid`, tarih/saat türleri, enum ve `ToString`'i ezmeyen
    türler (yalnız tür adını basar).
  - Ne doldurulabilen ne de izin listesinde olan bir üye türü kapıyı kırmızıya düşürür.
  - QA 2'nin H1–H6'sı regresyon satırıdır; hepsi kırmızı.
- QA 2'nin G0–G12'si `KayitMetniKapisiTests`'te regresyon satırıdır. G5 (`Error` üyesi) genişleyen kapıda
  kırmızıdır: `Error.Code` bir dize ve kural kişisel olmayan dizeyi de kapsar.
- G10 (`ToString`'i ezen düz sınıf) kayıt değildir; kapsam dışı.
- `PhoneNumber.ToString` değişmez (`BuildingBlocks`'ta ortak; Leads'teki kayıtlar zaten ezme taşıyor).
- Notifications'ın giden ileti kaydı anonimleştirme kartına (0033) bırakıldı.

*Gerekçe:* QA 1 `ContactDetails`'in bugün basmadığını ölçtü. Asıl açık konumsal kayıtlardı ve
üçü bugün açık. Kural ad değil davranış ölçtüğü için yeni kayıtları da kendiliğinden kapsar.
*Bedel:* var olan üç kayıt ve `EmailAddress` bu kartta değişir. Hata ayıklarken kaydın içeriği
`ToString`'de görünmez.

**D26 — `canAccess` kapalı başlar; her görünüm açık bir kümededir** (QA 1 B5).
- `canAccess`'in varsayılanı `false` olur.
- `AdminView` birleşimi bir `ADMIN_VIEWS` dizisinden (`as const`) türetilir. Her görünüm dört kümeden
  **tam birindedir**:
  - `AUTHENTICATED_VIEWS`: her rol (tanınmayan rol dâhil);
  - `MANAGER_VIEWS`;
  - `CONTENT_VIEWS`;
  - `LEADS_VIEWS`.
- Bugün varsayılana düşen yedi görünüm `AUTHENTICATED_VIEWS`'e yazılır: `dashboard`, `password`,
  `vehicles`, `vehicle-new`, `vehicle-edit`, `vehicle-media`, `two-factor`. Davranış değişmez.
- Bir vitest `ADMIN_VIEWS`'in her değerinin tam bir kümede olduğunu ölçer. Kümesi olmayan ya da iki
  kümede olan görünümde test kırılır.

*Gerekçe:* Tuzak 4'ün kökü varsayılanın açık olmasıydı. Kapalı varsayılan, yeni ekranı unutmayı
"herkese açık" değil "kimseye açık değil" yapar ve ilk testte görünür.
*Bedel:* yeni her görünüm bir kümeye yazılmak zorunda.

---

## Sahibe sorular

> Sade dille, öneriyle. Cevaplanana kadar öneri geçerli sayılır.
>
> **SS1–SS6: cevaplandı (2026-11-30)**, hepsi önerilen seçenek (başlıktaki not). Sorular kayıt
> için yerinde duruyor.

**SS1 — Talepleri kimler görsün?**

Talepte müşterinin adı, telefonu ve e-postası var.
- **(a) Öneri:** yönetici ve bütün satış danışmanları görür. Danışman bütün şubelerin taleplerini
  görür. İçerik editörü hiçbir talebi görmez.
- (b) Yalnız yönetici görür. Danışman müşteriyi yalnız e-postadan öğrenir.
- (c) Danışman yalnız kendi şubesinin taleplerini görür. Bugün sistemde şubeye göre yetki yok; bu
  ayrı ve büyük bir iş olur.

**SS2 — Talep listesinde ne görünsün?**
- **(a) Öneri:** listede tarih, talep tipi, araç, şube ve müşterinin adı görünür. Telefon, e-posta
  ve mesaj yalnız talep açılınca görünür. Pano'daki kutuda müşterinin adı da görünmez, yalnız talep
  tipi, araç ve zaman.
- (b) Listede telefon ve e-posta da görünsün. Daha hızlı arama yapılır, ama ekrana bakan herkes
  hepsini görür.
- (c) Listede ad da görünmesin, yalnız baş harfleri. En az bilgi gösterir; müşteriyi listeden tanımak
  zorlaşır.

**SS3 — Talep "görüşüldü" diye işaretlenebilsin mi?**
- **(a) Öneri:** bu kartta hayır; talepler yalnız görüntülenir. Talebin akışı (danışmana atama,
  "iletişimde", "sonuçlandı") bir sonraki kartta tam haliyle gelir.
- (b) Bu kartta tek bir "görüşüldü" düğmesi olsun. Hızlı gelir, ama sonra gelecek akışla çakışır ve
  yeniden yapılır.

**SS4 — Müşteri "bilgilerimi silin" derse ne olsun? Talepler ne kadar saklansın?**
- **(a) Öneri:** bu kartta silme yok. Hemen sonraki kart, yöneticiye "kişisel bilgileri sil"
  düğmesini getirir: talep kaydı kalır, ad, telefon, e-posta ve mesaj silinir. Talepler ne kadar
  saklanacak, avukatınıza sorulacak sorular listesine eklenir.
- (b) Silme düğmesi bu kartta gelsin. Kart büyür ve bir hafta kadar gecikir.

**SS5 — Kimin hangi talebi açtığı kaydedilsin mi?**
- (a) Hayır.
- **(b) Öneri:** evet, sistem günlüğüne. Yalnız "hangi personel, hangi talebi, ne zaman" yazılır;
  müşterinin bilgisi yazılmaz. Bir şikâyet ya da veri sızıntısı şüphesinde bakılabilir.
- (c) Evet ve panelde de bir "kim baktı" ekranı olsun. Ayrı bir kayıt modülü ister; sonraya kalır.

**SS6 — Pano'da bülten için hangi sayılar görünsün?**
- **(a) Öneri:** iki sayı: "etkin abone" (teyit etmiş, bülten ona gidiyor) ve "teyit bekleyen"
  (e-postadaki bağlantıya henüz tıklamamış, bağlantısı hâlâ geçerli).
- (b) Yalnız etkin abone sayısı.

---

## Bilerek değişecek eski testler

> Şunlar tarandı:
> - `frontend/src`: `DASHBOARD_TILES`, `KUTULAR`, `canAccess`, `varsayilan(`, `getAllByRole('link')`,
>   `YUKLEYEN_GORUNUMLER`, `/api/admin/` istek listeleri, `leads|talep`;
> - `frontend/e2e`: `pano.spec.ts`'in `KUTULAR`'ı ve `kanitMasaustu` çağrıları, `/api/leads`;
> - `tests/`: `Leads`, `Identity.Contracts`, `AdminSurface`, `Location`, `RoutePrefix`.
>
> Her vitest ve Host satırı için e2e ikizi arandı.

| Test | Bugün ne ölçüyor | Neden değişir | Yeni hâli | e2e ikizi |
|---|---|---|---|---|
| `frontend/src/app/admin/Pano.test.tsx:659` `0031/AC-61` | kayıt defteri tam üç kayıt; talep ya da bülten kaydı **yok** | D16 dördüncü kaydı ekler, D22 | `0032/AC-73`: tam dört kayıt, sıra `[vehicle-counts, recent-vehicles, draft-content, leads]` | yok → yeni `0032/AC-87` |
| `Pano.test.tsx:84` `varsayilan()` | beş yolun taklidi | taklit edilmeyen yol `404` döner; Yönetici ve danışmanda talep kutusu hataya düşer. `0031/AC-62` gibi "hata yok" ölçen testler kırılır | `/api/admin/leads/recent` ve `/api/admin/newsletter/summary` taklitleri eklenir | — (yardımcı) |
| `Pano.test.tsx:148` `KUTULAR` | üç kutu kimliği; AC-6, AC-34 ve AC-60/61 bunu kullanır | Yönetici artık dört kutu görür | `KUTULAR` dört kayıt; İçerik Editörü testleri (AC-8) üç kutuluk ayrı bir listeyle | `pano.spec.ts:20` değişmez (bkz. alttaki satır) |
| `Pano.test.tsx:173` `0031/AC-6` başlığı | "Yönetici kökte üç kutulu Pano'yu görür" | dört kutu | başlık "dört kutulu"; gövde `KUTULAR`'dan | `pano.spec.ts:217` AC-65: gövde geçer, başlık bayatlar; dokunulmaz |
| `Pano.test.tsx:730` `0031/AC-70` | Yöneticinin tam **dört** isteği paralel | iki istek daha | altı istek: dörde ek olarak `/api/admin/leads/recent` ve `/api/admin/newsletter/summary` | `pano.spec.ts:261` AC-71 değişmez (yalnız kendi kutularına bakar) |
| `Pano.test.tsx:345` `0031/AC-34` döngüsü | her kutunun ucu `401` alınca gezinme | yeni kutunun iki ucu var | eşlemeye `dashboard-leads` iki satırla girer (iki uç ayrı ayrı) | `0032/AC-81` |
| `Pano.test.tsx:310` `YUKLEYEN_GORUNUMLER` | yükleme yapan her ekranın `401` yolu | iki yeni ekran | `/admin/leads` ve `/admin/leads/l1` eklenir | `0032/AC-61` e2e'si yok; `401` yolu `0031` e2e'siyle aynı yardımcıdan geçer |
| `Pano.test.tsx:630` `0031/AC-61, AC-60` (genişleme) | `[...KUTULAR, test-kutusu]` sırası | `KUTULAR` dört | gövde değişmez, `KUTULAR` dört olduğu için geçer | — |
| `frontend/src/shared/lib/adminAccess.ts` `canAccess` varsayılanı (testi yok; `Pano.test.tsx:238` `0031/AC-11` ve `:206` `0031/AC-9` `auditor` dolaylı ölçüyor) | kümede olmayan görünüm her role **açık** | D26: kapalı başlar | yedi görünüm `AUTHENTICATED_VIEWS`'te; `0031/AC-9` ve `AC-11` değişmeden geçer; yeni `0032/AC-110–112` | `pano.spec.ts:121` `0031/AC-15` değişmez |
| `CaptureLeadRequest`, `CaptureLeadCommand`, `LeadNotificationDto`, `EmailAddress` `ToString()` (testi yok) | derleyicinin ya da elle yazılmış metni kişisel veriyi basar | D25 | `"<TürAdı> [gizli]"`; `0032/AC-106` | — |
| `frontend/src/app/admin/IcerikPaneli.test.tsx:160` `0017/AC-111` | İçerik Editörünün gezinmesi `['Pano', 'İki adımlı doğrulama', 'Araçlar']` | **değişmez**: editör "Talepler"i görmez | aynı; `0032/AC-49`'un kanıtı | `0032/AC-86` |
| `tests/Architecture.Tests/IzinMetniMimariTests.cs:156` `0019/AC-55` | Leads satırı = `[Content, VehicleCatalog, VehicleReference]` (sabit) ve koddaki referanslar | `Leads.csproj` → `Identity.Contracts` (D2) | sabit liste `Identity`'yi de taşır; harita satırı D19 ile güncellenir; DisplayName değişmez | — (mimari) |
| `tests/Host.Tests/YonetimYuzeyiKorumasiTests.cs:21` `0006/AC-23` | `/api/admin` altındaki her uç oturumsuz `401` | **değişmez**: dört yeni uç kendiliğinden taranır | aynı; `0032/AC-1`'in genel kanıtı | — |
| `tests/Architecture.Tests/BildirimSinirTests.cs:93` `0009/AC-31` | Notifications yalnız `X.Contracts`'a bağlı, tek atlama | **değişmez**: `Identity.Contracts` bir sözleşme projesi; `AdminSurface` bir arayüz değil | aynı | — |
| `docs/evidence/0031-ac15.png`, `0031-ac64.png`, `0031-yukleniyor.png`, `0031-hata.png`, `0031-bos.png` | `0031`'in görsel kanıtı | danışman ve Yönetici Pano'sunda dördüncü kutu görünür | **yeniden üretilmez** (`EVIDENCE_WRITE` yalnız kendi spec'iyle; `0031` B4 emsali). `0031-ac16.png` ve `0031-ac63-ar.png` editörün; değişmez | — |

---

## Acceptance Criteria

### Yetki (D2, D3, D17)

- **AC-1.** Oturumsuz `GET /api/admin/leads`, `GET /api/admin/leads/recent`,
  `GET /api/admin/leads/{id}` ve `GET /api/admin/newsletter/summary` `401` döner.
- **AC-2.** Yönetici dört uçtan `200` alır.
- **AC-3.** Satış Danışmanı dört uçtan `200` alır.
- **AC-4.** İçerik Editörü dört uçtan `403` alır.
- **AC-5.** Host'un `AuthorizationOptions`'ında `"admin.leads"` politikası vardır ve tek rol şartı
  tam olarak `manager` ile `sales_advisor`'ı ister. Ölçü kayıtlı politikanın kendisidir, kaynak metni
  değil.
- **AC-6.** Host'un uç listesinde `/api/admin/leads` ve `/api/admin/newsletter` ile başlayan uçlar
  tam olarak bu kartın dört `GET` ucudur. Başka metot ya da yol yoktur (C1).
- **AC-7.** `BranchId`'si A şubesi olan bir danışman, A ve B şubelerine bırakılmış iki talebi de
  listede görür.
- **AC-8.** Danışmanın rolü oturum açıkken İçerik Editörü'ne çevrilir; aynı oturumun bir sonraki liste
  isteği `403` alır.

### Liste ucu (D4)

- **AC-9.** Liste `capturedAt` azalan sıradadır. Aynı `capturedAt`'li iki talep `id` azalan sıradadır.
- **AC-10.** Yanıt `PagedResult` zarfındadır: `items`, `page`, `pageSize`, `totalCount`, `totalPages`.
  *AP-08 notu (Proje Yöneticisi, QA 2 turu):* `totalPages` zarfın parçası; metne eklendi.
- **AC-11.** `pageSize` verilmezse 25'tir.
- **AC-12.** `pageSize=1000` `200` döner, yanıtın `pageSize`'ı 100'dür ve `items` en çok 100 öğedir.
- **AC-13.** `page=0`, `page=-1` ve `page=abc` 1. sayfayı döner; `pageSize=abc` ve `pageSize=0`
  varsayılanı (25).
- **AC-14.** Son sayfanın ötesi `200`, boş `items` ve doğru `totalCount` döner.
- **AC-15.** Bir satırın JSON anahtarları tam olarak `id`, `type`, `status`, `capturedAt`,
  `branchId`, `vehicleModelName`, `fullName`, `isAnonymized`'dır.
- **AC-16.** Liste isteğinin `leads` şemasındaki komutlarının metni (TraceId ile süzülmüş) `phone`,
  `email`, `message` ve `idempotency_key` kolon adlarını içermez.
  *AP-08 notu (Proje Yöneticisi kararı, 2026-11-30):* ölçü "değer seçilmez"dir. D4'ün anonimlik sınaması
  bu kolonların adını komut metnine yazar. `phone`, `email` ve `message` yalnız `<kolon> IS NULL` ya da
  `IS NOT NULL` biçiminde geçebilir (`CASE WHEN` içinde de). Değer olarak projeksiyonda geçmez. Pozitif
  kontrol: projeksiyonda değer olarak geçen kolon yakalanır.
- **AC-17.** Liste isteği `leads` şemasında en çok 2 EF komutu çalıştırır. Pozitif kontrol:
  sayaç en az 1 komut görür.
- **AC-18.** Kişisel alanları boşaltılmış talep listede kalır: `fullName: null`, `isAnonymized: true`.
- **AC-19.** `type` ve `status` koddur: `information_request`, `new`. Çevrilmiş ad dönmez.
- **AC-20.** Liste yanıtı `Cache-Control: no-store` taşır.

### Detay ucu (D5, D6)

- **AC-21.** Detay D5'teki alanların hepsini, talep anındaki değerleriyle döner.
- **AC-22.** Yetkili role bilinmeyen kılavuz kimlik `404` döner, `application/problem+json`,
  `errorCode: "lead.not_found"`.
- **AC-23.** Yetkili role kılavuz olmayan kimlik (`/api/admin/leads/abc`) AC-22 ile aynı `404`'ü ve
  gövdeyi döner.
- **AC-24.** Anonim talepte `contact`'ın dört alanı `null`, `isAnonymized: true`. `consentGiven`,
  `privacyNoticeStatus` ve `vehicle` korunur.
- **AC-25.** `vehicle.vehicleId`, talebin ilanının aracının kimliğidir.
- **AC-26.** İlanı bulunamayan talepte `vehicle.vehicleId` `null`, yanıt `200`.
- **AC-27.** KWD fiyatlı talepte `amount` `1250.500` ve `minorUnitExponent` `3` olarak döner.
- **AC-28.** Detay isteği `leads` şemasında 1, `vehicle_catalog` şemasında en çok 1 komut çalıştırır.
- **AC-29.** Detay yanıtı `Cache-Control: no-store` taşır.
- **AC-30.** `privacyNoticeStatus` üç durumda `published`, `not_published` ve `not_recorded` kodlarını
  döner.

### Bülten özeti (D8)

- **AC-31.** Teyit edilen abonelik `activeCount`'u 1 artırır.
- **AC-32.** Bağlantı süresi geçerli bekleyen abonelik `pendingCount`'u 1 artırır.
- **AC-33.** Bağlantı süresi geçmiş bekleyen abonelik iki sayıyı da artırmaz.
- **AC-34.** Teyit edip çıkmış abonelik iki sayıyı da artırmaz.
- **AC-35.** Yanıtın anahtarları tam olarak `activeCount` ve `pendingCount`'tur.
- **AC-36.** Özet isteği `notifications` şemasında tam 1 komut çalıştırır.
- **AC-37.** Özet yanıtı `Cache-Control: no-store` taşır.
- **AC-38.** Hiçbir modül projesi `Notifications` ya da `Notifications.Contracts`'a referans vermez
  (`Leads` dâhil).

### Kişisel veri ve günlük (D11, D12)

- **AC-39.** İşaret değerli bir talep bırakılır, liste ve detay okunur. Bu sırada `Trace`
  seviyesinde yakalanan hiçbir günlük kaydı işaretlerden birini taşımaz: mesaj, argüman, kapsam ve
  istisna metni dâhil.
- **AC-40.** Pozitif kontrol: aynı yakalayıcı bu akışta bir `lead.detail_viewed` kaydı ve en az bir
  `Microsoft.EntityFrameworkCore.Database.Command` kaydı görür.
- **AC-41.** Negatif kanıt: D11 kataloğunun S1–S20 biçimlerinin her biri ayrı ayrı uygulanınca AC-39
  kırmızı verir. Sonuçlar PR'da tablodadır.
- **AC-42.** Başarılı her detay isteği tam bir `lead.detail_viewed` kaydı yazar: seviye
  `Information`, `LeadId` talebin, `StaffId` isteyenin kimliği.
- **AC-43.** Şu istekler `lead.detail_viewed` kaydı yazmaz:
  - `404`, `403` ve liste isteği;
  - araç kimliği okuması istisna attığı için `500` dönen detay isteği (D12).
- **AC-44.** İşaret değerli `ContactDetails`'in `ToString()`'i işaretleri içermez. Pozitif kontrol:
  `Email` üyesi `public` yapılınca test kırmızı verir.

### Panel rotası ve gezinme (D13)

- **AC-45.** `parseRoute('/admin/leads')` `{ kind: 'admin', view: 'leads' }` döner.
- **AC-46.** `parseRoute('/admin/leads/l1')` `view: 'lead-detail'` ve `id: 'l1'` döner.
- **AC-47.** `/admin/leads/l1/x` Pano'yu basar ve adres `replaceState` ile `/admin` olur.
- **AC-48.** Yönetici ve Satış Danışmanının gezinmesinde "Talepler" (`href="/admin/leads"`)
  "Araçlar"dan hemen sonra gelir.
- **AC-49.** İçerik Editörünün ve tanınmayan rolün gezinmesinde "Talepler" yoktur.
- **AC-50.** İçerik Editörü `/admin/leads`'i açınca `admin-no-access` görür ve `/api/admin/leads`
  isteği gitmez.
- **AC-51.** Liste ve detay ekranında gezinmedeki "Talepler" `aria-current="page"` taşır.

### Liste ekranı (D7, D14)

- **AC-52.** Yanıt gelene kadar yükleniyor göstergesi görünür.
- **AC-53.** Her satır tarihi, tip etiketini, araç modelini, şube adını, müşterinin adını ve durum
  etiketini basar.
- **AC-54.** Boş listede "Henüz talep yok" görünür.
- **AC-55.** `500`'de "Talepler getirilemedi" ve "Yeniden dene" görünür; düğme isteği yineler. Ekranda
  durum kodu, `traceId` ve uç yolu yoktur.
- **AC-56.** Anonim satırın ad hücresinde "Anonimleştirildi" yazar.
- **AC-57.** Şube isteği `500` dönünce satırlar basılır, şube hücresi "—" olur ve hata bandı görünmez.
- **AC-58.** Kapalı şubeye ait talepte şube adı görünür; listede olmayan şube kimliğinde "—".
- **AC-59.** Tek sayfada sayfalama denetimi basılmaz. 2. sayfaya geçmek `page=2` isteği atar.
- **AC-60.** Satır `/admin/leads/{id}` bağlantısıdır; tıklanınca detay açılır.
- **AC-61.** İlk yükleme gövdesiz `401` alınca bulunulan adrese tam gezinme olur; "getirilemedi"
  görünmez (`0031` D8).
- **AC-62.** `403` alınca `admin-no-access` görünür.

### Detay ekranı (D15)

- **AC-63.** Detay R3'ün alanlarını basar: tip ve durum etiketle, dil adıyla, izin "Var"/"Yok" olarak.
- **AC-64.** Telefon `tel:`, e-posta `mailto:` bağlantısıdır; ikisi de `dir="ltr"` taşır.
- **AC-65.** Çok satırlı mesaj satır sonlarıyla basılır ve `dir="auto"` taşır.
- **AC-66.** Anonim talepte anonimleştirme notu görünür; `tel:` ve `mailto:` bağlantısı yoktur.
- **AC-67.** `vehicleId` varsa model adı `/admin/vehicles/{vehicleId}` bağlantısıdır; `null` ise model
  adı bağlantısız basılır.
- **AC-68.** Fiyat:
  - KWD fiyatı üç ondalıkla basılır;
  - `onRequest` "Fiyat sorunuz" basar;
  - fiyatsız görüntü "—" basar.
- **AC-69.** `404`'te "Talep bulunamadı" ve `/admin/leads` bağlantısı görünür.
- **AC-70.** `500`'de "Talep getirilemedi" ve "Yeniden dene" görünür; düğme isteği yineler.
- **AC-71.** Aydınlatma metni kaydı üç kodun her biri için kendi etiketini basar.

### Pano kutusu (D16)

- **AC-72.** Yönetici ve danışman `dashboard-leads` kutusunu görür. İçerik Editörü ve tanınmayan rol
  görmez ve onlarda `/api/admin/leads` ile başlayan ve `/api/admin/newsletter/summary` istekleri
  gitmez.
- **AC-73.** Uygulamanın kayıt defteri tam dört kayıttır, sırası
  `[vehicle-counts, recent-vehicles, draft-content, leads]`.
- **AC-74.** Kutunun iki isteği hiç çözülmeyen sözlerle kurulunca ikisi de yapılmıştır:
  `/api/admin/leads/recent` ve `/api/admin/newsletter/summary`. Sorgu dizeleri boştur.
- **AC-75.** Son talepler parçası en çok 5 satır basar. Her satır `^/admin/leads/[^/]+$` bağlantısıdır
  ve tipi, araç modelini ve zamanı taşır.
- **AC-76.** Talep yokken parçada "Henüz talep yok" görünür.
- **AC-77.** Bülten parçası iki sayıyı etiketiyle basar; Arapçada Latin rakamla.
- **AC-78.** Bülten ucu `500` dönünce yalnız bülten parçası "Yeniden dene" basar; son talepler parçası
  hazırdır. Düğme yalnız bülten isteğini yineler.
- **AC-79.** Talep ucu `500` dönünce yalnız son talepler parçası hata basar; bülten parçası hazırdır.
- **AC-80.** Parçalardan biri `403` alınca yalnız o parça gizlenir. İkisi de `403` alınca
  `dashboard-leads` basılmaz. İkisinde de `-error` öğesi yoktur.
- **AC-81.** Parçalardan biri gövdesiz `401` alınca kabuk bulunulan adrese gider (`0031` D8).
- **AC-82.** Negatif kanıt: `canAccess`'te talep görünümleri İçerik Editörüne açılınca AC-72 kırmızı
  verir ve talep isteği gider.

### RTL, 320 px ve gerçek akış (D14–D16, D21)

- **AC-83.** Arapça tercih eden Yöneticinin liste ve detay ekranları:
  - `dir="rtl"`;
  - telefon ve e-posta LTR olarak yalıtılmış;
  - rakamlar Latin;
  - ham çeviri anahtarı yok.
- **AC-84.** 320 px genişlikte liste, detay ve Pano'da yatay kaydırma yoktur.
- **AC-85.** [E] Yönetici yönetim ucundan bir araç açıp yayınlar. Ziyaretçi o ilana talep bırakır.
  Yönetici talebi listenin ilk satırında görür; açınca adı, telefonu, e-postayı ve mesajı görür.
- **AC-86.** [E] Yeni Satış Danışmanı aynı talebi listede görür. Yeni İçerik Editörü `/admin/leads`'te
  `admin-no-access` görür ve gezinmesinde "Talepler" yoktur.
- **AC-87.** [E] Yönetici Pano'da talep kutusunu görür. Az önceki talebin satırı vardır ve tıklanınca
  detay açılır.
- **AC-88.** [E] Ana sayfadan bülten aboneliği istenince Pano'daki "Teyit bekleyen" sayısı 1 artar
  (fark ölçüsü). Mailpit'teki teyit bağlantısı açılınca "Etkin abone" 1 artar ve "Teyit bekleyen" 1
  azalır.

### Belgeler, paket ve şema (D9, D19, D20)

- **AC-89.** `docs/architecture.md` § 1'de Leads satırı `Identity`'yi gösterir ve `0019/AC-55`
  yeşildir. Notifications satırı da `Identity`'yi gösterir.
- **AC-90.** § 7 Karar Defteri'nde `0032`'li "Panelde talep okuma yüzeyi" satırı vardır.
- **AC-91.** `docs/deploy.md` § 5'te "Talepler — KVKK" maddesi vardır. Madde şunları anar:
  - saklama süresi;
  - anonimleştirmenin panelde olmadığı;
  - `lead.detail_viewed` kayıtlarının saklanması;
  - "`Microsoft.AspNetCore` `Debug`'a açılırsa istek yolu günlüğe girer; panel yolları yalnız kimlik
    taşır" notu.
- **AC-92.** İlk paket main'e göre en çok +48 B (gzip) büyür.
- **AC-93.** `leads` ve `notifications` şemalarında yeni migration yoktur.

### Ek şartlar (Proje Yöneticisi, 2026-11-30)

- **AC-94.** (a) Liste ucuna tanınmayan bir sorgu parametresi (`q=x`, `name=`, `sort=new`) `422`
  döner, `errorCode: "lead.unknown_query_parameter"`. Gövde parametrenin adını ve değerini içermez.
- **AC-95.** (a) `recent`, detay ve bülten özeti uçlarına herhangi bir sorgu parametresi `422` döner;
  bülten ucunda `errorCode: "newsletter.unknown_query_parameter"`.
- **AC-96.** (a) Panelin liste, detay ve Pano isteklerinin sorgu dizesi yalnız `page` ve `pageSize`
  taşır. Liste ekranının tarayıcı adresi en çok `?page=` taşır.
- **AC-97.** (b) `GET /api/admin/leads/recent` yanıtının öğelerinin JSON anahtarları tam olarak `id`,
  `type`, `capturedAt`, `vehicleModelName`'dir; öğe sayısı en çok 5'tir.
- **AC-98.** (b) `recent` isteğinin `leads` şemasındaki komut metni (TraceId ile süzülmüş)
  `full_name`, `phone`, `email`, `message` ve `idempotency_key` kolon adlarını içermez; komut sayısı
  tam 1'dir.
- **AC-99.** (b) Pano'nun Yönetici için yaptığı isteklerde `/api/admin/leads?` biçimli bir liste
  isteği yoktur.
- **AC-100.** (b) İşaret adlı bir talep varken Pano'nun bütün yanıtlarının gövdesi (ağ katmanında
  yakalanan) işareti içermez. [E]
- **AC-101.** (c) `AdminPaging:MaxPageSize=1000` ve `AdminPaging:PageSize=500` ile kurulan Host'ta
  liste ucunun varsayılanı 25, `pageSize=1000`'in sonucu 100'dür.
- **AC-102.** (c) İçerik Editörü var olan bir kimliği, olmayan bir kılavuz kimliği ve `abc`'yi
  istediğinde üçü de `403` döner; üç yanıtın durum kodu, gövdesi ve `Content-Type`'ı aynıdır.
- **AC-103.** (c) Oturumsuz istek aynı üç kimlik için aynı `401`'i alır.
- **AC-104.** (d) PR'daki sabotaj tablosu en az 20 satırdır: S1–S20 ve DEV'in eklediği satırlar.
  Her satırda AC-39'un kırmızı sonucu vardır. QA 2'nin ayrı denemeleri ayrı bir bölümde yazılıdır.
- **AC-105.** *(Proje Yöneticisi kararı, 2026-11-30)* Kılavuz olmayan kimlikler, hem TestServer'da
  hem Kestrel'li Host'ta:
  - Yönetici için `GET /api/admin/leads/abc`, `/api/admin/leads/%01x` ve 2 000 karakterlik bir
    kimlik `404` döner, `errorCode: "lead.not_found"`. `400`, `422` ya da `500` dönmez.
  - Gövde AC-22'nin gövdesiyle bayt bayt aynıdır; kimliğin hiçbir parçasını içermez.
  - Bu isteklerde EF komut kaydı yoktur.
  - İşaretli bir kimlikle yapılan istekte, `Trace` seviyesinde yakalanan hiçbir günlük kaydı işareti
    taşımaz (D11'in yakalayıcısı).
  - Kestrel'li Host'ta `/api/admin/leads/%00x` `400` döner, `500` dönmez ve yanıt gövdesi `x`'i
    içermez (`0029` AC-67).
  - *AP-08 notu (Proje Yöneticisi kararı, 2026-11-30):* ASP.NET Core'un istek kapsamı o isteğin her
    kaydına `RequestPath` yazar. Kimlik işareti için o kapsam ölçüden hariç tutulur; gerekçe C11 ve
    CLARIFY B2 (yol yalnız kimlik taşır). Mesaj, şablon argümanları, olay adı ve istisna metni
    ölçülür. Kişisel işaretler ve sorgu işareti kapsamlar dâhil her yerde ölçülür. Pozitif kontrol:
    D11 kataloğunun S7 ve S8 satırları.

### CLARIFY (QA 1, 2026-11-30)

- **AC-106.** *(B1)* `Leads` ve `Leads.Contracts`'taki her kayıt türü, bütün dize alanlarına
  işaret yazılmış hâlde (iç içe kayıtlar ve `internal` alanlar dâhil) `ToString()`'te işaret
  taşımaz. `CaptureLeadRequest`, `CaptureLeadCommand`, `LeadNotificationDto` ve bu kartın dört DTO'su
  `"<TürAdı> [gizli]"` döner. `EmailAddress.ToString()` adresi döndürmez.
- **AC-107.** *(B1)* Pozitif kontrol: kapı en az 7 kayıt türü bulur. `LeadAdminDetailDto`'nun ezmesi
  kaldırılınca kırmızı verir.
- **AC-108.** *(B1)* PR'da D25'in K1–K10 sabotaj tablosu vardır ve her satır kırmızıdır.
- **AC-109.** *(B2)* D11'in yakalayıcısında:
  - `Microsoft.AspNetCore.Hosting.Diagnostics` kategorisinden kayıt yoktur;
  - `Microsoft.AspNetCore` altından en az bir `Information` kaydı ve `CarGallery.*` altından en az
    bir kayıt vardır;
  - `Microsoft.AspNetCore` altından `Debug` kaydı yoktur.
- **AC-110.** *(B5)* `canAccess` hiçbir kümede olmayan bir görünüm adı için her rolde `false` döner.
- **AC-111.** *(B5)* `ADMIN_VIEWS`'in her değeri dört kümeden tam birindedir. Kümesi olmayan bir
  görünüm eklenince test kırmızı verir.
- **AC-112.** *(B5)* `dashboard`, `password`, `vehicles`, `vehicle-new`, `vehicle-edit`,
  `vehicle-media` ve `two-factor` için `canAccess` `manager`, `sales_advisor`, `content_editor` ve
  `auditor` rollerinde `true` döner.

### E-posta adresinin yolu (Proje Yöneticisi kararı, 2026-11-30)

- **AC-113.** [E] D25 değişikliğinden sonra benzersiz bir e-posta adresiyle bırakılan talebin
  ziyaretçi iletisi Mailpit'e **o adresle** ulaşır. Alıcı alanı tam olarak bırakılan adrestir ve
  `[gizli]` içermez. Şube bildirimi şubenin adresine ulaşır.
- **AC-114.** [E] Benzersiz bir adresle istenen bülten aboneliğinin teyit iletisi Mailpit'e o adresle
  ulaşır; alıcı alanı `[gizli]` içermez.
- **AC-115.** Negatif kanıt: `ContactDetails.Create`'te `parsed.Value.Value` yerine
  `parsed.Value.ToString()` (ya da `$"{parsed.Value}"`) yazılınca AC-113 kırmızı verir, çünkü alıcı
  `EmailAddress [gizli]` olur. Sonuç PR'dadır.
- **AC-116.** PR'da D25'in depo taraması main'in uygulama anındaki hâliyle yinelenmiştir. `EmailAddress`
  için `Value` dışında bir dize dönüşümü yoktur.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi. — 116/116; kriter → test tablosu #159 gövdesinde. AP-08: AC-10 (totalPages), AC-16, AC-105, D18 anahtarı, D11 yapısal sınırı, D25 izin listesi.
- [x] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0032-ac<n>.png`):
      liste, detay, anonim detay, Pano kutusu; boş, hata ve yükleniyor durumları; Arapça liste ve detay
      (`0032-ac83-ar.png`); 320 px (`0032-ac84.png`). `0031` kanıtları yeniden üretilmez (test tablosu). — `docs/evidence/0032-*.png` (liste, detay, anonim-detay, pano-kutusu, bos, hata, yukleniyor, ac83-ar, ac83-ar-detay, ac84); 0031 kanıtları yeniden üretilmedi.
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`). D11'in negatif kanıt
      tablosu PR'da: en az 20 satır, QA 2 denemeleri ayrı (AC-104). — Host 990, Leads 131, Notifications 173; D11 kataloğu iki katmanlı (61 satır + QA 2 son tur Y/R satırları), D25 kataloğu G0–G12, K1–K10, H1–H6.
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok. `0019/AC-55` güncellendi. — Architecture 208/208 (kapanış commit'inde yeniden koşuldu); 0019/AC-55 listesine Identity eklendi.
- [x] <!-- DoD:T5 --> Yeni migration **yok** (C9, AC-93). — migration yok (A `0032/AC-93`).
- [x] <!-- DoD:T6 --> Çeviri anahtarları TR/AR/EN üçünde de eklendi; eksik anahtar kontrolü yeşil. — üç küme; anahtar kapısı yeşil.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok** (D19). — terim yok.
- [x] <!-- DoD:T8 --> `docs/architecture.md` § 1 haritası ve § 7 Karar Defteri güncellendi (D19). — harita ve Karar Defteri satırı eklendi.
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). `prettier --check` yerelde koşturuldu. — head `3e3fe23`: CI beş iş yeşil (Backend 17 dk, blame-hang açık), ortak-ayar 8/8 gerçekten koştu; CI Frontend adımlarının hepsi yerelde.
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2 iki tur: @c354fff 4 gerçek (0/2/2) + 5 gürültü; yeniden kontrol @08a0aec 2 gerçek (0/2/0) + 2 gürültü. Hepsi `3e3fe23`'e kadar kapandı (5b bilinçli sınır, D11'e yazıldı).
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. D4'ün
      10 000 satırlık süre ölçümü ve D20'nin panel paketi farkı PR'da. — karşılanmayan kriter yok; D4 10 000 satır medyan 4,2 ms / en kötü 6,0 ms; panel parçası +3874 B, ilk paket +46 B (bütçe +48).
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-11-30, `4abfa21`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı. Taşımadan sonra `tests/Architecture.Tests`'in
      tamamı koşturuldu. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 4abfa21^:specs/0032-talepler-panel.md` → var; #158 → `ee861fe`. |
| **Kriter sayısı: önce → bugün** | 93 → 116 | Spec PR'ında 93 (D1–D22) → PM şartları ve CLARIFY ile 116 (D1–D26); uygulamada sayı değişmedi, metinler AP-08 ile netleşti. |
| **Spec revizyon sayısı** | 3 | CLARIFY turu (QA 1, 6 bulgu, 0/2/4) + plan/uygulama AP-08 (AC-16, AC-105, D18 anahtarı) + QA 2 sonrası AP-08 (AC-10 totalPages, D11 yapısal katman sınırı, D25 izin listesi). |
| **Düzeltme turu sayısı** | 2 | QA 2 turu (BULGU-1…4) + yeniden kontrol (BULGU-5, 6). |
| **Dış bulgu (gerçek/gürültü)** | 6 / 7 | QA 2 ilk tur 4/5 (0/2/2: D11 kapısı 20 biçimin 16'sında yeşil, D25 üye türünü görmüyordu, page int taşması 500, kaymış yorum); yeniden kontrol 2/2 (telefonun ulusal biçimi + ayrı sınıf [LoggerMessage] iki katmanı birlikte deldi; D25 Tuple/JsonElement/Exception/IPAddress ve kısıtlı generic sessizce geçiyordu). |
| **Uygulama içi bulgu** | 4 | Konsol yakalayıcısında ABBA kilitlenmesi (Host.Tests yerelde 3 sa 40 dk, CI'da 2 sa asılı; PM iptal etti) · outbox OccurredAt µs hassasiyeti · 5134 Host'u QA 2 commit'lerinden önceki ikiliyle açık kalmıştı · trade_in etiket anahtarı vitrin sınırı kapısına takıldı (D18). |
| **Regresyon sayısı** | 0 | Tablo dışı değişen tek şey `ci.yml` (blame-hang, timeout 30), PM onaylı; araç listesindeki int taşması önceden vardı, aynı PR'da kapandı. |
| **Kaçan hata** | **izleniyor** | Merge 2026-11-30 (`4abfa21`). |

**Bu spec'ten çıkarılan ders:**

1. **Kapı dersi üçüncü kez ödendi, ama bu kez brifte yazılıydı** (BULGU-1, 2, 5, 6). Sabotaj şartı DEV'in
   kataloğunu 20+ satıra çıkardı; QA 2 yine de dönüşüm (büyük harf, URL/JSON, ulusal telefon) ve tür
   (Tuple, Exception, kısıtlı generic) eksenlerinde deldi. İşaret ölçüsü değeri değil **dönüşüm uzayını**
   kapsamalı; bilinmeyen tür sessizce boş kalmamalı, izin listesi dışında kırmızı vermeli.
2. **İki katman, ayrı kör noktalar.** Çalışma anı katmanı değeri, yapısal katman yolu görür; R3 ikisinin
   kör noktasının kesişimiydi. Katman eklerken "ikisini birden deliyor mu" satırı kataloğa girer.
3. **Global durumu değiştiren test kilitsiz ve Host'tan önce kurulur.** Console.SetOut çatalı özgün
   yazıcıya iletince ABBA kilitlenmesi oldu; belirti 1 ms'lik "Failed" yığınıydı, mantık hatasına benzedi.
   CI Backend artık `--blame-hang-timeout 10m` ve `timeout-minutes: 30` ile koşuyor; adım olağan süresinin
   üç katını geçerse beklenmez, bakılır.
4. **Yığın yeniden derlemesi koşan bir tam takımla aynı ağaçta yapılmaz** — asıl nedeni (kilitlenme) bir
   süre gizledi.
