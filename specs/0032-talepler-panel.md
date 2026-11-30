# 0032 — Panelde talepler ve Pano'nun talep/bülten kutusu

| | |
|---|---|
| **Durum** | Onaylandı (2026-11-30 — Proje Yöneticisi kararı) |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `Leads`: iki yeni yönetim okuma ucu (liste, detay), erişim günlüğü satırı · `Notifications`: bülten özeti ucu · `VehicleCatalog.Contracts`: ilan → araç kimliği okuması · `Identity.Contracts`: yeni `LeadsPolicy` · Frontend: panel rotası `shared/lib/route.ts`, `shared/lib/adminAccess.ts`, yeni Talepler ekranları (`features/leads/admin`), Pano kayıt defterine dördüncü kayıt · `docs/architecture.md` § 1 ve § 7 · `docs/deploy.md` |
| **Bağımlı spec'ler** | `0005` (**D1**, R13, X4, **X5**) · `0006` (C18/AC-23 rota taraması, C19) · `0009` (D1 dar projeksiyon, AC-25) · `0017` (AC-111, AC-113) · `0018` (abonelik durumları, X6, AC-99 yaprak) · `0019` (L8, **AC-55** bağımlılık haritası) · `0029` (AC-53 "değer günlüğe girmez", iki hata biçimi) · `0030` (D9 `no-store`, kapı dersleri) · `0031` (**D2**, **D4**, D8, D16, D18, AC-11, **AC-61**, AC-72) |
| **Karar bekliyor** | yok — D1–D22 Proje Yöneticisi kararı (2026-11-30, dört ek şartla: (a)–(d); şartların karşılığı D23, D24); SS1–SS6 sahip kararı (2026-11-30). |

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
- `ContactDetails` ve `VehicleSnapshot` birer `readonly record struct`. Derleyicinin ürettiği
  `ToString()` **bütün üyeleri basar**; `{Contact}` diye günlüğe yazılan bir değer ad, telefon ve
  e-postayı taşır (D11).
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

1. **Kayıt yapısının `ToString()`'i.** `logger.LogInformation("{Contact}", lead.Contact)` derlenir
   ve dört kişisel alanı basar. Metin taraması bunu adla yakalayamaz (D11).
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
  `false` alır.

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

**D10 — Hata biçimi.** Bu kartın uçlarında gövde ya da doğrulanan bir alan yok, yani `0029`'un `422`
yolu **yok**. Dönebilecekler:
- `200`;
- `401` (oturum yok);
- `403` (rol);
- `404` (detay, D5).

Bir gün filtre gelirse Leads'in tek alanlı biçimi (`errorCode` + `field`) kullanılır.
*Bedel:* yok.

**D11 — Kişisel veri günlüğe girmez: çalışma anında işaret değeriyle ölçülür.** Bu kartın tek kapısı
budur. Yetki ve şema kuralları kaynak metni taramaz; kayıtlı politikayı, uç listesini ve proje
referanslarını ölçer (AC-5, AC-6, AC-38). Yazılış biçimi olmadıkları için sabotaj kataloğu
gerektirmezler.
- **Ölçü:** Host testi işaret değerli bir talep bırakır. Ad, telefon, e-posta ve mesaj benzersiz
  işaretler taşır. Test sonra listeyi, Pano okumasını ve detayı okur; bir liste isteğine de işaretli,
  tanınmayan bir sorgu parametresi koyar (`422` alır, D23). Bu sırada **bütün kategoriler** `Trace`
  seviyesinde yakalanır: mesaj, şablon argümanları, kapsamlar ve istisna metni. Hiçbir kayıt
  işaretlerden birini taşımaz.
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
  | S6 | kaynak üreticili `[LoggerMessage]` yöntemi, `ContactDetails contact` parametresiyle (`ToString`) |
  | S7 | `logger.BeginScope(new Dictionary<string, object> { ["phone"] = … })` |
  | S8 | `logger.BeginScope("{Email}", contact.Email)` |
  | S9 | dize enterpolasyonu: `logger.LogInformation($"… {contact.Email}")` |
  | S10 | takma ad: `var e = contact.Email; logger.LogInformation("{E}", e)` |
  | S11 | `{Contact}` ile kayıt yapısının kendisi |
  | S12 | `{@Detail}` ile yanıt DTO'su |
  | S13 | anonim nesne: `new { contact.Message }` |
  | S14 | `LeadsDbContext`'te `EnableSensitiveDataLogging()` |
  | S15 | işlenmeyen istisna; metni adı taşır, Host'un hata işleyicisi günlüğe yazar |
  | S16 | başka bir kategoriden yazım (Host ara katmanı), değer `HttpContext.Items` üzerinden |
  | S17 | arka planda yazım: talep olayının bildirim işleyicisi e-postayı günlüğe yazar; test dağıtımın bitmesini bekler |
  | S18 | `EventId`'nin adına değer: `new EventId(1, contact.Email)` |
  | S19 | önceden serileştirilmiş metin: `logger.LogInformation("{Body}", JsonSerializer.Serialize(dto))` |
  | S20 | `Microsoft.AspNetCore.Hosting.Diagnostics` sabitlemesinin (`0029` AC-54) kaldırılması; test işaretli bir sorgu parametresiyle istek atar (D23) |

  **Katalog en az 20 satırdır** (şart (d)). Sırası:
  1. bu spec'in S1–S20'si;
  2. DEV, uygulamada kendi bulduğu 15–20 olağan biçimi satır olarak ekler;
  3. QA 2 merge öncesi turunda kendi denemelerini ayrıca yapar ve sonucunu PR'a yazar.

  Kırmızı vermeyen her satır bir bulgudur: ölçü genişletilir, satır silinmez.

- **Kayıt yapılarının metni:** `ContactDetails`, `LeadAdminListItemDto` ve `LeadAdminDetailDto`
  `ToString()`'i kişisel değer basmaz. `PrintMembers` ezilir ya da `ToString` sabit bir metin döner.
  Birim testiyle ölçülür (AC-44). Bu kuralın tek başına kapı olmaması bilinçli; asıl ölçü çalışma
  anındaki işarettir.

*Gerekçe:* `0009` AC-25'in metin taraması `Notifications`'ta kalır. Leads için metin taraması S6,
S10, S11, S16 ve S19'u göremezdi (Tuzak 3).
*Bedel:* Host testi biraz yavaş; Trace seviyesi bütün kategorileri açar.

**D12 — Erişim kaydı uygulama günlüğüne** (SS5 (b)).
- Detay ucu, `200` döndüğünde bir kayıt yazar:
  - seviye `Information`;
  - olay adı `lead.detail_viewed`;
  - yapılandırılmış alanlar yalnız `LeadId` ve `StaffId` (oturumun `NameIdentifier`'ı).
- `404`, `403`, `401` ve liste isteği kayıt yazmaz.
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
- **Sayfalama:** araç listesinin bugünkü sayfalama bileşeni ve davranışı. Tek sayfada denetim basılmaz.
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
  - `/api/admin/leads/{id}` erişim günlüğünde yalnız kimlik taşıdığı.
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
- e2e bülten için yalnız "teyit bekleyen +1"i ölçer. Teyit bağlantısı e-postada; e2e onu okuyamaz.

*Bedel:* "etkin abone" e2e'de ölçülmez, yalnız Host'ta.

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
- **AC-10.** Yanıt `PagedResult` zarfındadır: `items`, `page`, `pageSize`, `totalCount`.
- **AC-11.** `pageSize` verilmezse 25'tir.
- **AC-12.** `pageSize=1000` `200` döner, yanıtın `pageSize`'ı 100'dür ve `items` en çok 100 öğedir.
- **AC-13.** `page=0`, `page=-1` ve `page=abc` 1. sayfayı döner; `pageSize=abc` ve `pageSize=0`
  varsayılanı (25).
- **AC-14.** Son sayfanın ötesi `200`, boş `items` ve doğru `totalCount` döner.
- **AC-15.** Bir satırın JSON anahtarları tam olarak `id`, `type`, `status`, `capturedAt`,
  `branchId`, `vehicleModelName`, `fullName`, `isAnonymized`'dır.
- **AC-16.** Liste isteğinin `leads` şemasındaki komutlarının metni (TraceId ile süzülmüş) `phone`,
  `email`, `message` ve `idempotency_key` kolon adlarını içermez.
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
- **AC-43.** `404`, `403` ve liste isteği `lead.detail_viewed` kaydı yazmaz.
- **AC-44.** İşaret değerli `ContactDetails`, `LeadAdminListItemDto` ve `LeadAdminDetailDto`
  nesnelerinin `ToString()`'i işaretleri içermez.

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
  (fark ölçüsü).

### Belgeler, paket ve şema (D9, D19, D20)

- **AC-89.** `docs/architecture.md` § 1'de Leads satırı `Identity`'yi gösterir ve `0019/AC-55`
  yeşildir. Notifications satırı da `Identity`'yi gösterir.
- **AC-90.** § 7 Karar Defteri'nde `0032`'li "Panelde talep okuma yüzeyi" satırı vardır.
- **AC-91.** `docs/deploy.md` § 5'te "Talepler — KVKK" maddesi vardır. Madde saklama süresini,
  anonimleştirmenin panelde olmadığını ve `lead.detail_viewed` kayıtlarının saklanmasını anar.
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

---

## Definition of Done

- [ ] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi.
- [ ] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0032-ac<n>.png`):
      liste, detay, anonim detay, Pano kutusu; boş, hata ve yükleniyor durumları; Arapça liste ve detay
      (`0032-ac83-ar.png`); 320 px (`0032-ac84.png`). `0031` kanıtları yeniden üretilmez (test tablosu).
- [ ] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`). D11'in negatif kanıt
      tablosu PR'da: en az 20 satır, QA 2 denemeleri ayrı (AC-104).
- [ ] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok. `0019/AC-55` güncellendi.
- [ ] <!-- DoD:T5 --> Yeni migration **yok** (C9, AC-93).
- [ ] <!-- DoD:T6 --> Çeviri anahtarları TR/AR/EN üçünde de eklendi; eksik anahtar kontrolü yeşil.
- [ ] <!-- DoD:T7 --> Yeni domain terimi **yok** (D19).
- [ ] <!-- DoD:T8 --> `docs/architecture.md` § 1 haritası ve § 7 Karar Defteri güncellendi (D19).
- [ ] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). `prettier --check` yerelde koşturuldu.
- [ ] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez.
- [ ] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. D4'ün
      10 000 satırlık süre ölçümü ve D20'nin panel paketi farkı PR'da.
- [ ] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi.
- [ ] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı. Taşımadan sonra `tests/Architecture.Tests`'in
      tamamı koşturuldu.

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
