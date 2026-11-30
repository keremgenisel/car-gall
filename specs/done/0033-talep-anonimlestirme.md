# 0033 — Talepte kişisel bilgileri silme (anonimleştirme)

| | |
|---|---|
| **Durum** | Tamamlandı (2026-12-01) — kararlar ve kriterler #160 → `e9a6b7c`, uygulama #162 → `0de4b09` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `Leads`: anonimleştirme ucu, `Lead.Anonymize`'ın imzası, iki kolon + kısıt + tetikleyici (migration), erişim günlüğü satırı, detay DTO'suna `anonymizedAt` · `Notifications`: SMTP taşıyıcısının hata günlüğü (D8), kayıt `ToString` kuralının bu derlemeye genişlemesi (D9) · Frontend: `features/leads/admin` detay ekranına düğme ve onay görünümü · `docs/deploy.md` § 5 ve § 6 · `docs/architecture.md` § 7 · `docs/domain.md` L6 |
| **Bağımlı spec'ler** | `0005` (R13, **X4**, AC-29, L6) · `0009` (C5, D1, D7, AC-24) · `0018` (D5, D27, D34, abonelik durumları) · `0012c` (C2 toplu eylem sınırı) · `0007` (AC-9) · `0032` (**D2**, **D4** `isAnonymized`, **D5**, D10, **D11**, D12, D15, D17, D23, **D25**, X2, X3) |
| **Karar bekliyor** | yok — SS1–SS5 sahip kararı (2026-11-30); D1–D20 Proje Yöneticisi kararı (2026-11-30); şartlar (a)–(d) D21–D24'te. Sırada QA 1 CLARIFY. |

> **Kaynak:** `0032` SS4 (a), sahip kararı (2026-11-30): "Hemen sonraki kart, yöneticiye 'kişisel
> bilgileri sil' düğmesini getirir: talep kaydı kalır; ad, telefon, e-posta ve mesaj silinir."
> Sahip sırayı da verdi: `0032`'den hemen sonra, test bakımı en sonda.
>
> **Sahibin cevapları (2026-11-30):** beşi de önerilen seçenek; D'ler zaten bunlara göre yazılmıştı.
> - **SS1 (a):** yalnız Yönetici (D1, D13).
> - **SS2 (a):** talep başına; aynı iletişimle bırakılmış talepler bağlantı olarak (D6, D13).
> - **SS3 (a):** bülten kaydına dokunulmaz; avukat sorusu (X2, D15).
> - **SS4 (a):** not ve silme tarihi; silen personelin adı panelde yok (D6, D13, X10).
> - **SS5 (a):** otomatik silme yok; avukat sorusu (X1).
>
> **Proje Yöneticisi kararı (2026-11-30):** D1–D20 onaylandı. Dört ek şart işlendi ve her biri bir
> kritere döndü:
> - Ek karar (2026-11-30, `db98f45`'ten sonra): ilgili talep öğesinden `isAnonymized` çıkarıldı; öğe
>   `{ id, type, capturedAt, vehicleModelName }` (D6, AC-22). AC-60'ın "silinen ilgili talep listeden
>   düşer" davranışı aynen kalır.
> - **(a)** "diğer talepler" eşleşmesi sunucuda, talebin kimliğiyle; e-posta ve telefon istemciye ve
>   adres satırına çıkmaz; silinmiş talep eşleşme kaynağı olamaz; öğeler kişisel veri taşımaz: D6, D21
>   → **AC-57**–**AC-61**; AC-21–AC-24 ve AC-46 bu şarta göre yeniden yazıldı;
> - **(b)** tetikleyici ve kısıtlar main'in şemasından migrate edilmiş veritabanında ölçülür, EF dışı ham
>   `UPDATE`'i de durdurur, geri dönüş planı yazılır: D3, D22 → **AC-62**–**AC-65**;
> - **(c)** silmeden önce yazılmış günlük satırları silinemez; `docs/deploy.md`'ye günlük saklama notu;
>   D12'nin günlük ölçüsü silmeden sonraki akışı da ayrıca kapsar: D10, D12, D23 → **AC-66**, **AC-67**;
> - **(d)** `0032` bağımlılığı ve `0032`'nin plan turundaki AP-08 notları dayanak olarak işlendi: D24 →
>   **AC-68**, **AC-69**.
>
> Var olan numaralar değişmedi.
>
> **CLARIFY (QA 1, 2026-11-30, `6135f75` üzerinde; 0/4/4 + B9):** Proje Yöneticisi kararıyla hepsi işlendi:
> - B1: test tablosu #159 @ `48b7131`'deki gerçek yollarla dolduruldu; `0032/AC-6` ve `0032/AC-93` satırları;
> - B2: AC-12'nin bariyeri okuma ile `SaveChanges` arasında; pozitif kontrol ve negatif kanıt: **AC-70**, **AC-71**;
> - B3: `e235c97`'de kapandı (QA 1 doğruladı);
> - B4: D12'nin kolon seçimi, `bytea` ve kodlanmış hâller; A27, A28: **AC-72**, **AC-73**;
> - B5: `deploy.md`'ye ölü satır sürümleri, WAL ve sunucu günlüğü; tetikleyici metni: **AC-74**, **AC-75**;
> - B6: silme ucunun `403`'ü görünümü kapatmaz; AC-45 yeniden yazıldı: **AC-76**, **AC-77**;
> - B7: depo taraması ezilen her Notifications kaydı için; Mailpit ölçüsü yeniden: **AC-78**, **AC-79**;
> - B8: işaretler koşuya özgü, maske parçası işaretli desen (D12);
> - B9: AC-24 yapısal ölçüyle yeniden yazıldı; D21 ve D24'ün metni daraltıldı.

> **Dayanak:** `0032` main'de **spec** olarak var (#158 → `ee861fe`). Uygulaması (#159) henüz merge
> olmadı. Bu spec `0032`'nin kararlarına (D-numaralarına) dayanır, uygulamanın satır numaralarına
> değil. **Uygulama #159 merge olduktan sonra başlar.** Context'teki kod doğrulaması main @ `ee861fe`
> üzerindedir; `0032`'nin getireceği dosyalar "`0032` D… ile gelir" diye işaretlidir.
>
> **Yapı bağımlılığı (şart (d)):** silme ucu (D1) `0032` D1–D5'in yönetim grubunun, `LeadsPolicy`'nin
> yanındaki `ManagerPolicy` kullanımının, D10'un hata eşlemesinin ve D23'ün parametre kuralının üstüne
> kurulur. Silinmiş talebin tanımı `0032` D4'ün `isAnonymized`'ıdır (dört kolon `NULL`). Detay DTO'su
> (D6) `0032` D5'in DTO'sunu genişletir. `0032`'nin plan turundaki AP-08 notları (#159, `feature/0032-talepler-panel`
> @ `48b7131`) bu spec'in dayanağıdır; D24 hangisinin nerede kullanıldığını yazar.

---

## Intent

Bir müşteri galeriye "bilgilerimi silin" dediğinde galeri yöneticisi bunu bugün yapamıyor: talepler
panelde görünüyor ama kişisel bilgileri silecek bir düğme yok. Kişisel Verileri Koruma Kanunu bu
isteğin yerine getirilmesini istiyor.

Bu iş bittiğinde yönetici, talebin sayfasından tek bir onaylı adımla o talebin adını, telefonunu,
e-postasını ve mesajını kalıcı olarak siler. Talep kaydı, istatistiği bozulmasın diye kalır: hangi
araca, hangi şubeye, ne zaman bırakıldığı. Silme kimin yaptığı ve ne zaman yapıldığıyla kaydedilir.
Silinen bilgi sistemin hiçbir yerinde (veritabanının herhangi bir tablosunda, sistem günlüğünde,
gönderilmeyi bekleyen e-postalarda) kalmaz; kalabileceği dış yerler (yedekler, e-posta sağlayıcısı)
kurulum belgesinde adıyla yazılıdır.

---

## Requirements

- **R1.** Yönetici bir talebin kişisel bilgilerini siler: ad, telefon, e-posta ve mesaj. Talep kaydı
  silinmez; tip, durum, şube, dil, tarih, araç bilgisi, iletişim izni ve aydınlatma metni bağı
  aynen kalır (L6, `0005` R13).
- **R2.** Silme geri alınamaz. Silinmeden önce yönetici neyin silineceğini ve geri alınamayacağını
  gören bir onay adımından geçer.
- **R3.** Silme yalnız Yöneticiye açıktır (SS1). Satış danışmanı ve İçerik Editörü silemez; düğmeyi
  görmez.
- **R4.** Silme, kimin ve ne zaman yaptığıyla kalıcı olarak kaydedilir. Kayıt silinen bilgiyi
  taşımaz.
- **R5.** Aynı talep iki kez silinemez. İki yönetici aynı anda silmeye çalışırsa yalnız biri silmiş
  sayılır ve yalnız bir kayıt yazılır.
- **R6.** Silinmiş talep panelde kalır: listede adsız, detayda "kişisel bilgileri silindi" notu ve
  silme tarihiyle (SS4). Pano kutusu değişmez (zaten ad göstermiyor).
- **R7.** Silme anında gönderilmeyi bekleyen ziyaretçi e-postası artık gönderilmez. Galeri bildirimi
  kişisel bilgi taşımadığı için olduğu gibi gider.
- **R8.** Silinen bilgi sistemin kendi saklama yerlerinin hiçbirinde kalmaz: veritabanının herhangi
  bir şeması ve tablosu, sistem günlüğü. Bu çalışma anında ölçülür (D12).
- **R9.** Bir talebin silinmesi aynı kişinin diğer taleplerini kendiliğinden silmez. Detay ekranı, aynı
  e-posta ya da telefonla bırakılmış diğer talepleri bağlantı olarak gösterir; yönetici her birini
  ayrı ayrı siler (SS2).
- **R10.** Bülten aboneliğine bu kart dokunmaz (SS3).
- **R11.** Yedekler ve e-posta sağlayıcısındaki kopyalar sistemin dışındadır; kurulum belgesi ne
  yapılacağını yazar (D10, D11).

---

## Constraints

### Uyulması zorunlu

- **C1.** `Leads` talebin tek yazma sahibidir (`0005` C1). Anonimleştirme agregatın kendi
  yönteminden geçer; agregatı atlayan `ExecuteUpdate` yoktur (`0012c` C2'nin ruhu, D4).
- **C2.** Kişisel veri modül sınırını geçmez. Yeni bir entegrasyon olayı yoktur; olay olsaydı
  outbox'a kalıcı yazılırdı (`LeadEvents.cs` doc comment'i, `0009` D1). Tüketici de yok (D7).
- **C3.** Talep satırı silinmez. `trg_leads_reject_delete` (`AddLeadDeleteGuard`) değişmez.
- **C4.** Yeni uç `0032`'nin yönetim yüzeyi kurallarını aynen taşır: `no-store`, tanınmayan sorgu
  parametresine `422` (`0032` D23), kılavuz olmayan kimliğe `404` (`0032` AC-105), rota kısıtı yok,
  yetkisiz role her kimlikte aynı `403` (`0032` D5).
- **C5.** Adres satırında kişisel veri yoktur. Uç yalnız talep kimliğini taşır; gövde okunmaz.
- **C6.** Durum değiştiren yönetim isteği başka kökenden reddedilir (`CrossOriginGuard`, C17/AC-30).
  Yeni uç bu korumanın içindedir ve ölçülür.
- **C7.** `0032` D11'in sızıntı kapısı ve D25'in `ToString` kapısı bu kartın yeni kodunu da kapsar.
- **C8.** Bir migration gelir (D3). Yalnız `leads` şemasında; başka modülün şemasına dokunmaz.
- **C9.** Vitrinin ilk paketi değişmez. Yeni ekran parçaları panelin tembel paketindedir.
- **C10.** Tam-bir-kez teslim vaat edilmez (`0009` C10). Silmeden önce taşıyıcıya verilmiş bir ileti
  geri çağrılamaz (D7).

### KAPSAM DIŞI

- **X1.** **Otomatik silme ve saklama süresi.** *Neden:* SS5. Süreyi hukuk belirler; `0032` X3'ün
  devamı. Kurulum listesinde avukat sorusu olarak kalır.
- **X2.** **Bülten aboneliğinin silinmesi.** *Neden:* SS3. Abonelik `Notifications`'ındır; izin
  geçmişi (`ConsentEvent`) bir ispat kaydıdır ve tetikleyiciyle korunur (`0018` D34). Silinip
  silinmeyeceği avukat sorusudur. Kişi bültenden her iletideki bağlantıyla çıkabilir.
- **X3.** **Tek düğmeyle aynı kişinin bütün taleplerini silme.** *Neden:* SS2. Aynı telefonu
  paylaşan iki kişide (aile, iş yeri) başkasının talebi de silinirdi.
- **X4.** **Talep satırını tamamen silme.** *Neden:* L6, C3.
- **X5.** **Geri alma.** *Neden:* R2. Geri alınabilir bir silme, bilgiyi bir yerde saklamak demektir.
- **X6.** **Yedeklerden silme.** *Neden:* yedek sistemin dışında bir dosyadır. Kurulum belgesine
  saklama ve geri yükleme yordamı yazılır (D10).
- **X7.** **E-posta sağlayıcısındaki, ziyaretçinin ve şubenin gelen kutusundaki kopyalar.** *Neden:*
  sistemin erişimi yok. Kurulum belgesine yazılır (D11). Mailpit yalnız geliştirme ortamıdır.
- **X8.** **Silme için parolayı ya da ikinci adım kodunu yeniden isteme.** *Neden:* oturum zaten
  ikinci adımla açılıyor (`0008`). Onay adımı (D13) yanlışlıkla basmayı karşılıyor.
- **X9.** **Panelde silme geçmişi ekranı.** *Neden:* `0032` X6 ile aynı; `Audit` modülü yok. Kayıt
  talebin kendisinde ve günlükte (D5).
- **X10.** **Silmeyi yapan personelin adının panelde görünmesi.** *Neden:* SS4. Kimlik veritabanında
  ve günlükte; ad çözümü `Identity`'ye yeni bir okuma sözleşmesi ister.
- **X11.** **Arama.** *Neden:* `0032` X4. R9'un bağlantıları aramanın yerine geçer ve kişisel
  değeri adres satırına taşımaz.

---

## Context

### Bugünkü durum (kodda doğrulandı, main @ `ee861fe`)

**Leads.**
- `Lead.Anonymize()` (`Lead.cs`) yalnız `Contact = Contact.Erase()` yapar. Dönüş değeri yok,
  kim/ne zaman yok, ikinci çağrıyı reddetmez. Kodda çağıranı yok; üç test çağırıyor
  (`TalepTests.cs:105`, `KaliciligTests.cs:107`, `AydinlatmaMetniBagiTests.cs:84`).
- `ContactDetails.Erase()` dört alanı `null` yapar; `IsErased()` dördü de `null` mı diye bakar.
- `leads.leads` kolonları: `full_name`, `phone` (16), `email`, `message`; istatistiksel alanlar ve
  `idempotency_key` (tekil indeks). Eşzamanlılık belirteci **yok**.
- Satır silmeyi bir deyim düzeyi tetikleyici reddeder; `UPDATE` serbesttir. Testler
  `privacy_notice_status`'u doğrudan `UPDATE` ile yazıyor (`AydinlatmaMetniBagiTests.cs:78, 113,
  156`); iletişim kolonlarını yazan test yok.
- `LeadCaptured` (outbox yükü) kişisel alan **taşımaz**: `EventId`, `OccurredAt`, `LeadId`,
  `BranchId`, `ListingId`, `LeadType`, `SubmittedLocale`.
- `LeadCaptureQuota` bellekte sayar; IP ya da başka bir değer kalıcı yazılmaz.
- E-posta `EmailAddress.Value` olarak, küçük harfe çevrilmeden saklanır.

**Notifications.**
- `notifications.messages` alıcı adresini **ve** ileti gövdesini **saklamaz** (`0009` C5, AC-24).
  Kolonlar: kimlikler, şablon anahtarı, dil, kanal, durum, deneme sayısı, `failure_code` (kararlı
  kod), zamanlar.
- Alıcı ve gövde gönderim anında çözülür (`NotificationDispatcher`). Ziyaretçi karşılığının alıcısı
  `ILeadNotificationQueries.FindAsync`'in `Email`'idir. Anonim talepte `Email` `null` olur ve
  `ResolveRecipient` `null` döner → ileti kalıcı başarısız, kod `notification.no_channel`.
- Galeri bildiriminin şablon değerleri yalnız `modelAdi`, `subeAdi`, `ilanBaglantisi`. Ziyaretçinin
  adı, telefonu ya da e-postası galeri iletisine **girmez**; alıcı şubenin adresidir.
- `OutboundMessage(Recipient, Subject, Body)` konumsal bir kayıttır ve `ToString`'i ezilmemiştir
  (QA 2'nin `0032` notu). `0032` D25'in kapısı yalnız Leads derlemelerini tarar.
- `SmtpNotificationTransport` `SmtpCommandException`'ı ve `ParseException`'ı **istisna nesnesiyle**
  günlüğe yazar. Sağlayıcının `RCPT TO` reddi metni çoğu sunucuda adresi içerir
  (`550 5.1.1 <x@y>: Recipient address rejected`). MailKit bu metni istisnanın `Message`'ına koyar.
  Ölçülmedi; D8 ölçer.
- Outbox'ın `last_error` kolonu (2000) işleyici istisnasının metnini saklar (`OutboxConfigurations.cs`).
  Bugün talep işleyicisi kişisel değer taşıyan bir istisna üretmiyor; D12'nin taraması bunu kapsar.
- Bülten: `newsletter_subscriptions` `email` ve `normalized_email` taşır. `ConsentEvent` adres
  taşımaz ve tetikleyiciyle yalnız eklenir (`0018` D34).

**Modül bağımlılığı.** `Notifications` → `Leads.Contracts` (sorgu). `Leads` → `Notifications` yoktur.
Bülten kaydını Leads'ten silmek bu yönü tersine çevirir ve döngü kurar (SS3).

**Yönetim yüzeyi.** `ManagerPolicy` var (`IdentityModule.cs:204`). `LeadsPolicy` `0032` D2 ile
gelir. `CrossOriginGuard` güvenli olmayan bütün metotlarda `Origin`'e bakar.

**Panel.** `features/identity/ConfirmDialog.tsx` tek ekranda üç eylemde kullanılıyor; doc comment'i
"ikinci bir ekran onay isterse terfi önerilir" diyor. `shared/ui/Dialog.tsx` yerel `<dialog>`
üzerine kurulu, odak döngüsü ve odak dönüşü elle yapılmış (`0016b` D28). Detay ekranı ve D17 rol
düşmesi yolu `0032` D15 / D17 ile gelir.

### Tuzaklar

1. **"Boşaltıldı" ile "hiçbir yerde yok" aynı şey değil.** Bugünkü `Erase` satırı boşaltır; kişisel
   değer başka bir tabloya, günlüğe ya da istisna metnine kopyalanmışsa orada kalır. Ölçü satıra
   değil, veritabanının tamamına ve günlüğe bakmalı (D12).
2. **Maskelemek silmek değildir.** `***1233` ya da `***@ornek.com` hâlâ kişiyle ilişkilendirilebilir.
   Özeti (SHA-256) saklamak da öyle. Tarama bu biçimleri de arar (D12).
3. **Ardışık test eşzamanlılığı görmez** ("tek kullanımlık eşzamanlılığa açık", "paralel test
   bariyer ister"). R5 bariyerli paralel istekle ölçülür.
4. **Tekrarlanan talep isteği.** Ziyaretçinin ağ hatasıyla aynı anahtarla tekrar gönderdiği istek
   (`0005` R17) silinmiş satırı yeniden doldurmamalı. Bugün yeni kayıt üretmiyor; bunu kanıtlayan
   kriter yok (AC-27).
5. **Yeniden okuma.** Panel silmeden sonra detayı yeniden okur; birim testi ara hâli görmez. e2e
   ölçer ("birim testi yeniden okumayı kaçırır").
6. **Yedekten geri yükleme silineni geri getirir** ve silme kaydını da: kayıt aynı veritabanındadır.
   Geri yüklemeden sonra hangi talebin yeniden silineceğini günlük söyler (D5, D10).
7. **Taşıyıcıya verilmiş ileti geri çağrılamaz** (C10). Dağıtıcı adresi okuduktan sonra silme
   gelirse ileti bir kez gidebilir. Bu bilinçli kabul; kriter yalnız silmeden *sonra* başlayan
   gönderimi ölçer.

---

## Verilen kararlar

**D1 — Uç: `POST /api/admin/leads/{id}/anonymize`** (SS1 (a)).
- Politika `AdminSurface.ManagerPolicy`. Satış danışmanı ve İçerik Editörü her kimlikte aynı gövdesiz
  `403`'ü alır (`0032` D5'in kuralı; politika işleyiciden önce çalışır).
- `{id}` rota kısıtı olmadan dize bağlanır. Kılavuz değilse `404 lead.not_found`.
- Gövde **okunmaz**; içerik türü ve uzunluk sınanmaz. Tanınmayan her sorgu parametresi
  `422 lead.unknown_query_parameter` (`0032` D23).
- Yanıtlar; işleyiciye ulaşan yanıtlar `Cache-Control: no-store` taşır. `401` ve `403` (yetki) politika tarafından
  işleyiciden önce verilir ve gövdesizdir (QA 2 notu, AP-08, Proje Yöneticisi onayı):

  | Durum | Kod | Gövde |
  |---|---|---|
  | Silindi | `204` | yok |
  | Talep yok / kılavuz değil | `404` | `lead.not_found` |
  | Zaten silinmiş | `409` | `lead.already_anonymized` |
  | Yönetici değil | `403` | yok |
  | Oturum yok | `401` | yok |
  | Başka köken | `403` | `CrossOriginGuard`'ın gövdesi |

- `LeadProblems.From` `lead.already_anonymized`'ı `409`'a eşler; diğer eşlemeler değişmez.
- `409` "zaten silinmiş" talebin anonimleştirildiğini söyler. Bu bir varlık sızıntısı değildir: yalnız
  Yönetici bu uca ulaşır ve detay ucu bunu zaten gösterir.

*Gerekçe:* `204` + yeniden okuma, panelin gördüğünü tek bir kaynaktan (detay ucu) alır. Yanıt gövdesi
olsaydı detay DTO'sunun ikinci bir biçimi doğardı. `409`, ikinci basışı başarı gibi göstermez ve ikinci
bir kayıt yazmaz (R5).
*Bedel:* panel iki istek atar (silme + detay). Detay okuması bir `lead.detail_viewed` satırı yazar;
gerçek bir görüntülemedir.

**D2 — Alan: `Lead.Anonymize(Guid staffId, DateTimeOffset now) → Result`.**
- Zaten silinmişse (`AnonymizedAt` dolu **ya da** `Contact.IsErased()`) `lead.already_anonymized`
  hatası; hiçbir alan değişmez.
- Değilse: `Contact = Contact.Erase()`, `AnonymizedAt = now`, `AnonymizedByStaffId = staffId`.
- `staffId` `Guid.Empty` olamaz (`ArgumentException`); oturumun `NameIdentifier`'ından gelir
  (`0032` D12 ile aynı kaynak).
- Alan olayı ve entegrasyon olayı **yok** (C2, D7).
- Durum (`Status`) değişmez.

*Gerekçe:* kimin/ne zaman agregatın içinde yazılırsa kayıt silmeden ayrı düşemez. `IsErased()` ile
eski (D3'ten önce elle boşaltılmış) satırlar da "zaten silinmiş" sayılır.
*Bedel:* üç test imza yüzünden değişir (test tablosu).

**D3 — Şema: iki kolon, iki kısıt, bir tetikleyici** (tek migration, `leads` şeması).
- Kolonlar: `anonymized_at timestamptz NULL`, `anonymized_by_staff_id uuid NULL`. Personel kimliği
  modüller arası SOFT referanstır; foreign key yok (Yasak Listesi 2).
- `ck_leads_anonymization_pair`: iki kolon ya birlikte `NULL` ya birlikte dolu.
- `ck_leads_anonymized_contact_empty`: `anonymized_at IS NOT NULL` ise dört iletişim kolonu `NULL`.
- Tetikleyici `trg_leads_contact_guard`, `BEFORE UPDATE`, satır düzeyi:
  - dört iletişim kolonundan biri `NULL` olmayan **ve** eskisinden farklı bir değere yazılırsa reddeder
    (iletişim bilgisi yalnız boşaltılabilir; kimse düzenleyemez ve geri dolduramaz);
  - `OLD.anonymized_at` doluysa `anonymized_at` ve `anonymized_by_staff_id`'nin değişmesini reddeder.
  - Diğer kolonlara dokunmaz (`AydinlatmaMetniBagiTests`'in `UPDATE`'leri geçer).
  - **Ret metni yalnız kararlı bir kod taşır** (B5): `RAISE EXCEPTION 'leads.contact_immutable'`
    (ve `leads.anonymization_immutable`); `NEW` ya da `OLD`'un hiçbir değeri metne, `DETAIL`'e ya da
    `HINT`'e girmez (AC-74). Kısıt ihlallerinde PostgreSQL'in kendi `Failing row contains` ayrıntısı
    sunucu günlüğüne düşebilir; bu D11'dedir.
- Var olan satırlar: iki kolon `NULL`. Bugün anonim satır yok (çağıran yok); `0032` testlerinin
  elle boşalttığı satırlar kısıtlara uyar.

*Sınır (QA 2 notu, AP-08, Proje Yöneticisi onayı):* anonimleştirme güvencesi DML'e karşıdır. Uygulama rolü tablo
sahibi olduğundan DDL ile (`DISABLE TRIGGER`, `session_replication_role`) aşılabilir; ayrı migration rolü barındırma
kararıyla gelir.
*Gerekçe:* "geri alınamaz" kod yoluna değil veritabanına dayanır (`0018` D23 / AC-84'ün deseni). İlerde
yazılan bir düzeltme betiği ya da yanlış bir `UPDATE` silinmiş bilgiyi yeniden yazamaz.
*Bedel:* ilerde "iletişim bilgisini düzelt" özelliği gelirse tetikleyici bilerek değişir. Bir migration.
Ölçü yeri ve geri dönüş planı D22'de.

**D4 — Eşzamanlılık: `AnonymizedAt` eşzamanlılık belirteci** (Tuzak 3).
- EF yapılandırmasında `AnonymizedAt` `IsConcurrencyToken()`. Güncelleme
  `WHERE id = @id AND anonymized_at IS NULL` olur.
- İki istek aynı anda okursa ikincinin `SaveChanges`'ı `DbUpdateConcurrencyException` alır → `409
  lead.already_anonymized`. Günlük satırı (D5) yalnız kaydı başarıyla yazan istekte.
- `FOR UPDATE` yok (`0007` AC-9). `ExecuteUpdate` yok (C1).
- **Ölçü** (B2): AC-12'nin bariyeri okuma ile `SaveChanges` arasındadır. Pozitif kontrol: eşzamanlılık
  dalının (`DbUpdateConcurrencyException` → `409`) gerçekten koştuğu bir sayaçla ya da kayıtla ölçülür
  (AC-70). Negatif kanıt: `IsConcurrencyToken` kaldırılınca iki `204` ve iki `lead.anonymized` satırı
  görülür (AC-71).

*Gerekçe:* `0018` AC-33'ün kanıtlanmış deseni; şema belirteç için yeni kolon istemiyor, D3'ün kolonu
yeter.
*Bedel:* yok.

**D5 — Silme kaydı: talebin kendisinde ve günlükte.**
- Kalıcı kayıt D3'ün iki kolonudur. Silinen değeri taşımaz (R4).
- `204`'ten hemen önce, `SaveChanges` başarılı olduktan sonra bir günlük satırı:
  - seviye `Information`, olay adı `lead.anonymized`;
  - yapılandırılmış alanlar yalnız `LeadId` ve `StaffId`.
- `404`, `409`, `403`, `401`, `422` ve eşzamanlılık hatası satır yazmaz.

*Gerekçe:* veritabanı kaydı ispattır ve panelde gösterilir (SS4). Günlük satırı, yedekten geri
yüklemede hangi taleplerin yeniden silineceğini söyleyen tek kaynaktır (Tuzak 6, D10).
*Bedel:* günlüğün saklama süresi barındırmaya bağlı; kurulum listesine yazılır.

**D6 — Detay DTO'su ve aynı iletişimle bırakılmış talepler** (SS2 (a), SS4 (a), şart (a)).
- `LeadAdminDetailDto`'ya (`0032` D5) iki alan eklenir:
  - `anonymizedAt`: ISO tarih ya da `null`;
  - `relatedLeads`: `[{ id, type, capturedAt, vehicleModelName }]`, `capturedAt` azalan,
    eşitlikte `id` azalan, en çok 20. **Ad dâhil** kişisel alan yok.
- **Eşleşme sunucuda, talebin kimliğiyle** (D21): istemci yalnız detay ucunu çağırır; e-posta ve
  telefon ne istek adresine, ne gövdeye, ne yanıta girer.
- `relatedLeads` tanımı: başka bir talep, kaynak talebin `lower(email)`'i ile aynı `lower(email)`'e
  **ya da** aynı `phone`'a sahip. `NULL` değer hiçbir şeyle eşleşmez (e-postasız iki talep e-postadan
  eşleşmez). Ad karşılaştırılmaz.
- **Silinmiş talep kaynak olamaz** (şart (a)): kaynak `0032` D4'e göre anonimse liste boştur ve eşleşme
  komutu çalışmaz.
- **Silinmiş talep hedef de olamaz:** dört kolonu `NULL` olduğu için tanım gereği eşleşmez. Öğede
  `isAnonymized` alanı **yoktur** (Proje Yöneticisi kararı, 2026-11-30): her zaman `false` olacak bir alan
  ölü sözleşmedir ve ilerde ona güvenilip yanlış bir şey kurulabilirdi. Sonuç: yönetici ilgili bir talebi
  sildikten sonra kaynak talebe döndüğünde o talep listeden **düşer**. Liste "henüz silinmemiş diğer
  talepler"dir.
- Detay ucunun komut sınırı `0032`'deki değerine **+1** (D21'in tek komutu). İndeks yok (`0032` D4
  gerekçesi).
- Liste ucu ve Pano kutusu (`0032` D4, D24) değişmez.

*Gerekçe:* KVKK isteği kişi başınadır; yönetici aynı kişinin diğer taleplerini arama olmadan bulmalı
(X11). Bağlantı, silmeyi her talep için bilinçli tutar (X3).
*Bedel:* detay DTO'sunu tam alanlarıyla kilitleyen `0032` testi bilerek değişir (test tablosu). Aynı
telefonu paylaşan iki kişi birbirinin talebini bağlantı olarak görür; ikisi de zaten yöneticinin
okuyabildiği taleplerdir. Silinen ilgili talep listeden düştüğü için "kaç tanesini sildim" listeden
okunmaz; her talebin kendi detayı söyler.

**D7 — Notifications'ta veri değişikliği yok; davranış ölçülür.**
- Bekleyen ziyaretçi karşılığı silmeden sonra işlenirse alıcı `null` olur → `Failed`,
  `notification.no_channel`, taşıyıcı çağrılmaz. Kod değişmez; davranış kriterle kilitlenir (AC-25).
- Bekleyen galeri bildirimi gider; içeriğinde silinen değer yoktur (AC-26).
- `messages` adres ve gövde saklamadığı için temizlenecek bir şey yoktur; D12'nin taraması bunu
  ölçer. Silme için entegrasyon olayı **yok**.

*Gerekçe:* `0009` C5 kararı bu gün için alınmıştı: adres kaynaktan okunur, kaynak boşalınca ileti
kendiliğinden düşer. Olay eklemek outbox'a yeni bir kalıcı satır ve ikinci bir yol getirirdi.
*Bedel:* düşen ziyaretçi iletisinin kodu "kanal yok"tur, "silindi" değil. Galeri için ikisi aynı sonuç.

**D8 — SMTP taşıyıcısı istisna nesnesini günlüğe vermez.**
- `SmtpCommandException` ve `ParseException` dallarında günlüğe istisna nesnesi verilmez. Yalnız
  kararlı alanlar: istisna türü adı, `StatusCode`, `ErrorCode`, `TokenIndex`.
- Diğer dallar (kimlik doğrulama, ağ, TLS) bugünkü gibi kalır; metinleri sunucu adını taşır, alıcıyı
  taşımaz. D12'nin günlük taraması bunu da kapsar.
- Ölçü: sahte bir SMTP sunucusu `RCPT TO`'yu metninde adres geçen bir `550` ile reddeder; yakalanan
  günlükte adres yoktur. **Pozitif kontrol:** aynı sahte sunucu düzeltmeden önce adresi günlüğe
  düşürür (bugünkü davranış ölçülür ve PR'a yazılır).

*Gerekçe:* günlük silinemez; silinemeyen yere kişisel değer yazılmamalı. Sorun bugün de var ama
anonimleştirmenin vaadi ("hiçbir yerde kalmaz") onu bu kartın konusu yapıyor.
*Bedel:* reddin sunucu metni günlükte görünmez; hata ayıklamada kod ve durum yeter.

**D9 — Kayıt `ToString` kuralı Notifications'a genişler** (`0032` D25, QA 2 notu).
- `0032` D25'in yansıma kapısı `Notifications` ve `Notifications.Contracts` derlemelerini de tarar.
  Kural aynı: `ToString`'i bir dize basacak her kayıt `"<TürAdı> [gizli]"` döner.
- Kapının yöntemi `0032`'nin plan turundaki P2'dir (D24): kayıt türü derleyicinin ürettiği özel
  `PrintMembers(StringBuilder)`'dan tanınır (`record struct` dâhil), nesne
  `RuntimeHelpers.GetUninitializedObject` ile kurulur, bütün örnek alanlarına işaret yazılır.
  Sabotaj kaynakları gerçek Notifications dosyalarına geçici yazılır; `git diff` ile doğrulanır.
- `OutboundMessage` bu kuralla ezilir. Kapının bulduğu diğer kayıtlar da (ör. `SendResult`) aynı
  kurala girer; ad ya da tipe göre ayrım yapılmaz (`0032` D25 gerekçesi).
- Pozitif kontrol: kapı Notifications'ta en az bir kayıt bulur ve sayıyı raporlar; `OutboundMessage`'ın
  ezmesi kaldırılınca kırmızı verir.
- Alıcı adresine yalnız `Recipient` özelliğiyle erişilir. Depo taraması `0032` D25 / AC-116'nın
  yöntemiyle **ezilen her Notifications kaydı için** yinelenir (B7): her türün adıyla `$"{x}"`,
  `string.Concat`, `+` birleştirmesi, `ToString()`, `string.Format`, günlük şablonu argümanı ve sözlük
  anahtarı aranır; sonuç PR'da tablodur.
- Ezme bir kaydın metne çevrildiği yeri bozarsa (ör. alıcı `ToString` ile okunuyorsa) bunu ancak gerçek
  teslim gösterir: `0032` AC-113 / AC-114'ün Mailpit ölçüsü bu kartta yeniden koşar (AC-79).

*Gerekçe:* QA 2'nin bulgusu: bir `{Message}` günlük çağrısı alıcıyı ve gövdeyi basardı.
*Bedel:* Notifications'ın kayıtları hata ayıklamada içeriğini göstermez.

**D10 — Yedek.** `docs/deploy.md` § 6'ya:
- yedek, silinen bilgiyi yedeğin saklama süresi boyunca taşır; yedek saklama süresi avukat sorusudur
  (§ 5 "Talepler — KVKK");
- **geri yükleme yordamı:** yedekten geri dönüldüyse, yedek anından sonraki `lead.anonymized` günlük
  satırlarının `LeadId`'leri panelde yeniden silinir. Günlük satırı bu yüzden tutulur (D5);
- geri yükleme denemesinde (§ 6 "en az bir kez denenmiş") bu adım da denenir.
- Günlükler için D23.
- **Diskteki eski sürümler** (B5): `UPDATE` PostgreSQL'de eski satır sürümünü hemen silmez; `VACUUM`
  çalışana kadar veri dosyasında, ayrıca WAL'de ve varsa WAL arşivinde (yedek zinciri) durur. Uygulama
  `VACUUM` çalıştırmaz. Operatör notu: silme talebinden sonra `VACUUM leads.leads` elle çalıştırılabilir;
  WAL arşivinin saklama süresi yedek saklama süresiyle aynı avukat sorusudur (AC-75).

*Gerekçe:* Tuzak 6.
*Bedel:* elle yapılan bir yordam. Otomatikleştirmek ayrı bir silme günlüğü deposu ister.

**D11 — Sistem dışındaki kopyalar.** `docs/deploy.md` § 5 "Talepler — KVKK" maddesine:
- SMTP sağlayıcısının gönderim günlüğü ve gönderilmiş kopyaları alıcı adresini taşır; sağlayıcının
  saklama ayarı kısa tutulur ve silme talebinde sağlayıcıya ayrıca başvurulur;
- ziyaretçinin ve şubenin gelen kutusu sistemin dışındadır. Galeri iletisi ziyaretçinin bilgisini
  taşımaz (`0009`), ziyaretçi iletisi yalnız ziyaretçinin kendisine gider;
- ters vekilin erişim günlüğünde silme ucu yalnız talep kimliği taşır;
- Mailpit yalnız geliştirme ve CI ortamıdır; canlıda yoktur.
- **PostgreSQL sunucu günlüğü** (B5): kısıt ihlallerinde sunucu `DETAIL: Failing row contains (…)`
  satırını yazar ve bu satır kolon değerlerini taşır. Sunucu günlüğünün saklama süresi kısa tutulur;
  `log_min_error_statement` ayarı operatöre not olarak yazılır (AC-75).

*Bedel:* yok.

**D12 — Çalışma anında "hiçbir yerde kalmaz" kapısı** (R8; 0030–0032 dersi: yapısal kural, olağan
biçimler).
- Bir Host testi gerçek akışı yürür:
  1. işaretli değerlerle talep bırakır (`POST /api/leads`): ad, E.164 telefon, e-posta, çok satırlı
     mesaj. **Dördü de koşuya özgüdür** (B8): telefonun son yedi hanesi, e-postanın yerel kısmı ve
     **alan adı** koşudan türetilir (`<koşu>.isaret.example`). Maske parçası rastgele değil, işaretli bir
     desendir: telefonun son yedi hanesi ve e-postanın yerel kısmı kendi başına da koşuya özgü bir
     işaret taşır; böylece maskeli biçim başka testin verisiyle karışmaz. İşaretler **yalnız ASCII**'dir
     (B4); ş'li ad A28'in ayrı satırıdır;
  2. outbox dağıtımını ve bildirim kuyruğunu bitene kadar işletir (sahte taşıyıcı);
  3. Yönetici olarak siler (`POST …/anonymize`).
- **Veritabanı taraması:** `information_schema.columns`'tan **bütün şemaların** (`pg_catalog` ve
  `information_schema` hariç) metin benzeri kolonları okunur. **Kolon seçimi tür adından değil temel
  türden yapılır** (B4): `pg_attribute` + `format_type` ya da `information_schema.columns.udt_name`
  ile; `citext`, `ARRAY` (`_text`, `_varchar`), alan türleri (`DOMAIN`, temel türüne çözülür), `json`,
  `jsonb` ve `bytea` dâhil. `data_type` sütunu `USER-DEFINED` / `ARRAY` döndürdüğü için tek başına
  yetmez. Tablo listesi elle yazılmaz. Her kolonda şunlar aranır:
  - dört işaretin tamamı;
  - telefonun son 7 hanesi, e-postanın yerel kısmı ve alan adı (maskeleme, Tuzak 2);
  - e-postanın (küçük harf) ve telefonun SHA-256 onaltılık özeti;
  - metin kolonlarında aynı değerlerin **JSON-kaçışlı** (`\u0040`, `\"`) ve **URL-kodlu** (`%40`,
    `%2B`) hâlleri.
  `bytea` kolonları hem `encode(…, 'hex')` hem `encode(…, 'escape')` ile taranır; özet ham 32 bayt
  olarak da aranır (A27). Sonuç **0 eşleşme**.
- **Kapsam dışı:** `tsvector` ve `xml` kolonları taranmaz; bugün şemada yoktur. Biri eklenirse kapı
  bunu raporlar (taranmayan metin benzeri tür sayısı 0 olmalı).
- **QA 2 BULGU-1 genişlemesi (Proje Yöneticisi kararı, AP-08):**
  - Metin kolonlarında telefon yalnız rakamlara indirgenmiş değerde de aranır (gruplanmış ve ulusal biçim). Son 10 hane
    aranır, 7 değil: bir değerin bütün rakamları birleşince rastgele 7 haneli eşleşme veritabanı ölçeğinde olasıdır.
  - Bileşik türler `::text` ile taranır.
  - Dize taşıyamayan türler (bool, küçük tam sayılar, kayan nokta, uuid, tarih/saat) dışındaki her tür "taranmayan" diye
    sayılır (oid/büyük nesne, aralık, hstore, enum…). Gerçek şemada bu sayı 0'dır.
  - Türetilmiş belirteçler: küçük harfli e-postanın SHA-256'sının Base64'ü; MD5 (Gravatar); telefon rakamlarının
    SHA-256'sı (`+` ile ve `+` olmadan); daha büyük bir metnin içinde Base64'lenmiş değer için üç bayt hizasında
    Base64 belirteci.
  - QA 2 yeniden denetim (n2, n3, n5): büyük harfli e-postanın Base64'ü; küçük harfli e-postanın SHA-1'i; e-postanın
    UTF-8 baytlarının onaltılık metni.
  - **Belirteç listesi sayımlıdır; listede olmayan türetme biçimi bilinçli sınırdır.**
- **Bilinen sınır (AP-08):** sıkıştırılmış (`gzip`) `bytea` içeriği ve büyük nesne (`pg_largeobject`) içeriği
  taranmaz. Büyük nesneye işaret eden `oid` kolonu "taranmayan tür" olarak raporlanır; sıkıştırılmış içerik bulunmaz
  (QA 2 P8).
- **Günlük taraması** (iki pencere, şart (c)):
  - **Akışın tamamı** (talep bırakmadan silmeye): `0032` D11'in yakalayıcısı aynı seviye tanımıyla
    açıktır ve aynı işaret kümesi aranır. Sonuç 0. Bu, `0032` D11'in güvencesinin silme akışına
    uzatılmasıdır: silmeden **önce** yazılmış satır silinemez, bu yüzden hiç kişisel değer taşımamalıdır.
  - **Silmeden sonraki akış**, ayrı yakalanır ve ayrı raporlanır: detay okuması, liste okuması, Pano'nun
    son talepler okuması, bekleyen ziyaretçi iletisinin işlenmesi (D7), aynı anahtarla tekrarlanan talep
    isteği (AC-27) ve ikinci silme denemesi (`409`). Sonuç 0.
  - **Katmanlar** `0032`'nin AP-08 notuna göre (D24): kişisel işaretler mesajda, şablon argümanlarında,
    olay adında, kapsamlarda ve istisna zincirinde aranır. Talep kimliği işareti için ASP.NET Core'un
    istek kapsamındaki `RequestPath` hariç tutulur (yol yalnız kimlik taşır, C5).
- **Yanıt taraması:** silme ucunun ve silmeden sonraki detay okumasının yanıt gövdeleri ve başlıkları
  işaret taşımaz.
- **Pozitif kontrol** (silmeden önce, aynı koşuda): tarama `leads.leads`'te tam dört kolonda eşleşme
  bulur; taranan tablo sayısını ve şema sayısını raporlar (en az `leads`, `notifications`,
  `identity`). Günlük yakalayıcısı `lead.anonymized` satırını ve en az bir EF komut kaydını görür.
  Pozitif kontrol düşerse test kırmızıdır; boşta yeşil kalmaz.
- Ortak veritabanında işaretler koşuya özgü olduğu için başka testlerin satırları sonucu etkilemez.
- **Sabotaj kataloğu** (en az 20; DEV 15–20 olağan biçim ekler, QA 2 ayrıca dener; geçici dosya,
  commit'lenmez, `git diff` ile uygulandığı doğrulanır):

  | # | Biçim |
  |---|---|
  | A1 | `Erase` mesajı bırakır |
  | A2 | `Erase` telefonu bırakır |
  | A3 | `LeadCaptured`'a `Email` eklenir (outbox `jsonb`) |
  | A4 | yeni `LeadAnonymized` olayı eski e-postayı taşır |
  | A5 | `messages`'a `recipient` kolonu; kuyruğa girerken doldurulur |
  | A6 | `failure_code` alıcı adresini taşır |
  | A7 | bildirim işleyicisi e-postalı bir istisna fırlatır; outbox `last_error`'a yazılır |
  | A8 | silme, eski adı yeni bir `lead_erasures` tablosuna yazar ("kim silindi") |
  | A9 | silme, eski iletişim bilgisini `jsonb` anlık görüntü olarak saklar |
  | A10 | telefon maskelenir: `***` + son 4 hane |
  | A11 | e-posta maskelenir: `***@` + alan adı |
  | A12 | e-postanın SHA-256 özeti "tekrar talep bırakmasın" diye saklanır |
  | A13 | e-posta `text[]` dizisi kolonunda saklanır |
  | A14 | e-posta `bytea` kolonunda UTF-8 saklanır |
  | A15 | başka modülün şemasında yeni tablo (`notifications.lead_contacts`) |
  | A16 | işlenmiş ileti gövdesi yeni bir kolona yazılır |
  | A17 | silmeden önce `logger.LogInformation("{Contact}", …)` ile eski bilgi günlüğe |
  | A18 | `BeginScope` ile e-posta silme işleyicisinde |
  | A19 | `409` yolunun istisna metni adı taşır ve günlüğe düşer |
  | A20 | `204` yerine eski iletişim bilgisini yankılayan `200` gövdesi |
  | A21 | aynı anahtarla tekrarlanan talep isteği silinmiş satırı yeniden doldurur |
  | A22 | D8'in düzeltmesi geri alınır; sahte SMTP reddi adresi günlüğe düşürür |
  | A23 | `OutboundMessage`'ın ezmesi kaldırılır ve dağıtıcı `{Message}` ile günlüğe yazar |
  | A24 | `EnableSensitiveDataLogging()` `LeadsDbContext`'te |
  | A25–A26 | D21'de |
  | A27 | A12'nin `bytea` hâli: e-postanın SHA-256 özeti ham 32 bayt olarak saklanır |
  | A28 | A7'nin ş'li adla hâli: işleyici istisnası ASCII olmayan adı (`Şule Işık`) taşır; `last_error`'a yazılır |

  Kırmızı vermeyen her satır bulgudur: ölçü genişletilir, satır silinmez. A21 ve A22 için akışa ilgili
  adım (tekrar isteği, reddeden sahte SMTP) eklenir.

*Gerekçe:* R8 bir yer listesiyle ölçülseydi listeye girmeyen yeni tablo kapıdan geçerdi (0030 dersi).
Şemayı çalışma anında okumak yeni tabloyu kendiliğinden kapsar.
*Bedel:* Host testi yavaştır (tam akış + bütün şemalar). Dış kopyalar (yedek, sağlayıcı) ölçülmez;
D10, D11.

**D13 — Panel: düğme ve onay görünümü** (`features/leads/admin/LeadDetailPage`, `0032` D15).
- **Düğme** "Kişisel bilgileri sil": yalnız Yönetici rolünde ve yalnız silinmemiş talepte görünür.
  Satış danışmanı görmez (rol `0032` D17'nin oturum kaynağından okunur).
- **Onay görünümü** `shared/ui/Dialog.tsx` ile, doğrudan dosyadan içe aktarılır (barrel değil;
  "barrel girişe çeker"). `identity/ConfirmDialog` terfi ettirilmez; `Dialog` zaten ortak.
  - Başlık: "Kişisel bilgiler silinsin mi?"
  - Metin: silinecekler (ad, telefon, e-posta, mesaj), kalacaklar (araç, şube, tarih) ve "Bu işlem
    geri alınamaz."
  - Talebin tarihi ve araç adı görünümde basılır; ad basılmaz.
  - Düğmeler: "Vazgeç" (ilk odak) ve "Kişisel bilgileri sil" (tehlike biçimi). Esc = Vazgeç.
- **Gönderim sırasında:** iki düğme de pasif, onay düğmesi "Siliniyor…". Çift tıklama tek istek.
- **Sonuçlar:**
  - `204` → görünüm kapanır, detay yeniden okunur, `0032` D15'in anonim notu ve "30.11.2026'da
    silindi" (yerel tarih biçimi) görünür, düğme kaybolur. Odak sayfa başlığına gider;
  - `409` → görünüm kapanır, detay yeniden okunur, bilgi notu "Bu talebin bilgileri zaten silinmiş";
  - `404` → `0032` D15'in "Talep bulunamadı" hâli;
  - silme ucunun `403`'ü (B6) → görünüm **kapanmaz**, istek yinelenmez; detay ve `me` yeniden okunur.
    Rol düşmüşse düğme kaybolur ve bilgi notu "Bu işlem için yetkiniz yok" görünür; detay okuması
    `200` döndüğü sürece ekran kalır. `admin-no-access` yalnız **detay okuması** `403` alınca gösterilir
    (`0032` D17);
  - `CrossOriginGuard`'ın `403 identity.no_session`'ı `0031` AC-75 kuralına uyar: gezinme yapılmaz,
    `location.assign` çağrılmaz; görünüm açık kalır ve "Silinemedi. Yeniden deneyin." basılır;
  - `401` → `0032` D17'nin oturum düştü yolu;
  - ağ hatası ya da `5xx` → görünüm açık kalır, "Silinemedi. Yeniden deneyin."; düğmeler etkin.
- **Aynı iletişimle bırakılmış talepler** (D6): detayda "Aynı e-posta ya da telefonla bırakılmış
  diğer talepler" başlıklı liste; her satır tarih, tip ve araç adıyla detay bağlantısıdır; ad yok.
  Silinen ilgili talep listeden düşer (D6).
  Liste boşsa bölüm yok.
- RTL'de düğme sırası aynalanır; 320 px'te görünüm yatay kaydırma üretmez.

*Gerekçe:* SS4 (a). Ad onay görünümünde basılmaz: ekran paylaşımında ve ekran görüntüsünde fazladan
bir kopya üretmesin.
*Bedel:* yok.

**D14 — Çeviri.** Yeni anahtarlar TR/AR/EN: düğme, görünüm başlığı ve metni, iki düğme, "Siliniyor…",
"silindi" tarihi, "zaten silinmiş", "Silinemedi", ilgili talepler başlığı. Eksik anahtar kontrolü yeşil.

**D15 — Belgeler.**
- `docs/deploy.md` § 5 "Talepler — KVKK" (`0032` D19 ile gelir): "panelde anonimleştirme yok"
  cümlesi kaldırılır; yerine nasıl yapıldığı (Yönetici, talep sayfası), D11'in dış kopyaları, avukat
  soruları (talep saklama süresi, yedek saklama süresi, bülten kaydının silinmesi, `lead.anonymized`
  satırlarının saklama süresi).
- `docs/deploy.md` § 6: D10.
- `docs/architecture.md` § 7 Karar Defteri'ne satır: "Talep anonimleştirme | `0033` | agregat yolu,
  satırda kim/ne zaman, tetikleyiciyle yalnız boşaltma; olay yok, Notifications kaynaktan okur".
- `docs/domain.md` L6'ya bir cümle: "Anonimleştirme yalnız Yönetici tarafından yapılır, kimin ve ne
  zaman yaptığı kayıtta kalır, geri alınamaz." Yeni terim yok.

**D16 — Test verisi.**
- e2e talebi `POST /api/leads` ile bırakır (`0032` D21), Yönetici olarak siler. Ziyaretçi iletisini
  Mailpit'ten okur: silmeden önce bırakılan talebin iletisi bir kez gelmiştir; silinen ve iletisi
  henüz işlenmemiş talep için Mailpit'e yeni ileti gelmez (D7). Mailpit ölçüsü sayı farkıyla yapılır.
- Bekleyen ileti Host testinde kurulur: kuyruk işletilmeden silinir, sonra kuyruk işletilir.
- Eşzamanlılık bariyerli iki paralel istekle (AC-12).

**D17 — `0032` D11 kataloğuyla ilişki.** `0032` D11'in S1–S20'si silme ucu için de geçerlidir; D12 o
kataloğu tekrar etmez, silme akışına özgü biçimleri ekler.

**D18 — İlk paket.** Vitrinin ilk paketi main'e göre **±0 B** (C9). Panel tembel paketinin farkı PR'a
yazılır.

**D19 — Hata kodları.** Yeni kod `lead.already_anonymized` (`409`, alan yok). `lead.not_found` ve
`lead.unknown_query_parameter` `0032` D10'dan.

**D20 — Rol kaynağı.** Uç `ManagerPolicy` ile korunur; düğmenin görünürlüğü istemcide aynı rol
kodundan türetilir. İstemci yanılırsa sunucu `403` döner ve D13'ün `403` yolu çalışır. Görünürlük
bir güvenlik sınırı değildir.

**D21 — Eşleşme komutu: tek SQL, kendi kendine birleştirme** (şart (a)).
- Komut kaynak talebi kimliğiyle bulur ve diğer talepleri **veritabanının içinde** karşılaştırır
  (kaynak satırla birleştirme). E-posta ve telefon uygulama belleğine okunmaz, parametre olarak geri
  gönderilmez. Tek parametre kaynak kimliğidir (AC-57).
- Kaynağın anonimliği `0032` D4 ile zaten okunan detay satırından bilinir; anonimse komut çalışmaz
  (AC-23).
- Projeksiyon yalnız D6'nın dört alanıdır; kişisel kolonlar yalnız koşulda ve `IS (NOT) NULL` biçiminde
  geçer (AC-24, `0032` AC-16'nın AP-08 kuralı).
- Sabotaj kataloğuna (D12) iki satır eklenir:

  | # | Biçim |
  |---|---|
  | A25 | e-posta önce belleğe okunur, eşleşme komutuna parametre olarak verilir |
  | A26 | ilgili taleplerin e-postası yanıta eklenir, eşleşme istemcide yapılır |

*Gerekçe:* kazanç dardır: eşleşme komutunun parametresi yalnız kimliktir, bu yüzden değer ne komut
parametresi olarak günlüğe (A24'ün yolu) ne de istemciye çıkar. Değer veritabanı sunucusunun içinde
yine işlenir; sunucu günlüğü D11'dedir.
*Bedel:* yok.

**D22 — Migration'ın ölçü yeri ve geri dönüş planı** (şart (b)).
- **Ölçü yeri:** Leads'in entegrasyon testlerinde ayrı bir veritabanı main'in migration'larıyla kurulur
  (yeni migration'dan bir önceki hedefe kadar), satırlar yazılır, sonra yeni migration uygulanır
  (`0030` AC-65 deseni). Sıfırdan kurulan veritabanı yetmez: orada eski satır yoktur.
- **Ham `UPDATE`:** tetikleyici ölçüsü EF bağlamından değil, Npgsql'in doğrudan bağlantısından yapılır
  (AC-63). EF'in değişiklik izleyicisi olmayan bir yazıcı da durdurulmalı.
- **`Down`:** tetikleyiciyi ve işlevini, iki kısıtı, iki kolonu kaldırır. Silinen iletişim bilgisi geri
  gelmez; yalnız "kim, ne zaman" kaybolur.
- **Geri dönüş planı** (`docs/deploy.md` § 6'nın yanına, AC-65): sürüm geri alınacaksa önce
  `COPY (SELECT id, anonymized_at, anonymized_by_staff_id FROM leads.leads WHERE anonymized_at IS NOT
  NULL) TO …` ile silme kayıtları dışa aktarılır, sonra `Down`. Yeniden ileri alındığında kayıtlar
  `UPDATE` ile geri yazılır (tetikleyici bu yazıma izin verir: `OLD.anonymized_at` `NULL`'dır).
- Uygulama sürümü geri alınıp migration bırakılırsa (yalnız kod geri) eski kod iki kolonu okumaz;
  tetikleyici ve kısıtlar eski kodun hiçbir yazımını reddetmez (eski kod iletişim kolonuna yalnız
  `INSERT`'te yazar). Bu yol ölçülmez, gerekçesi yazılır.

*Gerekçe:* `0030` CLARIFY B8: sıfırdan kurulumda veriyi `HasData` ya da boş tablo gizler.
*Bedel:* Leads testlerine bir veritabanı kurulumu daha.

**D23 — Günlükler** (şart (c)).
- Silmeden **önce** yazılmış günlük satırları silinemez: günlük barındırmanın dosyası ya da
  toplayıcısıdır, uygulamanın yazabildiği bir yer değildir.
- Bu yüzden güvence yazım anındadır: `0032` D11'den beri talep yüzeyleri günlüğe kişisel değer
  yazmaz; bu kart aynı güvenceyi silme akışına ve SMTP taşıyıcısına (D8) uzatır.
- `docs/deploy.md` § 5'e "günlük saklama süresi" notu (AC-66). `lead.detail_viewed` ve
  `lead.anonymized` satırlarının saklama süresi aynı avukat sorusunun parçasıdır.
- D12'nin günlük ölçüsü iki penceredir; silmeden sonraki pencere ayrı raporlanır (AC-67).

*Bedel:* yok.

**D24 — `0032`'den devralınan AP-08 notları** (şart (d); #159 @ `48b7131`'deki `0032` metni).
- **`0032` AC-16'nın kuralı:** kişisel kolon değer olarak seçilmez. Liste ucu için kolon adı yalnız
  `IS NULL` / `IS NOT NULL` biçiminde geçebilir. Bu kartın eşleşme komutu koşulda eşitliğe de muhtaçtır;
  bu yüzden kural AC-24'te "hiçbir `SELECT` listesinde geçmez, koşulda eşitlik ve `IS (NOT) NULL`
  serbest" diye yazıldı ve dize aramasıyla değil yapısal ölçüyle kilitlendi (B9). `0032` AC-16'nın kendi
  ölçüsüne bu kart dokunmaz.
- **`0032` D11'in iki katmanı:** kişisel işaretler kapsamlar dâhil her yerde; kimlik işareti için
  `RequestPath` kapsamı hariç (D12, AC-69).
- **`0032` D25'in genişlemesi:** kayıt türü `PrintMembers(StringBuilder)` ile tanınır (P2), çünkü
  `EqualityContract` `record struct`'ta yoktur. D9 bu yöntemi Notifications'a uygular; kod paylaşılır
  (AC-68). `0032` P1'in listesindeki `LeadCaptured` zaten ezme alır.
- **Bağımlılık:** #159 merge olmadan uygulama başlamaz. Merge'den sonra bu D'lerin dayandığı `0032`
  metni main'de yeniden okunur; fark varsa AP-08 ile Proje Yöneticisine gider.

*Bedel:* yok.

---

## Sahibe sorular

**SS1 — Kişisel bilgileri kim silebilsin?**
- **(a) Öneri:** yalnız Yönetici. Silme geri alınamaz; yetkiyi dar tutmak yanlışlıkla ya da kötü
  niyetle silmeyi zorlaştırır. Satış danışmanı müşterinin isteğini yöneticiye iletir.
- (b) Yönetici ve bütün satış danışmanları. Daha hızlı yanıt, ama talebi okuyabilen herkes silebilir.

**SS2 — Aynı müşterinin birden çok talebi varsa?**
- **(a) Öneri:** her talep ayrı silinir. Talep sayfasında "aynı e-posta ya da telefonla bırakılmış
  diğer talepler" listelenir; yönetici her birine gidip siler. Hiçbiri gözden kaçmaz, ama aynı
  telefonu kullanan başka birinin (aile, iş yeri) talebi yanlışlıkla silinmez.
- (b) Tek düğme hepsini birden silsin. Daha hızlı, ama aynı telefonu paylaşan başka kişinin talebi de
  silinir.
- (c) Yalnız açılan talep silinsin, diğerleri gösterilmesin. En az iş, ama diğer talepler gözden
  kaçabilir.

**SS3 — Müşteri bültene de aboneyse abonelik kaydı da silinsin mi?**
- **(a) Öneri:** bu kartta hayır. Müşteri bültenden her e-postadaki bağlantıyla çıkabilir; çıkınca
  bülten gitmez. Abonelik kaydının (izin verdiği ve çıktığı tarihler) tamamen silinip silinmeyeceği
  avukata sorulacaklar listesine girer, çünkü bu kayıt "izin aldık" ispatıdır.
- (b) Evet, aynı anda silinsin. Sistemin iki bölümü arasında yeni bir bağ gerekir; kart büyür ve
  izin ispatı da kaybolur.

**SS4 — Silinmiş talepte ne görünsün?**
- **(a) Öneri:** "Bu talebin kişisel bilgileri silindi" ve silme tarihi. Kimin sildiği sistemde
  kayıtlı, ama panelde görünmez.
- (b) Tarih ve silen personelin adı da görünsün. Personel adını çözmek ek iş.
- (c) Yalnız "silindi" yazsın, tarih de görünmesin.

**SS5 — Talepler belli bir süre sonra kendiliğinden silinsin mi?**
- **(a) Öneri:** bu kartta hayır. Süreyi avukatınız belirler; soru kurulum listesinde kalır. Süre
  belli olunca ayrı bir kartla gelir.
- (b) Şimdi sabit bir süre (ör. iki yıl) sonra kendiliğinden silinsin. Süre hukuken yanlışsa ya
  erken siler ya geç.

---

## Bilerek değişecek eski testler

| Test | Bugün ne diyor | Ne olacak | e2e / eş kanıt |
|---|---|---|---|
| `tests/Leads.Tests/Domain/TalepTests.cs:105` | `talep.Anonymize()` | `Anonymize(staffId, now)`; dönüşün başarılı olduğu da ölçülür | AC-1, AC-2 |
| `tests/Leads.Tests/Integration/KaliciligTests.cs:107` | `izlenen.Anonymize()` kalıcı olur | yeni imza; `anonymized_at` ve `anonymized_by_staff_id` de okunur | AC-6 |
| `tests/Leads.Tests/Integration/AydinlatmaMetniBagiTests.cs:84` | anonimleştirmede L8 korunur | yeni imza; iddia değişmez | AC-3 |
| `AydinlatmaMetniBagiTests.cs:78, 113, 156` | `privacy_notice_*` doğrudan `UPDATE` | **değişmez**; tetikleyici bu kolonlara dokunmaz | AC-9 |
| `tests/Host.Tests/TalepPaneliZinciriTests.cs:205` (`0032/AC-21, AC-25, AC-29, AC-28`) | detay D5'in alanlarını döner; `leads` 1 komut | `anonymizedAt` ve `relatedLeads` eklenir; `leads` sınırı 2 (D6) | AC-20, AC-22, AC-24, AC-57, e2e AC-42, AC-58 |
| `tests/Host.Tests/TalepPaneliZinciriTests.cs:274` (`0032/AC-24`) | anonim talepte dört alan `null` | iddia değişmez; `anonymizedAt` `null` (elle boşaltılmış satır) | AC-20, AC-61 |
| `tests/Host.Tests/TalepPaneliZinciriTests.cs:61` (`0032/AC-6`) | `/api/admin/leads` ve `/api/admin/newsletter` altında tam dört `GET` | dört `GET` + bir `POST` (`…/{id}/anonymize`) | AC-13 |
| `tests/Architecture.Tests/TalepPaneliMimariTests.cs:27` (`0032/AC-93`) | Leads ve Notifications'ta yeni migration yok | Leads listesine yeni migration'ın adı eklenir; Notifications listesi **değişmez** | AC-56, AC-62 |
| `tests/Leads.Tests/Domain/KayitMetniKapisiTests.cs:37, 54` (`0032/AC-106, AC-107`) | Leads ve Leads.Contracts derlemeleri; adıyla bilinen sekiz tür | Notifications derlemeleri eklenir; kapı çekirdeği tek yerde (D24); adıyla bilinen türlere `OutboundMessage` | AC-30, AC-31, AC-68 |
| `frontend/src/app/admin/Talepler.test.tsx:445` (`0032/AC-66`) | anonim talepte not; `tel:` / `mailto:` yok | not + silme tarihi; `anonymizedAt` `null` ise tarih yok | AC-42, AC-20 |
| `0032` AC-91 (`deploy.md` "anonimleştirmenin panelde olmadığı") | belge kriteri; #159'da otomatik testi yok | cümle kalkar; yeni cümleler. PR'da elle doğrulanır | AC-52, AC-66 |
| `tests/Notifications.Tests/Infrastructure/SmtpTasiyiciTests.cs` | istisna nesnesiyle günlük (iddia edilmiyor) | günlükte adres yok iddiası eklenir | AC-28, AC-29 |

Yollar #159 @ `48b7131`'den okundu. #159 merge'den önce değişirse uygulama planı satırları yeniden yazar (D24).

*Uygulama notları (AP-08, plan turu P1–P12 Proje Yöneticisi onayıyla):*
- **Satır kayması:** main @ `4abfa21`'de `TalepPaneliZinciriTests.cs:205` → `:219`, `:274` → `:288`; anlam aynı.
- **Kayıt kapısının çekirdeği** `tests/Shared/KayitMetniKapisi.cs`'te, iki test projesine bağlı dosya (P2). `0032`
  QA 2'nin izin listesi aynen geçti. Kapı dizi ve diziden atanabilen koleksiyon arayüzünü öğe türüyle doldurur
  (`LeadAdminDetailDto.RelatedLeads`); bu izin listesini genişletmez, ölçüyü sıkılaştırır.
- **Notifications'ta 13 kayıt bulundu;** 12'si dize bastığı için ezildi, `NewsletterSummaryDto` (iki sayı) temiz.
  Doldurulamayan üye türü çıkmadı.
- **Kurulum (test, beklenti aynı):**
  - `BaglamaOrtami` mühürsüz; arka plan hizmeti kancası ve `SessizKuyrukOrtami` eklendi (P5).
  - `TalepVerisi` iletişim parçası `null` alabilir.
  - `GizlilikYakalayicisi` alan adlarını kaydeder.
  - `Talepler.test.tsx` detay fikstürüne iki alan eklendi.
  - `i18n.test.ts` değer listesine `date` eklendi.
- **AC-69 ölçüsü:** üretim Host'unda istek kapsamı hiç kurulmuyor (`Microsoft.AspNetCore.Hosting.Diagnostics`
  bastırılmış, `0032` AC-109). İşaretli kimlik `RequestPath` dâhil hiçbir kayıtta yok; ölçü bunu iddia eder.
- **AC-25'in sahte taşıyıcısı:** taşıyıcı Host.Tests'e kapalı. Ölçü, yakalayan bir SMTP sunucusunda alıcı ve MIME
  çözülmüş gövdeyle yapılır.

---

## Acceptance Criteria

### Alan ve şema (D2, D3, D4)

- **AC-1.** `Anonymize(staffId, now)` dört iletişim alanını `null` yapar, `AnonymizedAt = now`,
  `AnonymizedByStaffId = staffId` yazar ve başarılı döner.
- **AC-2.** Silinmiş talepte ikinci `Anonymize` `lead.already_anonymized` döner; `AnonymizedAt` ve
  `AnonymizedByStaffId` değişmez.
- **AC-3.** Silmeden sonra tip, durum, şube, dil, tarih, araç anlık görüntüsü, izin, aydınlatma
  metni durumu ve sürüm kimliği, `idempotency_key` silmeden önceki değerlerine eşittir.
- **AC-4.** `staffId` `Guid.Empty` ise `ArgumentException`; hiçbir alan değişmez.
- **AC-5.** D3'ten önce elle boşaltılmış (`anonymized_at` `NULL`, dört alan `NULL`) talepte
  `Anonymize` `lead.already_anonymized` döner.
- **AC-6.** Silme kalıcıdır: yeni bir bağlamdan okunan satırda iki kolon dolu, dört alan `NULL`.
- **AC-7.** Doğrudan SQL ile silinmiş satırın `full_name`'ine değer yazmak tetikleyici hatasıyla
  reddedilir. Aynısı `phone`, `email`, `message` için (dört alt durum).
- **AC-8.** Doğrudan SQL ile silinmemiş satırın `email`'ini başka bir değere yazmak reddedilir;
  `NULL`'a yazmak kabul edilir.
- **AC-9.** Doğrudan SQL ile `privacy_notice_status` güncellemesi kabul edilir (tetikleyici yalnız
  iletişim ve silme kolonlarına bakar).
- **AC-10.** Silinmiş satırda `anonymized_at`'i değiştirmek reddedilir; `anonymized_by_staff_id`'yi
  değiştirmek reddedilir.
- **AC-11.** `anonymized_at` dolu, `email` dolu bir satır eklemek `ck_leads_anonymized_contact_empty`
  ile reddedilir; iki kolondan yalnız biri dolu satır `ck_leads_anonymization_pair` ile reddedilir.

### Uç (D1, D4, D5, D19)

- **AC-12.** İki Yönetici isteği bariyerle aynı anda gönderilir. Bariyer **okuma ile `SaveChanges`
  arasındadır**: bir `SaveChangesInterceptor` (`AnaSayfaMetinleriTests.cs:268`'deki `KayitBariyeri`
  deseni, `0018`) iki isteği de talebi okuduktan sonra, yazmadan önce bekletir. Sonuç: tam biri `204`,
  diğeri `409 lead.already_anonymized`; veritabanında tek `anonymized_by_staff_id`; tam bir
  `lead.anonymized` günlük satırı.
- **AC-13.** Yönetici, var olan silinmemiş talepte `204` alır; yanıt gövdesiz ve `no-store`.
- **AC-14.** Yetki: satış danışmanı ve İçerik Editörü var olan, olmayan ve kılavuz olmayan kimlikte
  aynı gövdesiz `403`'ü alır; satır değişmez. Oturumsuz istek `401`.
- **AC-15.** Var olmayan kimlik ve kılavuz olmayan kimlik (`abc`, 2000 karakter) Yöneticiye `404
  lead.not_found` döner; gövde kimliği yankılamaz.
- **AC-16.** Tanınmayan sorgu parametresi (`?email=x`, `?x=`) `422 lead.unknown_query_parameter`;
  gövde parametrenin adını ve değerini yankılamaz; satır değişmez.
- **AC-17.** Başka `Origin` ile gelen istek `CrossOriginGuard`'ın `403`'ünü alır; satır değişmez.
- **AC-18.** `lead.anonymized` satırı seviye `Information`'dır ve yapılandırılmış alanları tam olarak
  `LeadId` ve `StaffId`'dir; `StaffId` oturumun `NameIdentifier`'ıdır.
- **AC-19.** `404`, `409`, `403`, `401`, `422` yanıtları `lead.anonymized` satırı yazmaz.

### Detay ucu (D6)

- **AC-20.** Silinmiş talebin detayında `anonymizedAt` silme zamanıdır; silinmemiş talepte `null`.
- **AC-21.** `relatedLeads`: aynı e-postayı büyük/küçük harf farkıyla taşıyan talep listededir; aynı
  telefonu taşıyan talep listededir; yalnız adı aynı olan talep listede değildir; talebin kendisi
  listede değildir; telefonu `NULL` olan iki talep telefondan, e-postası `NULL` olan iki talep
  e-postadan eşleşmez.
- **AC-22.** `relatedLeads` en çok 20 satır, `capturedAt` azalan (eşitlikte `id` azalan); her öğenin
  anahtarları **tam olarak** `id`, `type`, `capturedAt`, `vehicleModelName`'dir; `isAnonymized` yoktur. Ad,
  telefon, e-posta ve mesaj yoktur (şart (a)).
- **AC-23.** Silinmiş talebin (`0032` D4'e göre anonim) `relatedLeads`'i boştur ve detay isteği eşleşme
  komutunu çalıştırmaz (komut sayısı `0032` sınırını aşmaz) (şart (a)).
- **AC-24.** Detay ucunun `leads` şemasındaki komut sayısı `0032` sınırının bir fazlasını aşmaz.
  Eşleşme komutunda `full_name`, `phone`, `email` ve `message` **hiçbir `SELECT` listesinde** geçmez:
  en dıştaki sorgu, her iç sorgu, türetilmiş tablo ve `EXISTS` dâhil. Koşulda (`WHERE`, `JOIN … ON`)
  eşitlik ve `IS NULL` / `IS NOT NULL` serbesttir. **Ölçü yapısaldır:** SQL bir ayrıştırıcıyla
  çözülür ya da EF'in komut ağacı (`DbCommandInterceptor` + `SelectExpression`) gezilir; dize aramasına
  dayanmaz (0030 dersi). Pozitif kontrol: türetilmiş tabloda `SELECT l0.email` taşıyan bir komut
  yakalanır; en dıştaki projeksiyonda `email` taşıyan komut yakalanır; yalnız koşulda `email` taşıyan
  komut geçer (B9).
### Bildirimler (D7, D8, D9)

- **AC-25.** Ziyaretçi karşılığı kuyruktayken talep silinir, sonra kuyruk işletilir: ileti `Failed`,
  kod `notification.no_channel`; sahte taşıyıcı bu ileti için çağrılmaz.
- **AC-26.** Aynı durumda galeri bildirimi gönderilir; taşıyıcıya giden konu ve gövde silinen dört
  değerden hiçbirini taşımaz.
- **AC-27.** Aynı idempotency anahtarıyla tekrarlanan `POST /api/leads` (silmeden sonra) yeni kayıt
  üretmez ve silinmiş satırın dört alanı `NULL` kalır.
- **AC-28.** Sahte SMTP sunucusu `RCPT TO`'yu metninde adres geçen `550` ile reddeder: ileti kalıcı
  başarısız (`notification.recipient_rejected`), yakalanan günlükte adres yok.
- **AC-29.** AC-28'in pozitif kontrolü: D8 düzeltmesinden önceki taşıyıcıyla aynı sahte sunucu adresi
  günlüğe düşürür (bir kez ölçülür, PR'a yazılır; kalıcı test değil).
- **AC-30.** Kayıt `ToString` kapısı Notifications derlemelerinde en az bir kayıt bulur, sayıyı
  raporlar; `OutboundMessage.ToString()` `"OutboundMessage [gizli]"` döner.
- **AC-31.** `OutboundMessage`'ın ezmesi kaldırılınca kapı kırmızı verir (negatif kanıt).
- **AC-32.** Ezilen her Notifications kaydı için depo taraması (`$"{x}"`, `Concat`, `ToString`,
  `Format`, günlük argümanı, sözlük anahtarı) PR'da tablodur; alıcıya yalnız `Recipient` ile erişilir.
### "Hiçbir yerde kalmaz" kapısı (D12)

- **AC-33.** D12'nin akışı sonunda veritabanı taraması bütün şemaların metin benzeri kolonlarında
  (diziler, `json`/`jsonb`, `bytea` dâhil) işaretleri, maske parçalarını ve özetleri **0** kez bulur.
- **AC-34.** Aynı koşuda silmeden önce tarama `leads.leads`'te tam dört kolonda eşleşme bulur ve
  taranan şema ile tablo sayısını raporlar; `leads`, `notifications` ve `identity` şemaları listededir.
- **AC-35.** Akış boyunca yakalanan günlük işaretlerden hiçbirini taşımaz; aynı yakalayıcı
  `lead.anonymized` satırını ve en az bir EF komut kaydını görür.
- **AC-36.** Silme ucunun ve silmeden sonraki detay okumasının yanıt gövdesi ve başlıkları
  işaretlerden hiçbirini taşımaz.
- **AC-37.** Sabotaj kataloğu PR'da tablodur: A1–A28'in her biri ve DEV'in eklediği satırlar kırmızı
  verir; QA 2'nin denemeleri ayrı satırlardır.

### Panel (D13, D14, D20)

- **AC-38.** Yönetici silinmemiş talepte "Kişisel bilgileri sil" düğmesini görür; satış danışmanı aynı
  talepte görmez; silinmiş talepte Yönetici de görmez.
- **AC-39.** Düğme onay görünümünü açar: başlık, silinecekler, kalacaklar ve "geri alınamaz" metni;
  talebin tarihi ve araç adı var, ziyaretçinin adı yok. İlk odak "Vazgeç"te.
- **AC-40.** "Vazgeç" ve Esc görünümü kapatır, istek gitmez, odak düğmeye döner.
- **AC-41.** Onayda tek istek gider (çift tıklama dâhil); gönderim sırasında iki düğme pasif ve
  "Siliniyor…" görünür.
- **AC-42.** `204`'ten sonra detay yeniden okunur; anonim notu ve silme tarihi görünür, telefon,
  e-posta ve mesaj DOM'da yok, düğme yok (e2e, gerçek akış).
- **AC-43.** `409`'da görünüm kapanır, detay yeniden okunur ve "zaten silinmiş" notu görünür.
- **AC-44.** Ağ hatasında ve `500`'de görünüm açık kalır, "Silinemedi. Yeniden deneyin." görünür,
  düğmeler etkindir.
- **AC-45.** Silme ucunun `401`'inde `0032` D17'nin oturum düştü yolu çalışır.
- **AC-46.** Aynı iletişimle bırakılmış talepler bölümü listelenir; her satır tarih, tip, araç adı ve
  detay bağlantısıdır; satırda ad yok. Liste boşsa bölüm DOM'da yok. İlgili bir talep silinip kaynağa
  dönüldüğünde o satır listede yoktur (e2e).
- **AC-47.** Listede silinen talebin adı yerine `0032`'nin anonim gösterimi görünür (e2e, silmeden
  sonra listeye dönüş).
- **AC-48.** Arapça: görünüm ve düğme sırası aynalı, tarih yerel biçimde (görsel kanıt).
- **AC-49.** 320 px: onay görünümü yatay kaydırma üretmez (görsel kanıt).
- **AC-50.** Yeni çeviri anahtarları TR/AR/EN'de var; eksik anahtar kontrolü yeşil.
- **AC-51.** e2e: silmeden önce bırakılan talebin ziyaretçi iletisi Mailpit'te bir kez var; kuyruk
  işlenmeden silinen talep için Mailpit'e yeni ileti gelmez (sayı farkı).

### Belgeler ve paket (D10, D11, D15, D18)

- **AC-52.** `docs/deploy.md` § 5 "Talepler — KVKK": silmenin nasıl yapıldığı, D11'in dört maddesi ve
  dört avukat sorusu var; "panelde anonimleştirme yok" cümlesi yok.
- **AC-53.** `docs/deploy.md` § 6: yedek saklama notu ve `lead.anonymized` ile geri yükleme yordamı var.
- **AC-54.** `docs/architecture.md` § 7'de `0033` satırı; `docs/domain.md` L6'da Yönetici / kim-ne
  zaman / geri alınamaz cümlesi.
- **AC-55.** Vitrinin ilk paketi main'e göre ±0 B; panel tembel paketi farkı PR'da.
- **AC-56.** Migration yalnız `leads` şemasına dokunur; `MigrationSchemaTests` yeşil.

### Ek şartlar (Proje Yöneticisi, 2026-11-30)

- **AC-57.** Eşleşme komutunun parametreleri yalnız kaynak talebin kimliğidir; e-posta ya da telefon
  değeri komuta parametre olarak verilmez (EF komut kaydının parametre listesinden ölçülür; şart (a),
  D21). Pozitif kontrol: e-postayı parametre olarak geçiren biçim yakalanır.
- **AC-58.** Detay isteği (`GET /api/admin/leads/{id}`) sorgu parametresi ve gövde taşımaz; panelin
  ilgili talepler için attığı başka bir istek yoktur (e2e, ağ kaydından ölçülür; şart (a)).
- **AC-59.** Panel, ilgili talepler için yanıtta gelmeyen hiçbir değer basmaz: ilgili talep bölümünde
  kaynak talebin ve ilgili talebin adı, telefonu, e-postası DOM'da yoktur (e2e; şart (a)).
- **AC-60.** Silinmiş bir talep başka bir talebin `relatedLeads`'inde görünmez: A ve B aynı
  e-postayla bırakılır, B silinir, A'nın listesi B'yi taşımaz (şart (a)).
- **AC-61.** Kaynak `0032` D4'e göre anonim, ama `anonymized_at` `NULL` (elle boşaltılmış eski satır):
  liste yine boştur (şart (a)).
- **AC-62.** Migration ölçüsü **main'in şemasından** migrate edilmiş veritabanında yapılır: önce main'in
  Leads migration'ları uygulanır, normal ve elle boşaltılmış iki satır yazılır, sonra yeni migration.
  İki satır değerlerini korur, yeni iki kolonları `NULL`'dır, iki kısıt ve tetikleyici vardır
  (`pg_constraint`, `pg_trigger`) (şart (b), `0030` AC-65 deseni).
- **AC-63.** Aynı veritabanında tetikleyici EF dışı ham `UPDATE`'i durdurur: Npgsql ile doğrudan
  açılan bağlantıdan silinmiş satıra `UPDATE leads.leads SET email = '…'` reddedilir; dört kolonun her
  biri ayrı alt durumdur (şart (b)).
- **AC-64.** Geri dönüş: aynı veritabanında `Down` tetikleyiciyi, işlevini, iki kısıtı ve iki kolonu
  kaldırır; iletişim kolonları `NULL` kalır (silinen bilgi geri gelmez). Ardından `Up` yeniden
  uygulanır ve yeşil kalır (şart (b), D22).
- **AC-65.** `docs/deploy.md` geri dönüş notu taşır: `Down`'dan önce `anonymized_at` ve
  `anonymized_by_staff_id`'nin dışa aktarılması (D22).
- **AC-66.** `docs/deploy.md` § 5'te "günlük saklama süresi" notu: silmeden önce yazılmış günlük
  satırları silinemez; `0032` D11'den beri kişisel değer taşımazlar; saklama süresi kısa tutulur ve
  avukat sorusudur; `lead.anonymized` satırları geri yükleme yordamı için o süre boyunca gerekir (şart
  (c), D23).
- **AC-67.** D12'nin silmeden sonraki penceresi (detay, liste, son talepler, kuyruk işleme, tekrarlanan
  talep, ikinci silme) ayrı yakalanır, ayrı raporlanır ve işaretlerden hiçbirini taşımaz; aynı pencerede
  yakalayıcı en az bir kayıt görür (pozitif kontrol) (şart (c)).
- **AC-68.** D9'un kapısı Notifications derlemelerinde en az bir `record struct` ya da `record class`'ı
  `PrintMembers(StringBuilder)` üzerinden bulur; tanıma yöntemi Leads'teki kapıyla aynı koddur, kopya
  değildir (şart (d), D24).
- **AC-69.** D12'nin günlük ölçüsünde talep kimliği işareti `RequestPath` kapsamı dışında aranır;
  kişisel işaretler kapsamlar dâhil her yerde aranır. Pozitif kontrol: `BeginScope` ile e-posta yazan
  biçim (A18) kırmızı verir (şart (d), D24).

### CLARIFY (QA 1, 2026-11-30)

- **AC-70.** AC-12'nin pozitif kontrolü: aynı koşuda eşzamanlılık dalı tam bir kez çalışır
  (`DbUpdateConcurrencyException` yakalandığında artan bir sayaç ya da yazılan bir kayıt ölçülür);
  bariyer iki isteğin de okumayı bitirdiğini görmeden açılmaz (B2).
- **AC-71.** AC-12'nin negatif kanıtı: `IsConcurrencyToken` kaldırılınca aynı test iki `204` ve iki
  `lead.anonymized` satırı görür ve kırmızı verir; sonuç PR'da (B2).
- **AC-72.** D12'nin kolon seçicisi `citext`, `text[]`, metin temelli bir `DOMAIN`, `jsonb` ve `bytea`
  kolonlarını bulur: test kendi şemasında bu beş türde birer kolon açar, işaretli değer yazar ve
  taramanın beşini de bulduğunu ölçer; `tsvector` / `xml` kolonu açıldığında "taranmayan tür" sayısı
  1 olur (B4).
- **AC-73.** D12'nin taraması aynı işareti JSON-kaçışlı ve URL-kodlu hâliyle bir `text` kolonunda,
  hex ve ham bayt hâliyle bir `bytea` kolonunda bulur (pozitif kontrol, AC-72'nin şemasında) (B4).
- **AC-74.** Tetikleyicinin ret hatası (`SqlState` ve metin) yalnız `leads.contact_immutable` ya da
  `leads.anonymization_immutable` kodunu taşır; `MessageText`, `Detail` ve `Hint` reddedilen satırın
  hiçbir değerini (eski ya da yeni e-posta, ad) içermez (B5).
- **AC-75.** `docs/deploy.md`'de üç operatör notu: ölü satır sürümleri `VACUUM`'a kadar diskte, WAL ve WAL
  arşivinde; uygulama `VACUUM` çalıştırmaz, operatör elle çalıştırabilir; PostgreSQL sunucu günlüğü
  kısıt ihlalinde `Failing row contains` ile değer yazar, saklama süresi kısa tutulur (B5).
- **AC-76.** Silme ucu `403` dönünce onay görünümü kapanmaz; detay ve `me` yeniden okunur; rol düşmüşse
  düğme kaybolur ve "Bu işlem için yetkiniz yok" görünür; detay `200` iken `admin-no-access` görünmez.
  Detay okuması `403` alırsa `admin-no-access` görünür (B6).
- **AC-77.** Silme ucu `403 identity.no_session` (köken reddi) dönünce `location.assign` çağrılmaz,
  görünüm açık kalır ve "Silinemedi. Yeniden deneyin." görünür (`0031` AC-75) (B6).
- **AC-78.** D9'un kapısının adıyla bilinen türleri arasında `OutboundMessage` vardır ve
  `"OutboundMessage [gizli]"` döner; kapının Notifications'ta bulduğu her kayıt türü için depo taraması
  satırı PR'dadır (sayı kapının raporuyla aynı) (B7).
- **AC-79.** `0032` AC-113 ve AC-114'ün Mailpit e2e'leri bu kartın head'inde yeniden koşar ve yeşildir:
  talep iletisi doğru alıcıya, bülten teyidi doğru alıcıya ulaşır (B7).

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi. — 79/79; kriter → test tablosu #162 gövdesinde. AP-08: D1 no-store metni, D3/deploy.md DDL notu, D12 sınırları (gzip/large object içeriği, sayımlı belirteç listesi), rakam eşleşmesi son 10 hane.
- [x] <!-- DoD:T2 --> Arayüz kriterlerinin **görsel kanıtı** eklendi (`docs/evidence/0033-ac<n>.png`):
      düğme, onay görünümü, silinmiş detay, ilgili talepler, hata hâli; Arapça (`0033-ac48-ar.png`);
      320 px (`0033-ac49.png`). `0032` kanıtları yeniden üretilmez. — `docs/evidence/0033-*.png` (ac38-dugme, ac39-onay, ac42-silinmis, ac46-ilgili, ac48-ar, ac48-ar-silinmis, ac49); 0032 kanıtları yeniden üretilmedi (DEV'in kaza ile ezdiği 332 eski kanıt geri alındı, diff yalnız 0033-*).
- [x] <!-- DoD:T3 --> Backend testleri yazıldı ve yeşil (`docs/testing.md`). D12'nin sabotaj tablosu
      PR'da: en az 28 satır + DEV satırları, QA 2 denemeleri ayrı (AC-37). — Host 1006, Leads 170, Notifications 178; D12 kataloğu 46 satır + QA 2 P1–P9, n1–n5; tetikleyici 12 + 4 eş; AC-24 ölçüsü 19 biçim + S0–S5, V1–V3.
- [x] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok; `Leads` → `Notifications`
      bağımlılığı yok. — Architecture 208/208 (kapanış commit'inde yeniden koşuldu); Leads → Notifications bağımlılığı yok.
- [x] <!-- DoD:T5 --> Yeni migration **var**: `leads` şemasında iki kolon, iki kısıt, bir tetikleyici
      (D3); main'in şemasından migrate edilmiş veritabanında ölçüldü, `Down` → `Up` denendi, geri
      dönüş planı `deploy.md`'de (D22, AC-62–AC-65). — `20261130143957_LeadAnonymization`: iki kolon, iki CHECK, `trg_leads_contact_guard`; `AnonimlestirmeGocuTests` main şemasından, Down → Up; geri dönüş `deploy.md` § 6.
- [x] <!-- DoD:T6 --> Çeviri anahtarları TR/AR/EN üçünde de eklendi; eksik anahtar kontrolü yeşil. — üç küme; anahtar kapısı yeşil.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok**; L6'ya bir cümle (D15). — terim yok; L6 cümlesi eklendi.
- [x] <!-- DoD:T8 --> `docs/architecture.md` § 7 Karar Defteri güncellendi (D15). — Karar Defteri satırı eklendi.
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4). `prettier --check` yerelde koşturuldu. — head `bfc937a`: CI beş iş yeşil, ortak-ayar 10/10 (0032 AC-113/114 Mailpit yeniden koşusu dâhil); CI Frontend 13/13 yerelde.
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2 üç tur: @c6b59fc 5 gerçek (0/3/2) + 6 gürültü; yeniden kontrol @fca8738 2 gerçek (V1/V2 + n2/n3/n5 birlikte; çift Esc) + 1 gürültü; son kontrol @bfc937a temiz.
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. AC-29'un
      tek seferlik ölçüsü ve D9'un depo taraması PR'da. — karşılanmayan kriter yok; AC-29 tek seferlik ölçü (düzeltmeden önce adres istisna metnine düşüyordu) ve D9 depo taraması (12 ezme) PR'da. İlk paket ±0, panel +1445 B.
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-12-01, `0de4b09`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı. Taşımadan sonra `tests/Architecture.Tests`'in
      tamamı koşturuldu. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e 0de4b09^:specs/0033-talep-anonimlestirme.md` → var; #160 → `e9a6b7c`. |
| **Kriter sayısı: önce → bugün** | 56 → 79 | Spec PR'ında 56 (D1–D20) → PM şartları (a)–(d) ve CLARIFY ile 79 (D1–D24); uygulamada sayı değişmedi. |
| **Spec revizyon sayısı** | 3 | CLARIFY turu (QA 1, 8 bulgu, 0/4/4) + QA 2 ilk tur sonrası AP-08 (D1 no-store, D3/deploy.md DDL notu, D12 gzip/large object sınırı, son 10 hane) + yeniden kontrol sonrası AP-08 (D12 'belirteç listesi sayımlıdır'). |
| **Düzeltme turu sayısı** | 2 | QA 2 ilk tur (BULGU-1…5) + yeniden kontrol (V1/V2, n2/n3/n5, BULGU-6 çift Esc). Son kontrol temiz. |
| **Dış bulgu (gerçek/gürültü)** | 8 / 7 | İlk tur 5/6 (0/3/2: D12 taraması 10 biçimin 8'ini görmüyordu; AC-24 ölçüsü ham SQL'i görmüyordu; gönderimde Esc görünümü kapatıp düğmeyi öldürüyordu; lint uyarısı; IEnumerable<char>); yeniden kontrol 3/1 (ToView/TVF ölçü dışı; üç türetme belirteci eksik; Chromium ikinci Esc'te cancel atlıyor, hata kayboluyordu). |
| **Uygulama içi bulgu** | 4 | D12 akışı yalnız bekleyen talepti, kuyruğu bitmiş talep eklendi (A16 böyle yakalandı) · autoFocus Dialog'un açan öğe yakalamasını bozdu · AC-29: düzeltmeden önce adres istisna metnine düşüyordu · kanıt koşusu --grep ile 332 eski kanıtı ezdi, geri alındı. |
| **Regresyon sayısı** | 0 | Ortak Dialog değişmedi (öbür beş ekran aynı); tablo dışı değişiklik yok. |
| **Kaçan hata** | **izleniyor** | Merge 2026-12-01 (`0de4b09`). |

**Bu spec'ten çıkarılan ders:**

1. **Sayımlı belirteç listesi bitmez; sınırı yaz** (BULGU-1, n2/n3/n5). DB taraması iki turda 13 yeni
   biçimle delindi. Rakamlara indirgeme ve bilinmeyen türü 'taranmayan' sayma gibi **sınıf kapatan**
   kurallar kalıcı kazançtır; tek tek özet biçimleri eklemek değildir. Kalan sınır spec'e açıkça yazılır.
2. **"Görülmeyen yapı → kırmızı" kuralı ölçünün kendisini korur** (BULGU-2, V1/V2). Ham SQL, görünüm ve
   TVF projeksiyonu ölçülemez; ölçü onları yeşil saymak yerine "ölçülemiyor" demeli. 0032'nin "bilinmeyen
   tür → kırmızı" dersinin sorgu tarafı.
3. **Tarayıcının iptal olayına güvenme** (BULGU-3, 6). Chromium ikinci Esc'te `cancel` atlıyor; çözüm
   pencereyi zorla açık tutmak değil, sonucu her durumda (pencere kapalıysa sayfada) göstermek. Kapanış
   testleri tek değil art arda tuşla yazılır.
4. **Kanıt koşusu yalnız `--project` + `--no-deps` ile** — `--grep` bağımlı projeleri tam koşturup 332 eski
   kanıtı ezdi. Ve `when false` sabotajı CS0162 ile derlemeyi düşürür, test eski ikiliyle yeşil koşar:
   negatif kanıtta derlemenin gerçekten geçtiğini doğrula.
