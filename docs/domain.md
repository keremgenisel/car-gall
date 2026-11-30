# Domain — Ortak Dil ve İş Kuralları

Bu dosya **ortak dili** (ubiquitous language) tanımlar. Koddaki tipler, tablolar,
endpoint'ler, spec'ler, commit mesajları ve arayüz metinleri **burada tanımlı terimleri**
kullanır. Aynı kavram için iki isim kullanılmaz.

> **Not — "sipariş / kupon / iade" hakkında.** Bu projede sipariş, kupon ve iade kavramı
> **yoktur**: online ödeme ve sepet akışı bilinçli olarak kapsam dışıdır
> (`docs/architecture.md` § 6). En yakın karşılıklar ve yerleri:
> sipariş → **Rezervasyon**, kupon → **Kampanya**, iade → **Rezervasyon İptali**.
> Bunların iş kuralları aşağıda tanımlıdır. Gerçekten bir e-ticaret akışı gerekiyorsa
> bu ayrı bir karardır ve mimariyi değiştirir.

---

## 1. Sözlük

### Organizasyon

| Terim | Kod karşılığı | Tanım |
|---|---|---|
| **Galeri** | `Dealership` | Kurulumun ait olduğu tek işletme. Her kurulum tam bir galeriye hizmet eder. |
| **Ticari Unvan** | `Gallery.CommercialName` | Galerinin yasal adı. Tek dildedir, zorunludur ve **vitrinde gösterilmez**; yalnız panelde ve yasal kayıtta yaşar. *(spec `0020`, 2026-11-18.)* |
| **Görünen Ad** | `Gallery.DisplayNames` | Galerinin ziyaretçiye gösterilen adı; **dil başına** tutulur. Varsayılan dildeki karşılığı zorunludur, diğer dillerde yoksa varsayılan dildeki gösterilir. Vitrinin üst çubuğu ve ana sayfanın giriş satırı onu gösterir. Ticari unvandan ayrıdır: yasal ad çevrilmez, görünen ad çevrilir (`0020` D4). *(spec `0020`, 2026-11-18.)* |
| **Sosyal Hesap** | `Gallery.SocialLinks` (`SocialLink`) | Galerinin sabit platform listesindeki (Instagram, Facebook, YouTube, TikTok, X, LinkedIn) bir platformda tuttuğu, vitrinde gösterilen hesap adresi. Galeri başına platform başına **en çok bir** tane; adres o platformun alan adında bir `https` adresidir. Platformun kodu saklanır, adı saklanmaz. *(spec `0024`, 2026-11-26.)* |
| **Galeri Logosu** | `Gallery.LogoMediaAssetId` · `MediaAssetKind.Logo` | Galeri profiline bağlı, **logo türünde** işlenmiş medya varlığı. Filigransızdır ve saydam zemini korunur; iki türevi vardır (`logo-small` 320, `logo-large` 1200). Vitrinin üst çubuğunda, ana sayfanın altlığında ve paylaşım önizlemesinde kullanılır. Araca bağlanamaz. *(spec `0026`, 2026-11-26.)* |
| **Favori** | `Favorite` | Ziyaretçinin **bu tarayıcıda** işaretlediği ilan. Sunucuda yoktur ve kişiyle ilişkilendirilmez; ilanın slug'ı, eklenme anı ve eklendiği andaki model adı ile yılıyla tarayıcı deposunda tutulur. Tarayıcı başına en çok 24. Vitrinden düşen favori ziyaretçi kaldırana kadar kalır. *(spec `frontend-003`, 2026-11-26.)* |
| **Karşılaştırma** | `Comparison` | Adreste taşınan (`/{locale}/compare?listing=…`), en çok üç ilanın yan yana görünümü. Ayrı bir liste değildir; favorilerden seçilir ve durumu yalnız adrestedir. *(spec `frontend-003`.)* |
| **Şube** | `Branch` | Galerinin fiziksel lokasyonu. Her aracın tam olarak bir şubesi vardır. Kalıcı olarak **kapatılmış** şubeye araç bağlanamaz (`0020` D14). |
| **Çalışma Programı** | `Branch.OpeningHours` (`OpeningHours`) | Şubenin haftanın her günü için 0..N **yerel saat** aralığından oluşan programı; aralıksız gün kapalıdır (B2). Saatler şubenin duvar saatidir, UTC'ye çevrilmez. Hiç aralık yoksa program "girilmemiş"tir ve vitrinde gösterilmez. İstisnaları (bayram, tatil) kapsamaz; onlar **Özel Gün**dür. *(spec `0025`, 2026-11-26.)* |
| **Özel Gün** | `Branch.SpecialHours` (`SpecialDay`) | Şubenin bir tarih aralığı (`from`–`through`, yerel tarih, en çok 60 gün) için haftalık programı EZEN kaydı: ya tam gün kapalıdır ya da her gün aynı 1–3 yerel saat aralığını taşır (B3). Kayıtlar çakışmaz, şube başına en çok 12 güncel/gelecek kayıt; geçmiş kayıt kaydedildiğinde düşer. Tekrarlayan tatiller otomatik gelmez, elle girilir. *(spec `0027`, 2026-11-27.)* |
| **Şu An Durumu** | `BranchClock` → `openNow` | Şubenin, şubenin saat diliminde ve özel günler dâhil hesaplanan açık/kapalı durumu ve bir sonraki değişimi (B4). Sunucuda hesaplanır; uç yalnız basar ve süresi dolunca okumayı tekrarlar. *(spec `0027`, 2026-11-27.)* |
| **Personel** | `Staff` | Galeride çalışan kullanıcı. Rolü vardır, opsiyonel olarak bir şubeye bağlıdır. |
| **Danışman** | `SalesAdvisor` | Talepleri yürüten personel rolü. |
| **Takım Yöneticisi** | — | Karar mercii. Kod içinde bir rol değildir; süreç rolüdür (`AGENTS.md` Altın Kural 2). |
| **İkinci Adım** | `TwoFactorEnrollment` | Personelin girişte paroladan sonra geçtiği, kendi cihazında üretilen zamana bağlı kod. Kaydın kendisi: sır + kurtarma kodları + kurulum anı. Yönetici rolünde **zorunlu**, diğer rollerde opsiyonel. *(spec `0013`, 2026-10-15.)* |
| **Kurtarma Kodu** | `RecoveryCode` | İkinci adımı üretemeyen personelin bir kez kullanabildiği yedek kod. Tek kullanımlıktır, özetlenerek saklanır ve yalnız kurulum anında bir kez gösterilir. *(spec `0013`, 2026-10-15.)* |
| **Doğrulama Sırrı** | `TwoFactorSecret` | İkinci adımın kodunu üreten paylaşılan sır. Geri döndürülebilir biçimde saklanmak **zorundadır** (kod ancak aynı sırla yeniden üretilerek doğrulanır); veritabanında açık metin durmaz. *(spec `0013`, 2026-10-15.)* |

### Araç ve vitrin

| Terim | Kod karşılığı | Tanım |
|---|---|---|
| **Araç** | `Vehicle` | Galerinin elindeki fiziksel araç. Şase numarasıyla tekildir. |
| **İlan** | `Listing` | Bir aracın vitrindeki yayın hâli. Araç ≠ ilan: araç fiziksel, ilan yayınsal gerçektir. |
| **Vitrin** | — | Sitenin ziyaretçiye açık araç listesi ve detay sayfaları. |
| **Ana Sayfa Metinleri** | `HomeTexts` | Ana sayfanın galeri tarafından **dil başına** yazılan altı metni: giriş başlığı ve açıklaması, "Aracınızı bulun" ve "Öne çıkan araçlar" bölüm başlıkları, stok boşken gösterilen mesajın başlığı ve açıklaması. Her alan opsiyoneldir; boş (ya da yalnız boşluktan oluşan) alanda ziyaretçi o dilin **varsayılan metnini** — çeviri kataloğundaki metni — görür. Düz metindir; kaydetmek yayındır. Kurulumda tek kayıttır ve `Content`'e aittir. *(spec `0022`, 2026-11-19.)* |
| **Öne Çıkarma** | `Listing.Feature` | Bir ilanı vitrin sıralamasının başına taşıyan **sıralama** eylemi. Durum geçişi DEĞİLDİR: A3 onu tanımaz, duyuru üretmez ve arşiv dışındaki her durumda çalışır. Anahtar iki değerlidir; öne çıkarılmışların kendi aralarındaki sıra eşitlik hâlinde yayın tarihiyle kırılır. *(spec `0012c`, 2026-10-11.)* |
| **Yayın Durumu** | `ListingStatus` | `Taslak` · `Yayında` · `Rezerve` · `Satıldı` · `Arşiv` |
| **Satışı Geri Alma** | `Listing.RevertSale` · `ListingSaleReversal` | Yanlışlıkla `Satıldı` işaretlenen ilanın **Yöneticinin gerekçeli** kararıyla satıştan önceki durumuna (`Yayında` / `Rezerve`; bilinmiyorsa `Yayında`) döndürülmesi. Araç bugün vitrine çıkamıyorsa (şube ataması bekliyor, şubesi kalıcı kapatılmış ya da **A2**'yi sağlamıyor) ilan `Taslak`'a döner. Adres, ilk yayın tarihi ve öne çıkarma anahtarı değişmez. Her geri alma silinmeyen, düzenlenmeyen bir **kayıt** yazar (ilan, personel, an, gerekçe, dönülen durum) ve `VehicleSaleReverted` duyurusu üretir. Toplu eylem değildir. *(spec `0023`, 2026-11-18.)* |
| **Referans Veri** | `VehicleReference` | Marka / model / kasa / donanım sözlüğü. Kasa, yakıt, vites, çekiş ve donanım kurulumla gelir; **marka ve model** kurulumla gelir ve Yönetici panelden ekler (`0021` D4). |
| **Marka** | `VehicleBrand` | Bir modelin üreticisi ("Toyota"). Kanonik Latin adı galeri genelinde tekildir; dil başına opsiyonel görünen adı ve kanonik addan **bir kez** üretilen, değişmeyen bir adres kısaltması (`toyota`) vardır. Araç markayı ayrıca taşımaz: markası **modelinden** türer ve bir model başka markaya taşınamaz. "Ana sayfada göster" işaretli markalar ana sayfanın "Aracınızı bulun" formunda sunulur. *(spec `0021`, 2026-11-19.)* |
| **Model** | `VehicleModel` | Bir markanın modeli ("Corolla"). Kanonik adı markasızdır ve **marka içinde** tekildir; vitrinde marka + model olarak görünür ("Toyota Corolla"). *(spec `0021`, 2026-11-19.)* |
| **Pasif** (referans kaydı) | `IsActive = false` | Silinmeyen ama **yeni seçim olarak sunulmayan** marka ya da model. Ona bağlı var olan araçlar ve ilanlar etkilenmez; yeniden etkinleştirilebilir. Pasif markanın modelleri de yeni seçim olarak sunulmaz. *(spec `0021`, 2026-11-19.)* |
| **Kanonik Ad** | `CanonicalName` | Referans verinin Latin harfli, dilden bağımsız adı. Slug bundan üretilir. |
| **Ekspertiz** | `VehicleCondition` | Aracın hasar/boya/bakım durumu. Alanları yapılandırılabilir. |
| **Tramer** | `DamageRecordAmount` | Hasar kayıt tutarı. Opsiyonel alan; kapatılabilir. |
| **Parça Haritası** | `PaintChangeMap` | 13 parçanın her birinin **orijinal / lokal boyalı / boyalı / değişen** durumu (`0016a` D1). Tek bir opsiyonel alandır (`paint_change_map`); değer ya 13 parçanın tamamını taşır ya da hiç yoktur — "belirtilmedi" durumu yoktur (D7). Parça ve durum kodları `specs/0016a` C10'dadır. |
| **Alan Ayarı** | `VehicleFormSettings` | Hangi opsiyonel alanın açık/zorunlu ve public olduğunu belirleyen tekil ayar. |
| **Medya Varlığı** | `MediaAsset` | Yüklenmiş ve işlenmiş görsel/video. Sahipsizdir; araca `VehicleCatalog` bağlar. |
| **İşleme Durumu** | `MediaProcessingStatus` | Bir medya varlığının hat üzerindeki hâli: `Yüklendi` · `İşleniyor` · `Hazır` · `Başarısız`. Kod saklanır, uçta çevrilir. |
| **Kapak Görseli** | `CoverAsset` | İlanın listede görünen ilk görseli. Sıralı medya listesinin ilk elemanı. |
| **Donanım Paketi** | `TrimLevel` | Bir modelin donanım seviyesi. Referans veridir; `VehicleReference` besler. |
| **Yakıt** | `FuelType` | Aracın yakıt türü. Referans veridir; kapalı kümedir ve locale başına çevrilir. |
| **Vites** | `TransmissionType` | Şanzıman türü. Referans veridir; kapalı kümedir. |
| **Çekiş** | `DrivetrainType` | Aracın çekiş düzeni. Referans veridir; kapalı kümedir. |
| **Renk** | `Color` | Aracın rengi. Taksonomi DEĞİLDİR ve galeriye göre değişir; `VehicleCatalog`'un kendi değeridir. |

### Talep tarafı

| Terim | Kod karşılığı | Tanım |
|---|---|---|
| **Talep** | `Lead` | Ziyaretçinin bıraktığı her ilgi kaydı. Sistemin ikinci çekirdek kavramı. |
| **Talep Tipi** | `LeadType` | `BilgiTalebi` · `GeriArama` · `TestSürüşü` · `Takas` · `KrediGörüşmesi` · `FiyatTeklifi` |
| **Talep Durumu** | `LeadStatus` | `Yeni` · `Atandı` · `İletişimde` · `Sonuçlandı` |
| **Sonuç** | `LeadOutcome` | `Satıldı` · `Kaybedildi` (+ kayıp nedeni) |
| **Araç Anlık Görüntüsü** | `VehicleSnapshot` | Talep anındaki model adı ve fiyatının kopyası. Sonradan değişmez. |
| **Takas** | `TradeIn` | Müşterinin kendi aracını mahsup etmek istemesi. Bir talep tipidir. |
| **Rezervasyon** | `Reservation` | Bir aracın belirli bir müşteri için vitrinde tutulması. |
| **Kampanya** | `Campaign` | Ana sayfada veya ilanda gösterilen tanıtım/indirim duyurusu. |

### İçerik

| Terim | Kod karşılığı | Tanım |
|---|---|---|
| **İçerik Sayfası** | `ContentPage` | Vitrinde `/{locale}/{slug}` adresinde görünen metin sayfası. Başlık, gövde ve Latin slug **dil başınadır**; yayın durumu (`taslak` / `yayında`) da dil başınadır. *(spec `0017`, 2026-11-18.)* |
| **Sistem Sayfası** | `SystemPageKeys` | Kurulumla gelen dört içerik sayfası: Hakkımızda (`about`), KVKK aydınlatma metni (`privacy`), Çerez politikası (`cookies`), SSS (`faq`). Kimliği koddadır, slug'dan bağımsızdır; silinemez, yayından kaldırılabilir. Altlık ve talep formu onu kimlikle bulur. *(spec `0017`.)* |
| **Serbest Sayfa** | `ContentPage` (`SystemKey` boş) | Galerinin açtığı içerik sayfası. Altlıkta görünmez; yalnız doğrudan bağlantıyla erişilir ve kalıcı olarak silinebilir. *(spec `0017`.)* |
| **SSS Girdisi** | `FaqEntry` | Tek bir soru–cevap birimi. Metin ve yayın durumu dil başına, sırası tek ve globaldir; o dilde yayındaki girdiler `faq` sayfasının altında gösterilir. *(spec `0017`.)* |
| **Yayınlanmış Metin Sürümü** | `PrivacyNoticeVersion` | KVKK aydınlatma metninin bir dilde yayına girdiği andaki değişmez kopyası (dil, başlık, gövde, kayda geçtiği an). Talep, bırakıldığı anda yayında olan sürüme bağlanır; sürüm silinmez ve düzenlenmez. *(spec `0019`.)* |
| **Eski Slug** | `PageOldSlug` | Yayındaki bir dilde değiştirilen slug'ın kaydı. O dilde başka sayfaya verilemez ve eski adres güncel adrese `301` ile yönlenir. *(spec `0017`.)* |

### Bildirim

| Terim | Kod karşılığı | Tanım |
|---|---|---|
| **Bildirim Şablonu** | `NotificationTemplate` | (anahtar, locale) çifti başına konu + gövde. Çeviri verisidir; kodda metin durmaz. |
| **Gönderim Kaydı** | `NotificationMessage` | Gönderilecek tek mesaj. Kuyruk satırı VE geçmiş kaydı aynı şeydir; iki tablo tutulmaz. |
| **Gönderim Durumu** | `NotificationStatus` | `Kuyrukta` · `Gönderildi` · `Başarısız` · `KanalYok` |
| **Kanal Yok** | `NoChannel` | Alıcının o kanaldan adresi olmadığı için gönderim HİÇ DENENMEDİ. Bir hata değildir. |
| **Geçici Hata** | `Transient` | Yeniden denemenin düzeltebileceği hata: ağ, zaman aşımı, sağlayıcının `4xx`'i. |
| **Kalıcı Hata** | `Permanent` | Yeniden denemenin düzeltemeyeceği hata: adres reddedildi, şablon yok, sağlayıcının `5xx`'i. |
| **Taşıyıcı** | `INotificationTransport` | Sağlayıcıyla konuşan port. Tekrar denemez; hatanın SINIFINI söyler. |
| **Kurulum Bildirim Adresi** | `SetupNotificationAddress` | Şubenin e-postası yokken galeri bildiriminin gittiği adres. Yapılandırmadan gelir. |
| **Bülten** | `newsletter.*` şablonları | Haftalık yeni araç özeti — **pazarlama** iletisi (L7): yalnız teyit etmiş, etkin aboneye gider; yeni araç yoksa o hafta gitmez (`0018`). |
| **Bülten Aboneliği** | `NewsletterSubscription` | Adres + dil + son durum. Aynı adresin ikinci aboneliği aynı kaydı kullanır; geçmiş İzin Olayı'ndadır. Talep formundaki iletişim izni bülten aboneliği **değildir** (`0018` D3). |
| **Abonelik Durumu** | `SubscriptionStatus` | `Teyit bekliyor` · `Etkin` · `Çıkmış`. Çıkmış kayıt silinmez. |
| **Teyit Bağlantısı** | `ConfirmationTokens` | Süreli, tek kullanımlık; yalnız en son gönderilen geçerli. Açılması teyit değildir — teyit sayfadaki düğmeyle (`0018` D6, D7). |
| **Çıkış Bağlantısı** | `UnsubscribeTokens` | Süresiz, aboneye bağlı, saklanmaz (imzalı); açıldığı anda çıkarır (`0018` D6, D8, D25). |
| **Bülten Dönemi** | `NewsletterPeriod` | Haftanın günü + saat (UTC) olan kesim anı ve o anda işlenen pencere; kaçırılan dönemler tek bültende birleşir. Başlangıç kaydı devreye giriş anıdır (`0018` D13). |
| **Bülten Adayı** | `NewsletterCandidate` | Henüz bir döneme atanmamış, ilk kez yayınlanmış ilan; ilan başına bir kez. Dönem anında Yayında değilse elenir (`0018` D4, D21). |
| **İzin Olayı** | `ConsentEvent` | Bülten aboneliğinin istek, teyit ve çıkış kaydı — zamanı (UTC) ve abonelik kimliği; adres taşımaz, yalnız eklenir (`0018` D27). |

### Teknik ortak terimler

| Terim | Kod karşılığı | Tanım |
|---|---|---|
| **Locale** | `Locale` | Dil + yön + biçimlendirme birimi. `tr`, `ar`, `en`. |
| **Para** | `Money` | Tutar + ISO 4217 kodu + minor unit üssü. Çıplak `decimal` taşınmaz. |
| **Şube Saat Dilimi** | `Branch.TimeZone` | "Açık mı?" hesabının yapıldığı saat dilimi. |

---

## 2. İş Kuralları

Her kural test edilebilir bir ifadedir. Spec'ler bu kurallara atıf yapar.

### 2.1 Araç ve İlan

**A1.** Bir aracın her zaman tam olarak bir **şubesi** vardır. Şubesiz araç durumu yoktur.

**A2.** Bir araç **yayına alınabilmesi** için şu koşulların hepsini sağlar:
- çekirdek alanları dolu (marka, model, yıl, kasa, kilometre, yakıt, vites, renk, şube),
- fiyatı belirlenmiş **veya** açıkça "fiyat sorunuz" işaretli,
- en az **bir** medya varlığı **hazır** durumda,
- aktif alan ayarlarında **zorunlu** işaretli tüm opsiyonel alanları dolu.

**A3.** Yayın durumu geçişleri — başka geçiş yoktur:
```
Taslak   → Yayında | Arşiv
Yayında  → Rezerve | Satıldı | Taslak | Arşiv
Rezerve  → Yayında | Satıldı | Taslak
Satıldı  → Arşiv | Yayında* | Rezerve* | Taslak*
Arşiv    → (terminal)
```

`*` **Yalnız "satışı geri al" geçişiyle ve yalnız Yöneticiye** (spec `0023` / D11, Takım
Yöneticisi (ajan) kararı, 2026-11-18). Geri alma gerekçe ister (10–500 karakter), ilanı
satıştan önceki durumuna döndürür (`Yayında` ya da `Rezerve`; bu kuraldan önce satılmış ve
önceki durumu kayıtlı olmayan ilan `Yayında`ya döner) ve araç bugün vitrine çıkamıyorsa —
şube ataması bekliyor, şubesi kalıcı kapatılmış ya da **A2**'yi artık sağlamıyor —
`Taslak`'a döner; kapalı şubenin "şube ataması bekliyor" bayrağı da o an yazılır (**A8**
satılmış ilanları atladığı için). Yayına alma yolu kullanılmaz: adres, ilk yayın tarihi ve
öne çıkarma anahtarı değişmez. Gerekçe: yanlış bir tıklama satış değildir ve tek çıkışı
arşivleyip aracı yeniden girmek, adresi ve vitrin sırasını kaybettiriyordu.

`Rezerve → Taslak` **2026-10-11'de eklendi** (spec `0012b` / D32, Takım Yöneticisi onayı).
Gerekçe ölçülerek bulundu: **A8** şube kapatıldığında o şubedeki araçların yayından
kalkmasını istiyor, ama yayından kaldırma yalnız `Yayında`dan geçiyordu
(`Listing.Unpublish`). Kapalı şubedeki **rezerve** bir ilan böylece vitrinden düşüyor
(yansıtma "lokasyon ataması bekliyor" aracı göstermiyor) ama durumu `Rezerve` kalıyor ve
tek çıkışı `Satıldı` oluyordu — çıkışı olmayan bir hâl ve A8'in *"sessizce vitrinde
kalmazlar"* amacının tersi. *Elenen alternatif:* işleyicinin `Rezerve → Yayında → Taslak`
zincirini kurması — tek bir nedenden **iki** duyuru üretiyor ve teslimat sıra garantisi
vermediği için (`docs/architecture.md` § 2.C) tüketici diziyi ters sırada görebilir.

`Taslak → Arşiv` **2026-10-11'de eklendi** (spec `0012b` / D10, Takım Yöneticisi onayı).
Gerekçe ölçülerek bulundu: silme bu projede `Arşiv` durumudur (`0010b` § X19) ve şase
tekilliği `Arşiv` kayıtlarını muaf tutuyor (**A5**). İkisi birlikte, yanlış şaseyle açılmış
ve **hiç yayınlanmamış** bir taslağı ne silinebilir ne arşivlenebilir bırakıyordu; o şase
galeri genelinde kalıcı olarak tutuluydu. A5'in muafiyeti yanlış kaydın emekliye
ayrılabilmesi için vardır ve çıkışı olmayan bir muafiyet kâğıt üstünde kalır.

**A4.** `Satıldı` **ticari olarak terminaldir**: araç yayına alma yoluyla yeniden yayına
alınamaz. Yanlış işaretleme **Yöneticinin gerekçeli geri almasıyla** düzeltilir (A3, `*`);
geri alma kayda geçer ve satış geçmişi silinmez, üstüne "geri alındı" yazılır. Aynı fiziksel
araç **gerçekten** geri alınırsa yine **yeni bir araç kaydı** açılır; eskisi arşivde kalır.
(Gerekçe: satış geçmişi ve fiyat geçmişi bozulmaz. Geri alma kuralı spec `0023` / D1, D11,
2026-11-18.)

**A5.** Şase numarası galeri genelinde **tekildir**, ancak `Arşiv` durumundaki kayıtlar bu
tekillik kontrolünden muaftır (A4'ün sonucu).

**A6.** Fiyat değişikliği **fiyat geçmişine** yazılır. Fiyat geçmişi silinemez ve
düzeltilemez; yanlış giriş yeni bir kayıtla düzeltilir.

**A7.** Aracın şubesi değiştiğinde `VehicleRelocated` olayı yayılır. Transfer tek adımlıdır;
onay akışı yoktur.

**A8.** Şube kapatıldığında (`BranchDeactivated`) o şubedeki araçlar **yayından kaldırılır**
ve "lokasyon ataması bekliyor" durumuna geçer. Sessizce vitrinde kalmazlar.

### 2.2 Alan Ayarları

**F1.** Bir alanın kapatılması **veriyi silmez**. Alan geri açıldığında eski değerler görünür.

**F2.** Bir alan "zorunlu" yapıldığında, o alanı boş olan **mevcut** araçlar geçersiz sayılmaz
ve düzenlemeye kapanmaz. "Eksik bilgi" olarak işaretlenirler. Zorunluluk yalnızca o andan
sonraki kayıt ve düzenlemelere uygulanır.

**F3.** `Gizli` işaretli bir alan public API yanıtında **hiç bulunmaz** (null olarak da gelmez).

**F4.** Çekirdek alanlar kapatılamaz. Şase, plaka ve iç notlar her zaman gizlidir.

**F5.** Alan listesi koddadır. Kullanıcı yeni alan tanımlayamaz.

### 2.3 Rezervasyon *(sipariş kavramının bu projedeki karşılığı)*

**R1.** Rezervasyon yalnızca `Yayında` durumundaki bir araca yapılır.

**R2.** Bir aracın aynı anda **en fazla bir** aktif rezervasyonu olabilir.

**R3.** Rezervasyonun bir **bitiş tarihi** vardır. Tarih geçtiğinde araç otomatik olarak
`Yayında` durumuna döner ve ilgili danışmana bildirim gider.

**R4.** Rezervasyon **ödeme içermez**. Kapora alınıyorsa sistem dışında alınır; sistem
yalnızca "rezerve" bilgisini taşır. *(Online ödeme kapsam dışıdır.)*

**R5.** Rezervasyon iptali *(iade kavramının karşılığı)* aracı `Yayında` durumuna döndürür,
iptal nedenini kaydeder ve ilgili talebi kapatmaz — talep `İletişimde` kalır.

**R6.** Rezerve araç vitrinde **görünmeye devam eder**, "rezerve" rozetiyle ve iletişim
formu kapalı olarak. (Gerekçe: rezervasyon düşerse ilgi kaybedilmez.)

### 2.4 Talep (Lead)

**L1.** Her talep oluşturulurken **`SubmittedLocale`** kaydedilir. Müşteriye giden bildirim
bu dille, danışmana giden bildirim danışmanın diliyle gider.

**L2.** Her talep oluşturulurken, ilgilenilen aracın **anlık görüntüsü** (model adı + fiyat)
kopyalanır. Araç sonradan değişse veya arşivlense bile talep kendi gerçeğini korur.

**L3.** Talep, ilgilenilen aracın **şubesine** bağlanır ve o şubenin danışmanlarına yönlendirilir.
Araçsız talep (genel iletişim) galeri geneline düşer.

**L4.** Talep durumu geçişleri:
```
Yeni → Atandı → İletişimde → Sonuçlandı
```
Geri dönüş yalnızca `Sonuçlandı → İletişimde` yönünde ve nedenle mümkündür.

**L5.** Bir personel pasifleştirildiğinde (`StaffDeactivated`) açık talepleri
**otomatik olarak** yeniden atanır. Sahipsiz açık talep bırakılmaz.

**L6.** Talep kaydı **silinmez**. KVKK silme talebinde kişisel alanlar anonimleştirilir,
kayıt ve istatistik korunur. Anonimleştirme yalnız Yönetici tarafından yapılır, kimin ve ne
zaman yaptığı kayıtta kalır, geri alınamaz.

**L7.** İletişim izni (`ConsentGiven`) talep anında kaydedilir. İzin yoksa pazarlama
bildirimi gönderilmez; yalnızca talebin kendisine dair işlemsel bildirim gönderilir.

**L8.** Talep, bırakıldığı dilde ve kaydedildiği anda yayında olan KVKK aydınlatma metni
sürümüne bağlanır; metin o dilde yayında değilse bu da kaydedilir. Bağ izinden bağımsızdır,
sonradan değişmez ve anonimleştirmede korunur. Bu kural gelmeden önceki talepler 'kayıt
tutulmuyordu' durumundadır. *(spec `0019`.)*

### 2.5 Personel ve Kimlik

**S1.** Galeride her zaman **en az bir aktif Yönetici** bulunur. Son aktif Yönetici
pasifleştirilemez ve rolü düşürülemez. *(**B5**'in kimlik tarafındaki karşılığıdır: son
aktif şube kapatılamazsa, son aktif Yönetici de düşürülemez — aksi hâlde galeri
yönetilemez hâle gelir.)*
**"Aktif" durumu aktif olmak demektir**; geçici kilitlenme aktifliği etkilemez. Bir
Yönetici kendi hesabını pasifleştirebilir ve kendi rolünü düşürebilir — son aktif
Yönetici olmadığı sürece.

**S2.** Giriş kimliği **kültüre duyarsız** biçimde küçük harfe normalize edilerek
saklanır; tekillik bu normalize değer üzerinden kurulur. *(Türkçe collation altında
`lower()` `I → ı` üretir; bedeli bir liste hatası değil, iki kişinin aynı hesaba
düşmesidir — Yasak Listesi 27.)*

**S3.** Başarısız her giriş denemesi **ayırt edilemez** bir karşılık üretir: kimliğin
kayıtlı olup olmadığı, parolanın yanlış olduğu, hesabın pasif olduğu veya hesabın
kilitli olduğu bilgisi sızmaz. Ayırt edilemezlik **tüm yanıt yüzeyinde** geçerlidir —
kilitlenme kanalı dâhil.

**S4.** Hesabın durumu ve rolü **her istekte kaynaktan** doğrulanır. Pasifleştirme, rol
değişikliği ve parola değişikliği bir sonraki istekte etkilidir; oturumun kalan süresi
bunu geciktiremez.

**S5.** Parola değiştiğinde o personelin **tüm** oturumları geçersizleşir. Çıkış ise
yalnızca **o cihazın** oturumunu kapatır.

### 2.6 Takas

**T1.** Takas bir **talep tipidir**, ayrı bir varlık değildir. Müşterinin aracı
`VehicleReference` sözlüğünden seçilir; galerinin stoğuna girmez.

**T2.** Takas talebinde **değerleme yapılmaz**. Sistem fiyat önermez; danışman iletişime geçer.

**T3.** Takasa konu araç galeriye alınırsa, bu **ayrı bir araç kaydı** olarak elle açılır.
Talepten araç kaydına otomatik dönüşüm yoktur.

### 2.7 Kampanya *(kupon kavramının bu projedeki karşılığı)*

**K1.** Kampanya bir **duyurudur**, hesaplanan bir indirim değildir. Fiyatı değiştirmez.

**K2.** Kampanyanın başlangıç ve bitiş tarihi vardır; süresi dolan kampanya otomatik olarak
vitrinden düşer.

**K3.** Kampanya metni **locale başına** yayınlanır. Bir dilde yayınlanmamış kampanya o dilde
görünmez — boş kutu gösterilmez.

**K4.** Kampanya bir veya birden çok araca bağlanabilir. Bağlı araç yayından kalktığında
kampanya o araç için otomatik geçersizleşir.

**K5.** İndirim uygulanacaksa **fiyat düşürülür** (ve fiyat geçmişine yazılır, A6).
Sistemde "indirim kodu", "kupon" veya hesaplanan indirim mekanizması yoktur.

### 2.8 Şube ve Çalışma Saatleri

**B1.** Bir şubenin çalışma programı **gün başına 0..N zaman aralığı** taşır.
Tek açılış/kapanış varsayımı yapılmaz (çift mesai yaygındır).

**B2.** Kapalı gün = o gün için zaman aralığı tanımlanmamış gündür. Hafta sonunun hangi
günler olduğu **veriden** okunur, koddan değil.

**B3.** Tarih aralıklı istisna programı (Ramazan, bayram, geçici kapanış) haftalık programı
ezer.

**B4.** "Şu an açık mı?" her zaman **şubenin kendi saat diliminde** hesaplanır.

**B5.** Bir galerinin en az bir şubesi vardır. Son aktif şube kapatılamaz.

### 2.9 Para ve Fiyat

**P1.** Tüm para ve yüzde alanları `decimal`'dir. `double`/`float` kullanılmaz.

**P2.** Para `Money` ile taşınır: tutar + ISO 4217 kodu + minor unit üssü.
KWD/BHD/JOD/OMR **üç ondalıklıdır**; saklama `decimal(19,4)`.

**P3.** Para birimi kurulum başına sabittir ve panelden değiştirilemez.

**P4.** "Fiyat sorunuz" ayrı bir durumdur, `0` değildir. Fiyatı olmayan araç sıralamada
fiyat filtresine takılmaz.

---

### 2.10 Medya

**M1.** Bir medya varlığının **işleme durumu** vardır ve geçişler şunlardır — başka geçiş
yoktur:
```
Yüklendi   → İşleniyor
İşleniyor  → Hazır
İşleniyor  → Başarısız
Başarısız  → Yüklendi        (AÇIK bir tekrar deneme komutuyla; otomatik değil)
Hazır      → (terminal)
```

**`Başarısız` terminal DEĞİLDİR.** Tekrar deneme ayrı bir komutla tetiklenir ve **aynı
varlık kimliğini korur** — yeni bir kimlik, `VehicleCatalog`'un tuttuğu referansı öksüz
bırakır. Otomatik tekrar bilinçli olarak yok: `0009`'un kaçan hatası otomatik tekrarın
kuyruğu sessizce tıkamasıydı.

**M2.** **Medya sahipsizdir.** Bir varlığın hangi araca ait olduğu `Media`'da tutulmaz;
`VehicleCatalog`'un sıralı medya listesinde durur.

**M3.** Yalnız **`Hazır`** durumdaki varlık A2'nin yayın şartını karşılar. `İşleniyor` bir
varlık aracı yayına yetiştirmez.

---

## 3. Terim Tuzakları

Yanlış kullanım dosyayı ve kafa karışıklığını çoğaltır:

| Yanlış | Doğru | Neden |
|---|---|---|
| "ilan eklemek" (araç kaydı için) | **araç eklemek** | Araç fiziksel, ilan yayınsal gerçektir. |
| "kullanıcı" (ziyaretçi için) | **ziyaretçi** / **personel** | Sistemde kullanıcı = personeldir; public üyelik yoktur. |
| "bayi" (şube için) | **şube** | "Bayi" franchise çağrıştırır; öyle bir kavram yok. |
| "kiracı" / `TenantId` | **galeri** / `BranchId` | Kurulum = galeri. Kiracı kavramı yoktur. |
| "sipariş" | **rezervasyon** | Sipariş/ödeme akışı yoktur. |
| "kupon" / "indirim kodu" | **kampanya** | Hesaplanan indirim mekanizması yoktur. |
| "iade" | **rezervasyon iptali** | Para iadesi yoktur. |
| "müşteri hesabı" | **talep** | Kimlik değil, ilgi kaydı tutulur. |
