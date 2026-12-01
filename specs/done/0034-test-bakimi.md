# 0034 — Test bakımı: CI kırılganları ve iz bırakan kırmızı

| | |
|---|---|
| **Durum** | Tamamlandı (2026-12-01) — kararlar ve kriterler #164 → `d11d1ec`, uygulama #165 → `d22ebb9` |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | Yalnız testler ve CI: `frontend/e2e/*` (8 dosya), `frontend/playwright.config.ts`, `.github/workflows/ci.yml` (e2e işi), `frontend/scripts/check-doc-comments.mjs`, yeni `frontend/src/test/setup.ts` (vitest kurulumu, B5), yeni `frontend/scripts/e2e-yapit-maskele.mjs` (D12), iki vitest dosyası, `tests/VehicleCatalog.Tests` (ilan adresi kuran testler), `tests/Architecture.Tests/YorumKapisiTests.cs`. Üretim koduna tek dokunuş bir **yorum** satırı (D9). |
| **Bağımlı spec'ler** | `0001` (AC-2, AC-21) · `0012c` (AC-38, AC-41) · `0017` (AC-31) · `0028` (AC-32..37) · `frontend-003` (AC-23) · `0029` (B7, AC-9 civarı focus) · `0012a/b/c`, `0013`, `0026` (yorum kusuru) · `0029` PR #148 (aday 10) |
| **Karar bekliyor** | yok — SS1 sahip kararı (2026-12-01); D1–D11 Proje Yöneticisi kararı (2026-12-01); şartlar (a)–(d) D7, D8, D9, D10 ve D12'de. CLARIFY B1–B12 Proje Yöneticisi kararı (2026-12-01). |

> **Kaynak:** sahip kararı (2026-11-30): "test bakımı en sona" — 0032 ve 0033 bitti. Proje Yöneticisi 11
> aday verdi ve her birinin **kodda ve CI geçmişinde doğrulanmasını, yeniden üretilmezse düşürülmesini**
> istedi. Doğrulama 0de4b09 üzerinde yapıldı: 2026-10-11'den bu yana 416 CI koşusunun başarısız ya da
> yeniden koşulan 39'u tarandı, vitest yük altında yerelde koşturuldu. Sonuç tablosu § Context'te.
>
> **Sahibin cevabı (sahip kararı, 2026-12-01):** SS1 → (a). Aday 10 ayrı küçük bir hata kartına gider;
> bu kart ürün davranışına dokunmaz (X1).
>
> **Proje Yöneticisi kararı (2026-12-01):** D1–D11 onaylandı, dört ek şartla:
> - **(a)** Depo public. Yüklenen yapıtta (iz, HTML rapor, `host.log`) hiçbir CI sırrı, TOTP tohumu ya da
>   oturum çerezi bulunmaz. Pozitif kontrol olarak `host.log`'a sahte bir sır dizesi konur ve tarama
>   kırmızı verir; eşi temiz yapıttır ve yeşil verir. Gerekirse `host.log` yüklemeden önce maskelenir.
>   → **D12**, AC-33..36.
> - **(b)** D9 (A)'nın canlı ihlali (`VehicleAdminQueries.cs:332`) bu kartta düzeltilir. 004c44c'nin
>   yeniden oynatılması zorunlu: kapı o commit'te kırmızı verir. → D9, AC-37, AC-38.
> - **(c)** D8'in fikstür kendi-testi CI'da koşar. Katalog 21 sabotaj biçimini (CLARIFY B10 ile 22) ve her birinin temiz eşini
>   taşır. → D8, § Sabotaj katalogları, AC-39.
> - **(d)** D10'un üç yeşil CI koşusu yalnız **aynı head sha** için sayılır. Run kimlikleri PR'a yazılır.
>   → D10, AC-30.
>
> **CLARIFY (QA 1, @dfc1fef; Proje Yöneticisi kararı, 2026-12-01):** 12 bulgu (0 engelleyici / 6 önemli / 6
> küçük); hepsi QA 1'in önerdiği yönde işlendi:
> - **B1** D8 yorum aralıklarıyla yürür; kural yalnız satır başında açılan yorumlara uygulanır; 5 yanlış
>   pozitif fikstürü eklendi.
> - **B2** D5: çözümleyicinin varsayılan adı örnek başına benzersiz; AC-16'ya DB ölçüsü; AC-17 komut
>   yolundan da.
> - **B3** D12'ye iki anahtar, biriken çerezler, başlık adına göre yapısal maskeleme; AC-36 gerçek
>   girişle de.
> - **B4** D12'de aranan biçimler ve açılan arşivler. Raporun gömülü zip'i ölçüldü: var (D12).
> - **B5** Yeni `src/test/setup.ts`; AC-31 `frontend/src`'yi de kapsar.
> - **B6** AC-4'ün gecikme yeri.
> - **B7** `arac-kaydi`'nin bölgesi ve D11'e madde.
> - **B8** D6 kanıtları deterministik; R10'a istisna yok.
> - **B9** D9 (B)'ye "var" kümesi, geçmiş üzerinde yeniden oynatma, taban `github.base_ref`.
> - **B10** 22. biçim ve kural genişlemesi.
> - **B11** Yükleme yolu yalnız D12'nin klasörü, `${{ runner.temp }}` ile.
> - **B12** D5'in sayısı (12 çağrı / 11 dosya).
>
> Proje Yöneticisi'nin sorusu: `SubeFormuDogrulama.test.tsx:89` kapsamda mı? **Evet**: D6'nın ikinci
> maddesi ve AC-14.

---

## Intent

Galeri ekibi her iş teslim edildiğinde otomatik kontrollerin yeşil yanmasını bekliyor. Bugün bu
kontroller bazen işle hiç ilgisi olmayan bir yerden kırmızı yanıyor; kontrol yeniden çalıştırılınca
yeşile dönüyor ve ekip her seferinde "bu gerçek mi?" diye vakit kaybediyor. Kırmızı yandığında da
neyin ters gittiğini gösteren kayıt saklanmıyor, bu yüzden nedeni sonradan bulunamıyor. Bu iş
bittiğinde bilinen kırılgan kontroller kendi verisini kendisi kurar ve başka kontrollere bağlı olmaz,
kırmızı yanan her uçtan uca kontrol nedenini gösteren bir kayıt bırakır, iki yazım denetimi de
kaçırdıklarını ve yanlış alarmlarını bırakmış olur. Ürünün davranışı değişmez.

---

## Requirements

- **R1.** Bir testin "şu metin yok" iddiası, ölçtüğü bölgeye daraltılır. Sayfanın başka testlerden
  gelen verisi (ör. kilometre) iddiayı kırmızıya çeviremez.
- **R2.** İki sekmeli çakışma testi, ikinci sekmenin verisi yüklenmeden kayda geçmez.
- **R3.** Sıralama testi beklediği sırayı sayfanın kendi yanıtından alır. Paralel bir testin açtığı şube
  sonucu değiştirmez.
- **R4.** Vitrinin ilk sayfasında belirli bir ilan türü arayan testler o ilanı kendileri kurar. Birikmiş
  veriyle de yeşil kalırlar.
- **R5.** Paylaşılan veritabanına ilan yazan backend testleri çakışmayan ilan adresi üretir.
- **R6.** Bir etkinin (abonelik, odak) sonucunu ölçen vitest iddiaları o etkiyi bekler. Yük altında
  kırmızı vermezler.
- **R7.** CI'ın uçtan uca işi kırmızı yandığında Playwright izi, ekran görüntüsü, HTML raporu ve Host
  günlüğü yapıt olarak yüklenir. Yeşil koşu yapıt yüklemez.
- **R8.** Doküman yorumu denetimi (`check:comments`) dizedeki glob'u yorum sanmaz. Yorumu erken kapatan
  bütün biçimleri ve bütün betik dosyalarını görür.
- **R9.** C# yorum kapısı, bir üyenin yorumu ile üyenin arasına başka bir üye eklenmesini yakalar.
  Eklenen üyenin kendi yorumu olmasa da yakalar.
- **R10.** Bu kartta düzeltilen her kırılganın "artık kırılgan değil" kanıtı iki parçalıdır: eski hâli
  kırmızıya çeviren deterministik bir koşul, yeni hâlin aynı koşulda yeşil kalması.

---

## Constraints

### Uyulması zorunlu

- **C1.** Ürün davranışı değişmez. HTTP durum kodu, `errorCode`, ekran metni, sıra ve API şekli aynı
  kalır. `src/` altında yalnız D9'un bir yorum satırı değişir. `frontend/src/` altında yalnız test
  dosyaları ve yeni `src/test/setup.ts` değişir *(CLARIFY B5)*.
- **C2.** Duvar saati oranıyla test yazılmaz (0029 AC-58 iki kez CI kırdı). Süre gerekiyorsa mutlak sınır
  kullanılır; bu kartta süre ölçüsü yok.
- **C3.** Her "yok" ölçüsünün bir "var" eşi vardır: aynı iddia, kusur bilerek konduğunda kırmızı
  verir (pozitif kontrol).
- **C4.** Her kapı (D8 ve D9) en az 20 olağan sabotaj biçimiyle ölçülür. Sabotaj dosyaları kapının
  kapsadığı ama projenin derlemediği bir klasöre konur, sonra silinir (`kapi-sabotaj-kumesiyle-dogrulanir`).
- **C5.** `retries` 0 kalır. Kırılganı yeniden denemeyle gizlemek bu kartın amacına ters.
- **C6.** Yüklenen yapıtlar yalnız koşu başına üretilen sahte değerler taşır. Parola CI'da her koşuda
  `openssl` ile üretiliyor (`ci.yml:305`), harita anahtarı sahte (`e2e-sahte-anahtar`). Depo public
  olduğu için bu bilinçli bir kabul; saklama 7 gün.
- **C7.** `docs/evidence/` değişmez. CI'ın "Kanıt dosyaları değişmedi mi?" adımı yeşil kalır.

### KAPSAM DIŞI

- **X1.** Aday 10'un sırası (araç güncellemede isteğe bağlı değer kuralının veritabanı okumasından sonra
  koşması) — *neden:* düzeltmek dış davranışı değiştirir: bugün 404 dönen bir istek 422'ye,
  `vin_immutable` dönen bir istek `text.invalid_characters`'a döner. Bu C1'i bozar. **Sahip kararı
  (2026-12-01), SS1 (a):** ayrı küçük bir hata kartına gider; bu kartta karakterizasyon testi de yazılmaz.
- **X2.** Ayrı bir "adı yakalanmayan vitest kırmızısı" işi — *neden:* yeniden üretilmedi. Tarama
  yapılan 37 başarısız CI koşusunda adsız ya da "Unhandled Errors" kırmızı yok. Yük altında 9 tam koşuda
  çıkan iki kırmızının ikisi de adıyla basıldı (FavoriDugmesi AC-23). Kaynağı "adı not edilmedi" (PR
  #156); D6 bu kırmızının kendisini düzeltir.
- **X3.** Üretimde ilan adresinin 24 bitlik soneki — *neden:* aynı model ve yılda birikmeyle büyüyen,
  galeri ölçeğinde düşük bir risk. Davranış değişikliği olur (C1).
- **X4.** TypeScript'te yorum-üye yer değiştirmesi (0021, `catalog.ts`) — *neden:* C# kapısının
  yöntemi (Roslyn trivia) TypeScript'e taşınmaz. Ayrı bir araç ister ve bir kez görüldü.
- **X5.** Yeni bir "e2e'de gövde genelinde negatif iddia" kapısı — *neden:* beş yerin hepsi bu kartta
  daraltılıyor (D1) ve kural `docs/testing.md`'ye yazılıyor. Kapı ancak kusur geri dönerse kurulur.
- **X6.** CI'da yeniden deneme, sharding ya da işçi sayısı değişikliği — *neden:* kırılganın kökü
  veride, paralellikte değil (D3 hariç). D3 tek dosyalık çözümle kapanıyor.
- **X7.** Çözülmüş geçmiş kırmızılar: 0029/AC-58 (oran, #151 ile mutlak sınıra geçti), 0029/AC-67
  (arka plan sorgusu, #153 iz süzgeci), 0032/D25 (1 µs yuvarlama, PR içinde düzeltildi), 0018
  (zaman hassasiyeti), 0009/AC-27/28 ve 0003/AC-35 (geliştirme dalında gerçek kusur) — *neden:*
  bugünkü kodda kökleri yok, taramada main'de tekrarlamadılar.

---

## Context

### Doğrulama sonucu (11 aday)

| # | Aday | Sonuç | Kanıt |
|---|---|---|---|
| 1 | `toplu-eylem.spec.ts:114` "409" ↔ km | **Doğrulandı**, aynı sınıf 4 yerde daha | CI 45811944584, 46054427280, 46065571653 (gövdede `98.409 km`, `79.409 km`, `90.409 km`) |
| 2 | `icerik.spec.ts:487/507` 0017/AC-31 | **Doğrulandı** (kök neden kodla tutarlı hipotez, D2 deterministik ölçer) | CI 46065571653 a2, 46279360661, 46422369976 (main); hepsi `[masaustu]`, `:507` `content-conflict` bulunamadı |
| 3 | 0012c/AC-41 slug çakışması | **Doğrulandı**; kök neden paralellik değil, rastgelelik + birikme | CI 46054427280 a1: `23505 … ux_listings_slug` |
| 4 | `iletisim.spec.ts:229` | **Doğrulandı**, yalnız yerelde | PR #152 gövdesi; CI'da görülmedi |
| 5 | `evidence.spec.ts:45` kirli yığın | **Doğrulandı** — 6 ile **aynı test** | PR #152, PR #162 |
| 6 | 0001/AC-21 kirli DB | **= 5** | aynı |
| 7 | vitest adsız kırmızı / FavoriDugmesi | **FavoriDugmesi doğrulandı ve yük altında yeniden üretildi**; "adsız" **yeniden üretilmedi** (X2); aynı sınıftan ikinci yer bulundu | Yük altında 9 tam koşuda 2 kırmızı, ikisi de `FavoriDugmesi.test.tsx:124` |
| 8 | e2e işi iz yüklemiyor | **Doğrulandı** | `playwright.config.ts:33` `trace: 'off'`, `:30` yalnız `list`; e2e işinde (`ci.yml:245-470`) `upload-artifact` yok |
| 9 | `check:comments` glob sezgisi | **Doğrulandı**: 2 yanlış pozitif sınıfı, 4 yanlış negatif sınıfı | PR #145 ("glob'u yorum sanıyor"); fikstürlerle ölçüldü |
| 10 | Araç güncellemede kural sırası | **Doğrulandı ama davranış değişikliği** → X1, SS1 | `UpdateVehicleCommand.cs:134-188` |
| 11 | Yorum-üye arası ekleme | **Doğrulandı**; kapı 2026-10-12'den beri var (`YorumKapisiTests`), ama kör noktası var; bugün bir canlı ihlal | `VehicleAdminQueries.cs:332`; 0012b #60, 0012c 004c44c, 0013, 0026 |

### Ortak zemin

- `playwright.config.ts`: `fullyParallel: false` (`:27`), `retries: 0` (`:29`), `workers` verilmemiş.
  CI'da ubuntu-latest'te 2 işçi koşar. Dosyalar işçiler arasında paralel çalışır; `mobil` ve `masaustu`
  projeleri de aynı anda koşar. Yalnız `ortak-ayar` sonda ve tek işçiyle koşar (`:47`).
  `describe.configure({mode:'serial'})` yalnız dosya içinde sıralar.
- CI her koşuda yığını taze kurar: tek kullanımlık DB ve 200 tohum ilanı (`ci.yml:371-372`). Yerel yığın
  koşular arasında birikir. Aday 4 ve 5 bu yüzden yalnız yerelde görüldü.
- 36 e2e dosyası `Math.random` kullanıyor. Kilometre örnekleri `evidence-0023.spec.ts:116` ve `:158`
  (`90_001 + 2*…` → `90.409`, `98.409` buradan).
- vitest 5.0.1 ve jsdom. Testing Library'nin `asyncUtilTimeout` değeri varsayılan 1000 ms. Bir CI kırmızısı
  (45868654020, `GaleriPaneli.test.tsx:373`) bu sınırı 1026 ms ile aştı.
- `VehicleCatalog.Tests`'in 43 entegrasyon sınıfı tek koleksiyonda sırayla koşuyor, paralel değil.
  `ShowcaseDatabase.ResetAsync` (`ShowcaseDatabase.cs:53`) yalnız `showcase_listings`'i boşaltıyor,
  `listings` koleksiyon boyunca birikir.
- Tuzaklar:
  - Oturum açan e2e testlerini 40 saniyeden sık art arda koşturmak TOTP'yi yeniden kullanır ve hesap
    15 dakika kilitlenir (`e2e-ardisik-kosu-kilitler`). `--repeat-each` ölçüleri yalıtılmış yığında (5181)
    koşar ve önce `login_attempts` okunur.
  - Negatif kanıttan sonra `--no-build` kullanılmaz.
  - Sabotajın gerçekten uygulandığı `git diff` ile doğrulanır.

---

## Verilen kararlar

**D1 — Gövde genelinde negatif iddialar daraltılır (aday 1).** Rakam taşıyan beş iddia ölçtüğü
bölgeye daraltılır:

| Yer | Bugün | Ne olacak |
|---|---|---|
| `toplu-eylem.spec.ts:156` | `locator('body')` içinde `'409'` yok | toplu eylem sonuç kutusu (`kutu` ve `vehicle-bulk-failure`) içinde yok |
| `evidence-0012c.spec.ts:194` | aynı | aynı |
| `evidence-0012c.spec.ts:347` | aynı | aynı |
| `arac-kaydi.spec.ts:129` | aynı | `vehicle-form` kartı *(CLARIFY B7: `vehicle-form-error` `duplicate_vin` için hiç basılmıyor, iddia boşuna yeşil geçerdi)* |
| `evidence-0010a.spec.ts:332` | `'500'` | `vehicle-error` |

- *(CLARIFY B7)* Daraltılan her bölgenin önce **görünür** olduğu doğrulanır (`toBeVisible()`), sonra
  negatif iddia koşar. Var olmayan ya da gizli bir bölgede negatif iddia boşuna yeşil geçer.
- `\b409\b` regex'i çözüm değil: "79.409"da nokta kelime sınırı sayılır.
- Rakam taşımayan iddialar kapsam dışı. `trace-…` ve `listing.invalid_status_transition` gibi değerler
  başka bir testin verisinde geçemez.
- Kural `docs/testing.md`'ye bir cümleyle yazılır.
- *Gerekçe:* üç CI kırmızısının üçü de başka bir dosyanın rastgele kilometresinden geldi. Daraltmak
  iddiayı ürünün sözüne (hata kutusu teknik ayrıntı sızdırmaz) indirger.
- *Bedel:* kutu dışına sızan bir "409" artık görülmez. Kabul ediliyor, çünkü 0012c AC-39 kutuyu
  anlatıyor, sayfanın tamamını değil.

**D2 — İki sekmeli çakışma testi iki sekmenin yüklenmesini bekler (aday 2).**
- Kök neden şu: `ikinci.goto()` load olayında döner. Form verisi bundan sonra `useEffect` içinde çekilir
  (`ContentEditPage.tsx:46-79`).
- İkinci sekmenin GET'i ilk sekmenin kaydından sonra yanıtlanırsa sekme güncel sürümü alır. Kaydı 409
  almaz, uyarı çıkmaz.
- Düzeltme: kayıttan önce `expect(page.locator('#content-tr-title')).toHaveValue('İlk')` ve aynısı
  `ikinci` için.
- *Gerekçe:* test ürünün eşzamanlılık sözünü ölçüyor. Yarışı kendi kurmalı, şansa bırakmamalı.
- *Bedel:* yok. Kök neden yeniden üretilemezse (AC-4'ün eski test kırmızısı çıkmazsa) hipotez çürür;
  kart Proje Yöneticisi'ne döner ve iz yüklemesi (D7) beklenir.

**D3 — Şube sırası sayfanın kendi yanıtından alınır (aday 4).**
- Beklenen sıra `page.waitForResponse('**/api/dealership/gallery*')` ile `goto` aynı anda başlatılarak
  yakalanır. Testin önceden yaptığı ayrı API okuması (`:241`, `:254`) kalkar.
- *Gerekçe:* bu desen 0028'de denendi ("sayfanın kendi yanıtını yakala", 9a616e3). Şube yazan dört
  spec'i tek işçili projeye taşımak koşu süresini uzatırdı.
- *Bedel:* test artık "API ile ekran aynı sırada" diyor, "sıra şu kurala uyuyor" demiyor. Kural
  0028'in Host testlerinde ölçülüyor.

**D4 — Vitrinin ilk sayfası testleri kendi ilanını kurar (aday 5 ve 6).**
- `evidence.spec.ts:45` (0001/AC-21, "Fiyat sorunuz") ve aynı kusuru taşıyan `:6` (0001/AC-2,
  "Rezerve") kendi ilanını panel API'siyle kurar ve yayına alır.
- Sonra benzersiz bir süzgeçle o karta gider. Desen `evidence-0023`'teki `mileageMin=mileageMax`; km
  değeri koşu başına benzersiz üretilir.
- Kart kendi adresiyle (slug) bulunur, sayfadaki herhangi bir kartla değil.
- Kökü: tohumda fiyatı sorulan ilan oranı 1/6 (`ShowcaseSeeder.cs:102`). Varsayılan sıra öne çıkarma
  ağırlığı, sonra yayın zamanı (`ShowcaseOrdering.cs:17-19`). e2e'nin öne çıkardığı ilanlar birikip ilk
  24'ü dolduruyor.
- *Gerekçe:* CI taze DB kurduğu için bunu hiç görmedi, ama yerel ölçüm (QA 2, DEV) üç kez kırmızı
  gördü.
- *Bedel:* evidence görüntüleri yeniden üretilirse içerik değişir. C7 gereği bu kartta yeniden
  üretilmez.

**D5 — İlan adresi kuran backend testleri benzersiz ad kullanır (aday 3).**
- Paylaşılan DB'ye ilan yazan test dosyalarındaki **12 sabit `ListingSlug.Create("…", yıl, id)` çağrısı
  (11 dosya)** *(CLARIFY B12)* tek bir test yardımcısından geçer. Yardımcı her çağrıda artan sayaçlı bir ad
  verir (`$"Test {Interlocked.Increment(ref n)}"`).
- *(CLARIFY B2)* Komut yolu da aynı önek havuzunu besliyor: yayın komutu adresi çözümleyicinin verdiği
  adla kuruyor (`ListingTransitionCommands.cs:207`). `FakeModelNameResolver`'ın varsayılanı
  `"Toyota Corolla"` ve 15 test dosyasında kullanılıyor. Düzeltme: varsayılan ad **örnek başına
  benzersiz** olur (statik sayaç: `$"Model {n}"`). Adı ölçen testler `"Toyota Corolla"`'yı açıkça verir.
- Kök neden: sonek kimliğin son 6 hex karakteri, yani 24 rastgele bit (`ListingSlug.cs:57-59`). Önek
  hep `toyota-corolla-2019-`. Satırlar koleksiyon boyunca birikiyor. N≈300 için çakışma olasılığı
  ≈N²/2²⁵ ≈ %0,3; bu 416 koşuda 1 kırmızıyla tutarlı.
- *Gerekçe:* farklı önek çakışmayı yapısal olarak imkânsız kılar. %0,3'lük bir kırılganı tekrar sayısıyla
  ispatlamak mümkün değil.
- *Bedel:* ad içeriği slug'ı ölçen testler (ör. `toyota-corolla-2019-` önekini bekleyen) adı
  açıkça verir; yardımcı bunlara dokunmaz.
- Domain birim testleri DB'ye yazmadığı için kapsam dışı.

**D6 — Etki sonucu bekleyerek ölçülür (aday 7).**
- `FavoriDugmesi.test.tsx:124`: tıklamadan sonraki zaman uyumlu `getByRole` yerine
  `await screen.findByRole('button', { name: 'Favorilerde' })` gelir. Aynı yerde `aria-pressed` ölçülür.
  - Kök neden: `useSyncExternalStore` aboneliği pasif etkide eklenir (`favorites.ts:110`). Yük altında
    tıklama abonelikten önce gelirse `emit()` (`favorites.ts:87-90`) kimseye ulaşmaz.
- `SubeFormuDogrulama.test.tsx:89`: `document.activeElement` iddiası `waitFor` içine alınır. Odak bir
  `useEffect` içinde veriliyor (`BranchEditPage.tsx:111-115`); önceki `waitFor` yalnız `aria-invalid`'i
  bekliyor.
- Testing Library `asyncUtilTimeout` 3000 ms'ye çıkar. Bu, 45868654020'nin 1026 ms'lik zaman aşımı alt
  türünü kapatır.
- *(CLARIFY B5)* `configure` çağrısı yeni bir `frontend/src/test/setup.ts` dosyasına konur. Bugünkü
  `setupFiles` (`vite.config.ts:37`) `src/shared/i18n/panel.ts`'i gösteriyor; bu bir ürün modülü. Yeni
  dosya o modülü içe aktarır ve `configure`'ü çağırır; `setupFiles` yeni dosyayı gösterir. Ürün modülü
  değişmez.
- *(CLARIFY B8)* Kanıt **deterministiktir**; R10'a istisna yok. Yarış, ölçü dalında ürün kodunda geçici
  olarak zorlanır ve geri alınır:
  - Abonelik `setTimeout` ile geciktirilir. Eski AC-23 kırmızı, yenisi yeşil.
  - Odak etkisi `setTimeout` ile geciktirilir. Eski `SubeFormuDogrulama:89` kırmızı, yenisi yeşil.
  - `asyncUtilTimeout` iki parçalı ölçülür: 1500 ms sonra beliren bir öğeyi bekleyen bir fikstür testi
    eski ayarla kırmızı, yeni ayarla yeşil verir. Hiç belirmeyen bir öğe yeni ayarla da kırmızı verir
    ("var" eşi).
  - Yük altındaki A/B ölçüsü (AC-12, AC-13) ek kanıt olarak kalır.
- *Gerekçe:* A/B ölçüsünde özgün gövde 4 turun 2'sinde kırmızı verdi, düzeltilmiş gövde 600 tekrarda 0.
  Ama istatistiksel ölçü tek başına R10'u karşılamaz.
- *Bedel:* gerçekten asılı kalan bir bekleme 2 saniye geç düşer.

**D7 — e2e kırmızısı iz bırakır (aday 8).**
- `playwright.config.ts`:
  - `trace: 'retain-on-failure'`
  - `screenshot: 'only-on-failure'`
  - CI'da `reporter: [['list'], ['html', { open: 'never' }]]`; yerelde `list` kalır.
- `ci.yml` e2e işi: "E2E testleri" adımından sonra `if: failure()` ile önce D12'nin maskeleme adımı,
  sonra `actions/upload-artifact@v4`.
  - *(CLARIFY B11)* Yol **yalnız** D12'nin maskelenmiş çalışma klasörüdür:
    `${{ runner.temp }}/e2e-yapit-maskeli/`. Özgün `test-results/`, `playwright-report/` ve `host.log`
    yüklenmez.
  - `$RUNNER_TEMP` yazılmaz. `with:` girdileri kabuktan geçmediği için kabuk değişkeni genişlemez;
    `${{ runner.temp }}` ifadesi adım koşmadan iş akışı motorunda çözülür. AC-19 yapıtta `host.log`'un
    bulunduğunu ölçerek bunu doğrular.
  - `retention-days: 7`.
  - Ad: `e2e-kirmizi-${{ github.run_attempt }}`, böylece yeniden koşu ilkini ezmez.
- *Gerekçe:* aday 2'nin kökü bu yüzden doğrudan ölçülemedi ("error-context runner'da kaldı", PR #145).
- Yükleme ancak D12'nin maskeleme ve taramasından sonra yapılır; yüklenen dosyalar maskelenmiş kopyadır.
- *Bedel:* yapıt public. D12'den geçmiş olsa da ekran görüntüleri ikilidir ve taranmaz (D12 Bedel).

**D8 — `check:comments` TypeScript'in kendi tarayıcısıyla çalışır (aday 9).**
- Bugünkü kural (`check-doc-comments.mjs:25-44`): satırda `/**` geçerse, dizede bile olsa, "yorum"
  açılır; yorum içinde `**/` geçen satır işaretlenir.
- Yeni hâl *(CLARIFY B1)*: `ts.createSourceFile` ile dosya ayrıştırılır, belirteçler yürünür ve yorumlar
  `ts.getLeadingCommentRanges`/`getTrailingCommentRanges` ile okunur. Ham `createScanner` regex, şablon ve
  JSX bağlamını bilmez; bugün 35 dosyadaki 90 JSX `{/* */}` satırını işaretlerdi.
- Kural **yalnız satır başında açılan** blok yorumlara uygulanır (açılıştan önce satırda yalnız boşluk
  var). JSX içindeki `{/* … */}` ve satır içi `a /* not */ + b` kapsam dışı. İki koşul hata verir:
  1. Kapanıştan (`*/`) sonra **aynı satırda** boşluk dışı metin var.
  2. *(CLARIFY B10)* Kapanış satır sonunda ve sonraki boş olmayan satır `*` ile başlıyor. Bu, JSDoc
     gövdesinin devam ettiği, yorumun erken kapandığı anlamına gelir. Erken kapanmış yorumun kuyruğu tam olarak böyle görünür (`**R4**/**D6** */`'da
  `**D6** */`, `src/*/index.ts`'de `index.ts`). Gerçek ağaçta bu kalıbın meşru bir kullanımı çıkarsa
  AC-24 onu gösterir ve istisna dosya:satır listesiyle kapıya yazılır, desenle
  değil.
- Kapsam `src/`, `e2e/`, `scripts/` ve kök yapılandırma dosyalarına genişler. Uzantılar `.ts`, `.tsx`,
  `.js`, `.mjs`, `.cjs`.
- Kapı bir fikstür kendi-testiyle gelir ve CI'da koşar (`npm run check:comments:self`).
- Yanlış pozitif fikstürleri *(CLARIFY B1)* yeşil geçer:
  1. JSX yorumu `{/* not */}`.
  2. JSX metninde kesme işareti (`<p>Galeri'nin …</p>`).
  3. Regex içinde `/\*/`.
  4. Şablon dizesinde `` `/** ${x} */` ``.
  5. Satır içi yorum `a /* not */ + b`.
- *Gerekçe:* bugünkü kapının `.ts` yanlış negatiflerinin çoğunu `tsc` de yakalıyor; kapının asıl değeri
  açık hata iletisi. Yanlış pozitif ise PR #145'te gerçek zaman kaybettirdi.
- *Bedel:* `typescript` paketine betik bağımlılığı (zaten devDependency).

**D9 — Yorum kapısı ekleme kusurunu yapısal olarak yakalar (aday 11).** Mevcut `YorumKapisiTests`
korunur ve iki parçaya genişler.

- **(A) Sözdizimi kuralları:** Roslyn `DocumentationCommentTriviaSyntax` ile `src/` ve `tests/` taranır.
  1. Bir üyede en çok bir `<summary>`.
  2. `<summary>`/`<remarks>` dışında üst düzey `<para>` yok.
  3. Doküman yorumu yalnız üye bildiriminde ya da konumsal kayıt parametresinde.
  4. Yorum ile üye arasında boş satır yok.
  5. `<param name>` üyenin bir parametresini adlandırır.
- **(B) Değişiklik kuralı:** yalnız `pull_request` olaylarında koşan bir CI adımı.
  `git diff origin/${{ github.base_ref }}...HEAD` içinde *(CLARIFY B9: taban `github.base_ref`; adım
  tabanı derinlik ile getirir)*, üstü değişmemiş bir `///` ya da `//` satırı, altı değişmemiş bir
  üye bildirimi olan ve üye bildirimi içeren eklenmiş satır bloğu hata verir. Bu, kusurun kendisidir;
  eklenen üyenin yorumu olsa da olmasa da yakalanır.
  - Yalnız **üyeye bitişik** yorum sayılır: taban sürümde yorum bloğu ile üye arasında boş satır yoksa.
    Arkasında boş satır olan bölüm başlığı yorumu (`// Okumalar`) üyeye bağlı değildir.
  - **Diff kaydırması** (slider) hesaba katılır. Yorumlu yeni bir üye yorumlu eski bir üyenin önüne
    eklendiğinde git eklenmiş bloğu bir yorum bloğu kaydırarak gösterebilir. Bu durumda eklenmiş blok
    hizalanabildiği her konumda denenir; kusursuz bir hizalama varsa hata verilmez.
  - "Var" kümesi *(CLARIFY B9)* yeşil kalır: kaydırmalı ekleme, bölüm başlığının altına üye ekleme ve
    bir üyenin yorumuyla birlikte iki üye arasına taşınması.
  - *(CLARIFY B9)* (B), main'in 2026-10-12'den bu yana commit'leri üzerinde ardışık yeniden oynatılır.
    Yalnız bilinen kusurlar işaretlenir. Her işaret PR'da commit'iyle ve sınıfıyla listelenir.
    Bilinmeyen bir işaret ya gerçek kusurdur ve raporlanır, ya da yanlış pozitiftir ve kural
    düzeltilir.
- Canlı ihlal düzeltilir: `VehicleAdminQueries.cs:332`'deki `</summary>` sonrası `<para>` summary'nin
  içine taşınır. Yalnız yorum değişir (C1). *(PM şartı (b):* (A) 0de4b09'da bu satır için kırmızı,
  düzeltmeden sonra yeşil verir; AC-38.)
- **004c44c'nin yeniden oynatılması zorunludur** *(PM şartı (b))*. (A) o commit'in ağacında
  `CatalogProblems`'in özetinin `BulkListingBody`'nin üstünde yığıldığı yer için kırmızı verir
  (AC-37). (B) aynı commit'in diff'inde kırmızı verir (AC-27).
- *Gerekçe:* bugünkü kapının kör noktası, eklenen üyenin yorumsuz olduğu durum: eski yorum tek
  `<summary>` sayısıyla yeni üyeye geçer ve kapı yeşil kalır. Derleyici yolu (`GenerateDocumentationFile`)
  denendi: CS1587, CS1570 ve CS1573 türünden 23 uyarı verdi ve çoğu bu deponun bilinçli kalıbı (konumsal
  kayıt parametresine `///`). Kapı olarak çok gürültülü.
- *Bedel:*
  - (B) bir diff tabanı ister ve dosyanın baştan yazıldığı değişikliği görmez.
  - (B) yalnız `//` ve `///` satır yorumlarını görür: sahibi `/* … */` ya da `/** … */` blok yorumu taşıyan
    üyenin araya eklemesi işaretlenmez (QA 2 gürültü 1).
  - Karışık parçada (yorum düzenlenip araya üye eklenince) sahip yeni bir `///` yorumu almışsa değişiklik
    yeşildir: "yeni üye kendi özetiyle, sahip düzenlenmiş özetiyle" (V7, 4f8edb4) ile "sahibin özeti yeni üyeye
    geçti, sahip başka bir özet aldı" metinden ayırt edilemez. Kırmızı olan, sahibe yalnız `//` notunun kaldığı
    biçimdir (QA 2 BULGU-7, K1).
  - Aynı sınırın `//` ikizi: tabanda sahibin yalnız `//` notu varsa ve sahip yeni bir `//` notu alırsa
    değişiklik yeşildir (K1b, K1e); V9'dan metinden ayırt edilemez (QA 2 son kontrol gürültüsü, PM kapanışta ekledi).
  - Hiçbir parça bir yorumun anlamının üyesine uyup uymadığını ölçmez. Bu yapısal olarak karar
    verilemez (§ Ölçülemeyen).

**D10 — Kanıt CI'da da alınır.** PR head'inde CI'ın tamamı üç kez (ilk koşu ve iki yeniden koşu) yeşil
geçer. *(PM şartı (d):)* Üç deneme yalnız **aynı head sha** için sayılır. Head değişirse sayım sıfırlanır.
Run kimlikleri ve sha PR'a yazılır. Yerel `--repeat-each` ölçüleri buna ek, onun yerine geçmez.

**D11 — Kural yeri.** D1, D2 ve D4'ün ortak dersi `docs/testing.md`'ye üç maddeyle yazılır:
- Negatif iddia bölgeye daraltılır ve bölgenin önce görünür olduğu doğrulanır *(CLARIFY B7)*.
- İki istemcili test iki istemcinin yüklenmesini bekler.
- Sayfanın ilk sayfasına dayanan test verisini kendi kurar.

Mimari karar yok; Karar Defteri değişmez.

**D12 — Yapıt yüklenmeden önce maskelenir ve taranır** *(PM şartı (a))*.
- Neden gerekli: kırmızı bir panel testinin izi, ağ kaydında paylaşılan oturum çerezini ister
  istemez taşır. Çerez, testlerin kullandığı istek başlığındadır ve Playwright'ın iz ayarında ağ
  kaydını dışarıda bırakan bir seçenek yok. Yani yalnız `host.log` değil, iz ve rapor da maskelenmeli.
- **Değer listesi** koşunun kendisinden toplanır, desenle tahmin edilmez:
  1. `SEED_ADMIN_PASSWORD` (koşu başına üretilen kurulum parolası, `ci.yml:305`).
  2. *(CLARIFY B3)* `TWO_FACTOR_KEY` ve `NEWSLETTER_SIGNING_KEY` (`ci.yml:310-316`, `add-mask`'li ama
     yapıtı `add-mask` korumaz).
  3. Kurulum hesabının TOTP tohumu (`giris.ts:30` `SIR_DOSYASI`).
  4. Paylaşılan oturumun çerez değerleri (`giris.ts:57` `OTURUM_DOSYASI`). *(CLARIFY B3)* Oturum dosyası
     tazelenince eski değerler düşer. Bu yüzden `oturumCerezleriniYaz` her yazışta değeri ayrıca
     biriken bir dosyaya (`tmpdir()` altında, yapıt dışında) ekler ve liste o dosyadan okunur.
  5. `YONETICI_PAROLA` (depoda zaten açık, ama parola olduğu için listede).
  6. CI'da tanımlıysa her `secrets.*` değeri. Bugün e2e işi hiç `secrets.*` kullanmıyor; kullanmaya
     başlarsa adım listeye ekler.
- *(CLARIFY B3)* **Yapısal maskeleme** listeye ek olarak uygulanır, çünkü gerçek giriş yapan testlerin
  çerezleri ve testte kurulan TOTP tohumları listede yoktur:
  - İz ağ kayıtlarında (`*.network`) ve iz olaylarında adı `Cookie` ya da `Set-Cookie` olan her başlığın
    değeri maskelenir. Ad büyük-küçük harf duyarsızdır.
  - `otpauth://` adreslerindeki `secret=` parametresi maskelenir.
  - İki adımlı kurulum uçlarının (`/api/admin/me/two-factor`) yanıt gövdelerindeki `secret` alanı
    maskelenir.
- *(CLARIFY B4)* Her değer **düz, URL-kodlu, JSON `\uXXXX` kaçışlı ve base64** biçimleriyle aranır.
  Base64 için değerin üç hizalaması da aranır.
- **Maskeleme:** `scripts/e2e-yapit-maskele.mjs` (yalnız CI'da `if: failure()` ile koşar).
  - `host.log`, `test-results/` ve `playwright-report/` bir çalışma klasörüne kopyalanır.
  - *(CLARIFY B4)* Açılan arşivler: her `trace.zip` (`resources/` dahil), raporun `data/` altındaki
    iz arşivleri ve **`index.html`'e gömülü base64 zip**.
  - *Ölçüldü (Playwright 1.63.0, 2026-12-01, yerel sonda):*
    - HTML raporunun `index.html`'i `data:application/zip;base64,…` biçiminde bir zip gömüyor
      (`report.json` ve test başına bir `.json`). Testin değerleri bu zip'in içinde de geçiyor.
    - Raporun `data/<sha>.zip` iz arşivinde şunlar var: testin kaynağı (`src/`), hata bağlamı
      (`attachments/`), `test.trace`, `*-trace.trace`, `*-trace.network`, `resources/`.
    - Sondada bir çerez değeri `*.trace` ve `*.network` içinde, bir POST gövdesi `resources/*.txt`
      içinde bulundu.
    - Yani maskeleme rapor dosyasının kendisini de yeniden yazmalı.
  - Metin girdilerinde listedeki her değer `[maskeli]` ile değiştirilir, sonra arşivler yeniden
    paketlenir; gömülü zip yeniden base64'lenip `index.html`'e geri yazılır.
- **Tarama:** maskelenmiş kopyada liste yeniden aranır. Bulunursa adım kırmızı verir ve yükleme
  yapılmaz. Hata iletisi dosya yolunu ve değerin listedeki sırasını basar, değeri basmaz.
- Değer listesi job dışına çıkmaz. Liste adım içinde bellekte kurulur; **tek istisna** çerez
  biriktirme dosyasıdır *(QA 1 N1)*. O dosya yapıt dışında, `tmpdir()` altında durur ve yüklenen
  klasöre kopyalanmaz. AC-46 dosyanın adının da yapıtta olmadığını ölçer.
- *Gerekçe:* değerler ortam kapanınca işe yaramaz, ama depo public ve bunu kanıtlamak, varsaymaktan
  ucuz. Liste koşudan toplandığı için yeni bir çerez biçimi ya da parola kaynağı eklendiğinde desen
  güncellemesi gerekmez; yalnız yeni bir kaynak türü eklenirse liste genişler.
- *Bedel:*
  - Ekran görüntüleri ikilidir ve taranmaz. Parola alanları tarayıcıda zaten gizli basılır.
  - *AP-08 (PM onayı, 2026-12-01): ölçüm D12 Bedel'ini düzeltti.* 2 adımlı kurulum ekranı koşu başına
    üretilen **gerçek** tohumu, kare kodu ve kurtarma kodlarını gösterir; dört spec (`iki-adimli`,
    `evidence-0008`, `evidence-0013`, `evidence-0023`) kurulumu gerçekten yapar (QA 2 BULGU-1'in sondası).
    Bu değerler DOM metninde ve pikselde bulunur. Maskeleme üç yolla yapılır: değerle, yapısal kurallarla (`codes`/`recoveryCodes`,
    kurtarma kodu biçimi, kare kodun SVG yolu) ve görüntü silmeyle (kurulum ekranını taşıyan izin görüntüleri
    ve ekran görüntüleri yapıttan çıkar). Tarama üçünü de denetler. Değer listesinin iki kaynağı vardır:
    tohumu ve kodları OKUYAN yardımcılar onları `tmpdir()` altındaki, koşu başında sıfırlanan sır birikimine
    ekler; kurulumu başlatıp tohumu yalnız ekranda gösteren testler (ör. `evidence-0013` AC-10/AC-56) hiçbir
    yardımcıdan geçmez, bu yüzden maskeleyici `two-factor-manual-secret` öğesinin metnini yapıtın kendisinden de
    derler: DOM anlık görüntüsü ve aria anlık görüntüsü (`error-context.md`, raporun `data/*.md`'si; QA 2
    BULGU-6).
  - Video kaydı açılmaz (D7'de yok).
  - Listede olmayan ve yapısal kurala uymayan bir değer (ör. testin kendi açtığı geçici bir hesabın
    parolası) maskelenmez. Bu değerler testin kendi koddaki sabitleridir ve depoda zaten açıktır.
  - Testin kaynağı izde ve raporda bulunur (ölçüldü). Kaynakta sabit yazılı bir sır olmadığı sürece
    bu bir sızıntı değildir. Kaynakta sır olmadığını ADR 0011 zaten şart koşuyor.

---

## Sahibe sorular

**SS1 — Araç güncellemede hata sırası (aday 10).** — **Cevap: (a)** (sahip kararı, 2026-12-01). Bir araç güncellenirken isteğe bağlı bir alana yasak
karakter girilirse ve aynı anda başka bir sorun da varsa (araç silinmiş, şasi değiştirilmeye çalışılmış
ya da alan kapalı), bugün önce o diğer sorun bildiriliyor. Kural (0029 B7) önce metin kuralının
denetlenmesini söylüyor. Hiçbir durumda sistem çökmüyor; yalnız kullanıcıya hangi hatanın önce
gösterileceği farklı.

- **(a) Önerilen:** bu kartta dokunulmaz, ayrı küçük bir hata kartına yazılır. Bu kart "ürün davranışı
  değişmez" sözüyle açıldı; sırayı değiştirmek bazı isteklerin yanıt kodunu (404 → 422) değiştirir.
- (b) Bu kartta düzeltilir; kartın "davranış değişmez" kuralına tek istisna olur.
- (c) Düzeltilmez, bugünkü sıra testle sabitlenir.

---

## Bilerek değişecek eski testler

| Test | Bugün ne diyor | Ne olacak | Kanıt |
|---|---|---|---|
| `frontend/e2e/toplu-eylem.spec.ts:156` | gövdede `409` yok | sonuç kutusunda yok | AC-1, AC-2 |
| `frontend/e2e/evidence-0012c.spec.ts:194`, `:347` | aynı | aynı | AC-3 |
| `frontend/e2e/arac-kaydi.spec.ts:129` | aynı | hata bölgesi | AC-3 |
| `frontend/e2e/evidence-0010a.spec.ts:332` | gövdede `500` yok | `vehicle-error` içinde yok | AC-3 |
| `frontend/e2e/icerik.spec.ts:487` | yüklemeyi beklemeden kaydeder | iki sekmenin yüklenmesini bekler | AC-4, AC-5 |
| `frontend/e2e/iletisim.spec.ts:229` | sırayı ayrı API okumasından alır | sayfanın kendi yanıtından alır | AC-6..8 |
| `frontend/e2e/evidence.spec.ts:6`, `:45` | ilk sayfada herhangi bir kart | kendi kurduğu ilan | AC-9..11 |
| `frontend/src/app/FavoriDugmesi.test.tsx:124` | zaman uyumlu `getByRole` | `findByRole` | AC-12, AC-13 |
| `frontend/src/features/dealership/admin/SubeFormuDogrulama.test.tsx:89` | zaman uyumlu odak | `waitFor` | AC-14 |
| 12 `ListingSlug.Create("…")` çağrısı, 11 dosya (`tests/VehicleCatalog.Tests/Application` 3 dosya, `Integration` 8 dosya) | sabit ad | yardımcıdan benzersiz ad | AC-16..18 |
| `tests/VehicleCatalog.Tests/Integration/FakeModelNameResolver.cs` (15 dosyada kullanılıyor) | varsayılan `"Toyota Corolla"` | örnek başına benzersiz; adı ölçen testler adı açıkça verir | AC-16, AC-17 |
| `frontend/vite.config.ts:37` `setupFiles` | ürün modülü `panel.ts` | `src/test/setup.ts` | AC-31 |
| `tests/Architecture.Tests/YorumKapisiTests.cs` | `<summary>` sayısı | D9 (A) beş kural | AC-25..29 |
| `frontend/scripts/check-doc-comments.mjs` | satır sezgisi | TS tarayıcısı | AC-21..24 |

---

## Acceptance Criteria

Ölçüler bu kartın PR'ında, bir dalda yapılır. Kırmızıya çeviren koşul (sabotaj, gecikme, kirli
veri) geçici bir commit ya da yerel değişiklik olarak uygulanır ve geri alınır; PR'a sonucu ve komutu
yazılır.

**e2e (aday 1, 2, 4, 5/6)**

- **AC-1.** Toplu eylem sonuç sayfasında km'si `90.409` olan bir araç görünürken, `toplu-eylem.spec.ts`'in
  0012c/AC-38 testi yeşildir. Kirli girdiyle aynı koşuda eski iddia kırmızı verir; bu, koşulun gerçek
  olduğunu gösterir.
- **AC-2.** Sonuç kutusuna `page.route` ile "409" metni enjekte edildiğinde daraltılmış iddia kırmızı
  verir (pozitif kontrol).
- **AC-3.** D1 tablosundaki diğer dört iddia için AC-1 ve AC-2'nin eşi ölçülür: bölge dışında rakam
  varken yeşil, bölge içinde varken kırmızı. Sonuç PR'da yer başına bir satırla verilir.
- **AC-4.** `ikinci` sekmenin içerik GET'ine **`ikinci.route` ile, isteği iletmeden önce** 2 sn
  bekleme eklendiğinde (`await bekle(2000); await route.continue()`; *CLARIFY B6*: `route.fetch`'ten
  sonra beklemek sunucunun yanıtı zaten üretmiş olmasına izin verir ve hipotezi sahte çürütür) eski 0017/AC-31 testi
  kırmızı, yenisi yeşil verir. Eski test bu gecikmeyle kırmızı vermezse D2'nin hipotezi çürür ve PR
  bunu yazar.
- **AC-5.** Yeni 0017/AC-31, `--repeat-each=30 --project=masaustu` ile 30/30 yeşildir.
- **AC-6.** `iletisim.spec.ts:229`'un sayfa açılmadan hemen önce API ile bir şube açan sabotajlı hâli:
  eski test kırmızı, yeni test yeşil.
- **AC-7.** Ön yüzde şube sırası ters çevrildiğinde yeni test kırmızı verir (pozitif kontrol).
- **AC-8.** `iletisim.spec.ts` ve `ozel-gunler.spec.ts` birlikte `--repeat-each=10 --workers=2` ile koşar
  ve yeşildir.
- **AC-9.** Önce 30 fiyatlı ilan yayına alınıp öne çıkarıldıktan sonra yeni 0001/AC-21 ve 0001/AC-2
  testleri yeşildir. Aynı kirli veride eski testlerden en az biri kırmızı verir.
- **AC-10.** Testin kurduğu ilanın kartından "Fiyat sorunuz" metni (0001/AC-21) ya da "Rezerve" rozeti
  (0001/AC-2) kaldırıldığında yeni testler kırmızı verir.
- **AC-11.** `docs/evidence/` altında değişen dosya yok; CI'ın "Kanıt dosyaları değişmedi mi?" adımı
  yeşil.

**vitest (aday 7)**

- **AC-12.** Yük altında A/B ölçüsü: iki tam vitest koşusu paralelken, AC-23 gövdesi 150 tekrarla 4 tur
  koşar. Düzeltilmiş gövde 0 kırmızı verir.
- **AC-13.** AC-12'nin aynı yükünde özgün gövde en az bir kırmızı verir. Vermezse yük gerçek değildir ve
  AC-12 geçersiz sayılır.
- **AC-14.** `SubeFormuDogrulama.test.tsx:89`'un odak iddiası, odağı veren `useEffect` kaldırıldığında
  kırmızı verir (pozitif kontrol). Düzeltilmiş hâli AC-12'nin yükünde 3 tam koşuda yeşildir.
  *(CLARIFY B8)* Odak etkisi `setTimeout` ile geciktirildiğinde eski iddia kırmızı, yenisi yeşil verir.
- **AC-15.** Tam vitest koşusu art arda 5 kez yeşildir.

**Backend (aday 3)**

- **AC-16.** Paylaşılan DB'ye ilan yazan testlerde sabit adlı `ListingSlug.Create("` çağrısı 0'dır.
  Ölçü bir `grep` sayımı; PR'a komutuyla yazılır. Bir tanesi geri konduğunda sayım 1 verir.
  *(CLARIFY B2)* DB ölçüsü: `VehicleCatalog.Tests` koleksiyonunun sonunda `listings`'teki
  `toyota-corolla-%` satırları yalnız adı açıkça veren testlerden gelir. Bu testler süzgeçle dışarıda
  bırakılarak koşulduğunda sayı 0'dır. Tam koşudaki sayı ile o testlerin yazdığı sayı PR'a yazılır.
- **AC-17.** Pozitif kontrol: kimliğin son üç baytı sabitlenmiş bir geçici yapıda eski
  `SubeKapanisiTests` 0012c/AC-41 `23505 ux_listings_slug` ile kırmızı, yeni hâli yeşil verir.
  *(CLARIFY B2)* Aynı kontrol komut yolundan da koşar: yayın komutuyla (`ListingTransitionCommands`)
  kurulan iki ilan, eski varsayılan adla çakışır, yeni varsayılanla çakışmaz.
- **AC-18.** Ad içeriğini ölçen slug testleri değişmeden yeşildir. `VehicleCatalog.Tests`'in tamamı
  yeşildir.

**CI iz yüklemesi (aday 8)**

- **AC-19.** Geçici bir dalda bilerek kırmızı yapılmış tek bir e2e testiyle koşulan CI, adı
  `e2e-kirmizi-` ile başlayan bir yapıt üretir. Yapıt şunları içerir: bir `trace.zip`, bir ekran
  görüntüsü, `playwright-report/index.html` ve `host.log`. `npx playwright show-trace` iz dosyasını
  açar. Run kimliği PR'a yazılır.
- **AC-20.** Bu kartın PR'ındaki yeşil e2e koşusu `e2e-kirmizi-` yapıtı üretmez (AC-19'un "yok" eşi).

**`check:comments` (aday 9)**

- **AC-21.** Fikstür kendi-testi şu yanlış pozitifleri yeşil geçirir: dizede `'**/admin/**'` sonrası
  `'**/media/**'` (FP1, PR #145) ve ` * metin **/` ile biten meşru bir yorum (FP2).
- **AC-22.** Fikstür kendi-testi şu yanlış negatifleri kırmızı yakalar: tek satırlık `/** Bkz.
  **R4**/**D6** */` (FN1), düz `/* … **R4**/**D6** … */` (FN2), JSDoc içinde `src/*/index.ts` (FN3),
  bir `.mjs` dosyasında aynı kusur (FN4) ve bugünkü gerçek pozitif (blok içinde `**R4**/**D6**`).
- **AC-23.** D8'in sabotaj kataloğundaki en az 20 biçimin her biri kırmızı verir. Her biri kapının
  kapsadığı bir klasörde ayrı ayrı denenir ve sonuç PR'da tabloyla verilir.
- **AC-24.** Bugünkü `src/`, `e2e/`, `scripts/` ve yapılandırma dosyaları yeni kapıyla yeşildir
  (pozitif kontrol: kapı gerçek ağaçta yanlış alarm vermez). Fikstür kendi-testi CI'da koşar.

**Yorum kapısı (aday 11)**

- **AC-25.** D9 (A), sabotaj kataloğundaki C# biçimlerinin her birini kırmızı yakalar. En az 20 biçim;
  sonuç PR'da tabloyla verilir.
- **AC-26.** D9 (A), şu "var" kontrollerinde yeşildir: bugünkü ağaç (`VehicleAdminQueries.cs:332`
  düzeltildikten sonra), düzgün yorumlu bir üye, yorum → öznitelik → üye sırası, konumsal kayıt
  parametresi yorumu ve yöntem içindeki `//` yorumu.
- **AC-27.** D9 (B), 004c44c'nin kendi diff'inde (`004c44c^..004c44c`) `BulkListingBody` eklemesini
  işaretler (geçmiş kusurun yeniden oynatılması).
- **AC-28.** D9 (B), yorumsuz bir üyenin var olan bir yorumla sahibinin arasına eklendiği bir sabotaj
  diff'ini işaretler (bugünkü kapının kör noktası). Aynı diff'te (A) yeşil kalır; bu, (B)'nin neden
  gerektiğini gösterir.
- **AC-29.** D9 (B), bu kartın kendi PR diff'inde yeşildir (yanlış alarm yok).

**Bütün**

- **AC-30.** PR head'inde CI'ın tamamı **aynı head sha** için üç denemede de yeşildir (D10, PM şartı
  (d)). Üç run kimliği ve sha PR'a yazılır; head değişince sayım yeniden başlar.
- **AC-31.** `src/` altında değişen tek satır grubu `VehicleAdminQueries.cs`'teki yorumdur.
  `git diff --stat origin/main -- src/` bunu gösterir (C1). *(CLARIFY B5)* `frontend/src/` altında test
  dosyaları (`*.test.ts`, `*.test.tsx`) ve `src/test/setup.ts` dışında değişen dosya yoktur;
  `git diff --stat origin/main -- frontend/src ':!*.test.ts' ':!*.test.tsx' ':!frontend/src/test/setup.ts'`
  boştur.
- **AC-32.** `docs/testing.md` D11'in üç maddesini taşır.

**Onay şartları (PM, 2026-12-01)**

- **AC-33.** AC-19'un kırmızı koşusunda yüklenen yapıtta (`host.log`, `test-results/` içindeki açılmış
  `trace.zip`'ler ve `resources/`, `playwright-report/` içindeki açılmış iz arşivleri ve `index.html`'e
  gömülü zip) D12 listesindeki hiçbir değer düz, URL-kodlu, JSON `\uXXXX` kaçışlı ya da base64
  biçimde bulunmaz *(CLARIFY B4)*. Ölçü, yapıtı indirip açan ve listeyi o koşunun
  değerleriyle arayan bir betik; sonucu ve run kimliği PR'a yazılır.
- **AC-34.** Pozitif kontrol: maskelemeden önce `host.log`'a eklenen ve listeye konan sahte bir sır
  dizesiyle, maskeleme kapalıyken tarama kırmızı verir ve yükleme yapılmaz.
- **AC-35.** AC-34'ün eşi: temiz bir yapıtta (listedeki hiçbir değeri taşımayan) tarama yeşil verir ve
  yükleme yapılır.
- **AC-36.** Bir panel testinin kırmızı izinde maskelemeden önce paylaşılan oturum çerezi bulunur
  (tarama kırmızı), maskelemeden sonra bulunmaz (tarama yeşil). İzin kendisinin maskelendiğini bu ölçü
  gösterir. *(CLARIFY B3)* Aynı ölçü **gerçek giriş yapan** bir testin (paylaşılan oturumu değil,
  giriş akışını kullanan) kırmızı iziyle de yapılır. O testin çerezi değer listesinde değildir;
  yalnız yapısal maskeleme onu yakalar.
- **AC-37.** D9 (A), 004c44c'nin ağacında `VehicleAdminEndpoints.cs`'teki yığılmış özet için kırmızı
  verir ve iletisi dosyayı ve üyeyi (`BulkListingBody`) adlandırır (PM şartı (b)).
- **AC-38.** D9 (A), 0de4b09'un ağacında `VehicleAdminQueries.cs:332` için kırmızı, düzeltmeden sonra
  yeşil verir.
- **AC-39.** `check:comments` fikstür kendi-testi CI'da ayrı bir adım olarak koşar. 22 sabotaj biçiminin
  her biri kırmızı, her birinin temiz eşi yeşil verir. Kendi-testinin bir fikstürü bozulduğunda
  (ör. bir sabotaj biçimi temiz eşiyle değiştirildiğinde) adım kırmızı verir.

**CLARIFY (PM, 2026-12-01)**

- **AC-40.** D8'in beş yanlış pozitif fikstürü (JSX yorumu, JSX metninde kesme işareti, regex, şablon,
  satır içi yorum) kendi-testinde yeşil geçer. Bugünkü 90 JSX `{/* */}` satırı yeni kapıyla yeşildir.
- **AC-41.** 22. biçim (satır sonunda erken kapanış, sonraki satır `*` ile devam) kırmızı verir. Kural
  bu biçimi yakalayamazsa PR bunu yazar ve aynı fikstürün `tsc` ya da `eslint` tarafından kırmızı
  yakalandığı ölçülür. İkisi de yakalamıyorsa AC karşılanmamış sayılır.
- **AC-42.** D6'nın deterministik kanıtı: abonelik `setTimeout` ile geciktirilmiş bir ölçü yapısında
  eski AC-23 kırmızı, yenisi yeşil verir.
- **AC-43.** `asyncUtilTimeout`'un iki parçalı ölçüsü: 1500 ms sonra beliren öğe eski ayarla kırmızı,
  yeni ayarla yeşil verir. Hiç belirmeyen öğe yeni ayarla kırmızı verir.
- **AC-44.** D9 (B)'nin "var" kümesi yeşildir: kaydırmalı ekleme (yorumlu yeni üye yorumlu eski üyenin
  önüne), bölüm başlığı yorumunun altına üye ekleme ve bir üyenin yorumuyla birlikte taşınması.
  *(QA 1 N2)* Kaydırma fikstürü kopyala-yapıştır durumudur: yeni üye, eski üyenin birebir aynı
  özetiyle onun önüne eklenir. Kendi-testi önce `git diff`'in eklenmiş bloğu **kusur biçiminde**
  (eski yorum ile eski üye arasında) gösterdiğini assert eder, sonra kapının yeşil kaldığını ölçer.
  - *Ölçüldü (git, 2026-12-01, yerel sonda):* taban `/// <summary>A</summary>` + `public int A;`, head
    `/// <summary>A</summary>` + `public int B;` + `/// <summary>A</summary>` + `public int A;`.
    Varsayılan ayarla (indent heuristic açık) myers, histogram ve patience bloğu temiz biçimde,
    `{` ile eski yorum arasında gösterdi. `--no-indent-heuristic` ile aynı blok kusur biçiminde,
    `/// <summary>A</summary>` ile `public int A;` arasında göründü.
  - Yani git'in gösterdiği hizalama ayara bağlı. Fikstür kusur biçimini `--no-indent-heuristic` ile
    üretir ve assert eder. Kapı iki ayarla da yeşil kalmalıdır.
  - Farklı metinli çok satırlı özetler fikstür olarak kullanılmaz; git onları kusur biçiminde
    göstermez ve ölçü bir şey ölçmez.
- **AC-45.** D9 (B), main'in 2026-10-12'den bu yanaki commit'leri üzerinde ardışık yeniden oynatıldığında
  yalnız bilinen kusur commit'lerini işaretler. İşaretlerin listesi commit ve sınıfıyla PR'a yazılır.
- **AC-46.** e2e yükleme adımının `path` girdisi yalnız `${{ runner.temp }}/e2e-yapit-maskeli/`'dir.
  AC-19'un yapıtında özgün (maskelenmemiş) klasör adları bulunmaz ve `host.log` bulunur. *(QA 1 N1)*
  Çerez biriktirme dosyası da yapıtta bulunmaz: ne dosya olarak ne de adı herhangi bir dosyanın
  içinde.
- **AC-47.** `arac-kaydi.spec.ts`'in daraltılmış iddiası, önce `vehicle-form`'un görünür olduğunu
  doğrular. `vehicle-form` gizlendiğinde test kırmızı verir; boşuna yeşil geçmez.

### Sabotaj katalogları

**D8 (`check:comments`), en az 20 biçim (22):**
1. Blok içinde `**R4**/**D6**`.
2. Açılış satırında `/** **R4**/**D6** */`.
3. Düz `/* **a**/**b** */`.
4. JSDoc içinde `src/*/index.ts`.
5. JSDoc içinde `a*/b`.
6. `.mjs` dosyasında 1.
7. `.cjs` dosyasında 1.
8. `.js` dosyasında 1.
9. `scripts/` altında 1.
10. `vite.config.ts` içinde 1.
11. `playwright.config.ts` içinde 1.
12. `.tsx` içinde JSX'ten önce 1.
13. Satır sonu CRLF ile 1.
14. Sekme girintili 1.
15. `/***` ile açılan blokta 1.
16. Yorum içinde `**/**`.
17. İç içe görünen `/* /** */` sonrası metin.
18. Şablon dizesinden hemen sonra gelen yorumda 1.
19. Regex'ten hemen sonra gelen yorumda 1.
20. Dosyanın son satırında kapanışsız 1.
21. `e2e/` altında 1.
22. *(CLARIFY B10)* Satır sonunda erken kapanış: ` * bkz. src/**/` ve sonraki satır ` * devam`.

Her biçimin bir **temiz eşi** vardır *(PM şartı (c))*: aynı yapı doğru yazılmış hâliyle. Biçim
kırmızı, temiz eşi yeşil verir (AC-39):
- 1–3 ve 6–15, 21: ayraç `·` ile (`**R4** · **D6**`).
- 4: `src/<modül>/index.ts`.
- 5: `a*b`.
- 16: `** /**`.
- 17: `/* /** */` tek başına, kuyruksuz.
- 18 ve 19: yorumun dizeden ya da regex'ten sonraki satırda olması.
- 20: kapanışlı yorum.
- 22: ` * bkz. src/<modül>/` ve sonraki satırda kapanış.

Ayrıca kapı gerçek ağaçta yeşil kalır (AC-24); FP1 ve FP2 yeşildir (AC-21).

**D9 (yorum kapısı), en az 20 biçim:**
1. Kendi `<summary>`'siyle yeni kayıt eklenmesi (0012c).
2. Üç yığılmış `<summary>` (0012b).
3. Yorumsuz üye eklenmesi (B).
4. Yorumsuz üye + boş satır (A4, B).
5. `//` bloğu ile alan arasına alan eklenmesi (B).
6. Öznitelikli üyenin üstüne `[Fact]`'lı üye eklenmesi (B).
7. Yorum ile üye arasında `#region` (A).
8. Yorum ile üye arasında `#if` (A).
9. `</summary>`, boş `///`, `<para>` (0026, A2).
10. `</summary>` hemen sonrası `<para>` (`VehicleAdminQueries:332`, A2).
11. Yöntem üstüne const eklenmesi (B).
12. Enum üyesi eklenmesi (B).
13. Kayıt gövdesinde özellik eklenmesi (B).
14. Konumsal kayıt parametresi eklenmesi (B).
15. İç içe tip eklenmesi (B).
16. `tests/` altında 1 (0013).
17. `/** */` biçimli doküman yorumu ile 1 (A1).
18. `<inheritdoc/>` + `<summary>` yığını (A1).
19. Yalnız `<remarks>` taşıyan yorumun altına özetli üye eklenmesi (B).
20. Satırlara bölünmüş ifade gövdeli üye eklenmesi (B).
21. CRLF ile 3 (B).
22. Artık olmayan bir parametreyi adlandıran `<param>` (A5).
23. Doküman yorumu bir ifade üzerinde, üye değil (A3).

Biçimler kapının kapsadığı ama projenin derlemediği bir klasöre (A) ya da geçici bir diff'e (B) konur.

### Ölçülemeyen (bilerek)

- Yorumu kesip başka bir üyenin üstüne yapıştırmak, araya ekleme olmadığı için (B)'ye görünmez.
- Anlamı bayatlamış ama doğru üyede duran yorum ölçülmez.
- Dosyanın baştan yazıldığı diff (B) için tek bir eklenmiş bloktur; işaretlenmez.

---

## Definition of Done

- [x] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test/ölçü eşlemesi PR'da tabloyla
      gösterildi. Sabotaj ve kirli veri ölçüleri komutuyla ve sonucuyla yazıldı. — 47/47; kriter → test tablosu #165 gövdesinde. AP-08: D4 genişlemesi (evidence-frontend-001, yayin-akisi, evidence-0021 Fiat/BMW/Mercedes, ortak-ayar ×2, galeri/eksik-bilgi sayfa tavanı), D5 SayanModelAdCozucu, D3 yerel tarih okuması, D6 genişlemesi (ComparePage, FavoritesPage, SocialLinksSlot, Talepler ×2), D12 ek yollar + kurulum ekranı görüntüleri + yapıttan tohum hasadı, D12/D9 Bedel düzeltmeleri.
- [x] <!-- DoD:T2 --> Görsel kanıt **yok**: arayüz kriteri yok, `docs/evidence/` değişmez (AC-11). — `docs/evidence/` değişmedi.
- [x] <!-- DoD:T3 --> Backend testleri yeşil (`docs/testing.md`); D5 ve D9 dahil. — Backend tam takım yeşil (QA 2 yerelde 717 sn); D5 ölçüsü tam koşuda 0 toyota satırı; 0026 BildirimSinirTests (5e69a5a) düzeltildi.
- [x] <!-- DoD:T4 --> Mimari testler yeşil; yorum kapısının yeni hâli dahil. — Architecture 281/281; D9 katalog 46/46, AC-45 tarihçe yeniden koşusu 101 commit (yalnız 004c44c, 5e69a5a); kalıcı Gecmis_3d91092 ve Gecmis_4f8edb4 yeşil; kapanış commit'inde yeniden koşuldu.
- [x] <!-- DoD:T5 --> Yeni migration **yok**. — yok; yalnız iki migration'da `/// <inheritdoc />` satırı silindi (D9 A, AP-08).
- [x] <!-- DoD:T6 --> Çeviri anahtarı **yok**. — yok.
- [x] <!-- DoD:T7 --> Yeni domain terimi **yok**. — yok.
- [x] <!-- DoD:T8 --> Mimari karar **yok**; `docs/testing.md` D11 ile güncellendi. — `docs/testing.md`: kırmızı iz, maskeleme, bilinen ölçülmüş kırılganlar (ComparePage BULGU-5 ~%0,5; Pano AC-11 ve Talepler AC-43 aday), recently-added tek okuma sınırı.
- [x] <!-- DoD:T9 --> Pipeline tamamen yeşil, üç denemede (`docs/git.md` § 4, D10). — son head `7e9001c`: CI 46649219963 + Performans 46649220055, deneme 1/2/3 altısı yeşil; tek yapıt backend-test-results. Geçici kırmızı dal koşuları 46601857343 (maskeli, yapıt indirildi-tarandı-silindi) ve 46605652511 (maskesiz → tarama kırmızı, yükleme yok); dal silindi.
- [x] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez. — QA 2 üç tur: @907de02 5 gerçek (0/1/4) + 8 gürültü; @e5be99b 2 gerçek (0/0/2) + 4 gürültü; @7e9001c 0 gerçek + 1 gürültü.
- [x] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı. — karşılanmayan kriter yok; bilinen sınırlar D8/D9/D12 Bedel'inde ve testing.md'de. İlk paket ±0 (119515 B).
- [x] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi. — 2026-12-01, `d22ebb9`.
- [x] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı; ardından `tests/Architecture.Tests`in tamamı koşturuldu. — bu kapanış.

---

## SCORECARD

| Ölçüt | Değer | Not |
|---|---|---|
| **Kriterler önce `main`'de miydi?** | evet | `git cat-file -e d22ebb9^:specs/0034-test-bakimi.md` → var; #164 → `d11d1ec`. |
| **Kriter sayısı: önce → bugün** | 32 → 47 | Spec PR'ında 32 (D1–D11) → PM şartları (a)–(d) ile 39 (D12) → CLARIFY ile 47; uygulamada sayı değişmedi. |
| **Spec revizyon sayısı** | 4 | CLARIFY (QA 1, 12 bulgu 0/6/6) + delta N1–N2 (git diff hizalaması) + QA 2 ilk tur sonrası AP-08 (D12 Bedel: kurulum ekranı tohumu gerçek değer) + ikinci tur sonrası AP-08 (D12 tohum kaynakları, D9 Bedel K1 sınırı ve `/* */` sahibi). |
| **Düzeltme turu sayısı** | 2 | QA 2 ilk tur (BULGU-1…5) + ikinci tur (BULGU-6/7, gürültü 1/3). Son kontrol temiz. |
| **Dış bulgu (gerçek/gürültü)** | 7 / 13 | İlk tur 5/8 (0/1/4: kendi hesabın TOTP tohumu ve kurtarma kodları maskeden geçiyordu; D9 B karışık parça ve ad değişikliği körlüğü; D8 yanlış pozitifleri; yük altında iki vitest adayı); ikinci tur 2/4 (yardımcısız kurulum ekranı tohumu; K1/K2 karışık parça biçimleri); son kontrol 0/1. |
| **Uygulama içi bulgu** | 8 | AC-45 tarihçesi gerçek 0026 kusuru buldu (5e69a5a) ve 3d91092 yanlış pozitifi · ikinci sahte çözümleyici varsayılanı (SayanModelAdCozucu) · yardımcı evidence.spec'e düşünce 0030/AC-83 kapısı kırmızı · ilk sayfa bağımlıları (spec listesi dışında 7 test) · galeri 12 sayfa tavanı (kirli DB 299 ilan) · ComparePage'in ikinci kırılganlık mekanizması (useRetryFocus, ürün kartı) · kurulum ekranı görüntüleri (screencast/png) · `--since` saatsiz tarih öğleden sonra 004c44c'yi düşürüyordu. |
| **Regresyon sayısı** | 0 | Ürün kodu yalnız yorum satırı değişti; ilk paket ±0. |
| **Kaçan hata** | **izleniyor** | Merge 2026-12-01 (`d22ebb9`). |

**Bu spec'ten çıkarılan ders:**

1. **Sırrı listeden değil yapıttan topla** (BULGU-1, BULGU-6). Yardımcının biriktirdiği değer listesi,
   yardımcıyı atlayan teste kördür; ekranda görünen sır yapıtın kendisinden (DOM/aria anlık görüntüsü)
   hasat edilmeli. Metin maskelenince iş bitmez: aynı ekran screencast ve png'de piksel olarak da durur.
2. **"İlk sayfa" bağımlılığı tek desenle aranmaz.** Tavanlı sayfa döngüsü, `pageSize=100` tek okuması,
   marka filtresinde `.first()` ve tohum bileşimine güven aynı sınıftır; temiz CI yığını hiçbirini
   göstermez, yalnız kirli yerel DB'de tam koşu gösterir. Sayfa döngüsü sessiz tavan değil, yüksek sesli
   emniyetle biter.
3. **Kural metni ölçümle düzeltilir** (BULGU-7, K1). Yazılı kuralı birebir uygulamak meşru iki biçimi
   (V7, 4f8edb4) kırmızıya çevirdi; ayırt edilemeyen durum kapıya değil, Bedel'e yazılır. Tarihçe yeniden
   koşusu her kural değişikliğinde tekrarlanır.
4. **Saatsiz tarih şimdiki saati alır.** `git log --since=YYYY-MM-DD` günün o anki saatini kullanır;
   pencere öğleden sonra kayar. Tarihçe kapısında saati `T00:00:00Z` ile sabitle.
