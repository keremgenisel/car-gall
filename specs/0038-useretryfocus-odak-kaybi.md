# 0038 — "Tekrar dene"den sonra odak kaybı (karşılaştırma ve favoriler)

| | |
|---|---|
| **Durum** | Onaylandı (2026-12-02 — PM kararı, iki ek şartla; CLARIFY B1–B8 ve delta N1–N3 işlendi) |
| **Sahip** | Analist (ajan) |
| **Onaylayan** | Takım Yöneticisi |
| **Modül(ler)** | `frontend/src/features/catalog/detailReads.tsx` (`useRetryFocus`) · `ComparePage.tsx`, `FavoritesPage.tsx` (çağıranlar) · vitest · Playwright (`frontend/e2e/favoriler.spec.ts`) · `docs/testing.md` kırılganlar tablosu |
| **Bağımlı spec'ler** | `frontend-003` (QA 2 BULGU-5: odak taşıma), `0034` (C1, D6; kırılganlar tablosu satırı), `0028` ve `0032` (StrictMode/etki sırası dersleri) |
| **Karar bekliyor** | yok — D1–D6 Proje Yöneticisi kararı (2026-12-02); şartlar (a) AC-11, (b) X3 durma kuralı ve AC-12. Sahibe soru yok. |

> **Kaynak:** PM sırası (2026-12-02): `0036` → `0037` → **useRetryFocus odak kaybı** → hero font CLS → bakım.
> `docs/testing.md` kırılganlar tablosu, `ComparePage.test.tsx` satırı (`0034` öncesi 4/600; sonra 1/600,
> 3/450, 1/300). Kırmızıda BMW bağlantısı basılı, `compare-loading` yok ve odak `<body>`'de. İlk CI görülmesi:
> run 46605652511. Tablonun notu iki aday mekanizma veriyor: "`pending` odaklamadan boşalıyor" ya da
> "odaklanan bağlantı yeniden bağlanıyor". PM: kapsamda `FavoritesPage` de var; ilk adım tarayıcıda yeniden
> üretim.
>
> **Onay (Proje Yöneticisi kararı, 2026-12-02):** D1–D6 onaylandı. Kart yalnız ön yüzde, `0036`/`0037` ile
> kesişmez: CLARIFY paralel koşar, DEV `0037`'den sonra uygular. İki şart:
> - (a) Zorunlu "eski kodda kırmızı" kanıtı D3'ün belirlenimli birim testidir: bugünkü kancada kırmızı,
>   değişiklikten sonra yeşil. D1'in Playwright'ı **tanı adımıdır**. `main`'deki oranı iki ekran için 0/200 olsa
>   da raporlanır. 0/200 D2'yi engellemez; PR'a "tarayıcıda yeniden üretilemedi" ve kullanılan koşullarla yazılır
>   → AC-11.
> - (b) Playwright mekanizma 2'yi (yeniden bağlanma) gösterirse iş durur ve tasarım değişikliğinden önce PM'e
>   döner → X3 durma kuralı, AC-12.
>
> **CLARIFY (QA 1 @`0a85488`, 0/3/5; Proje Yöneticisi kararı 2026-12-02, hepsi uygulanır):**
> - B1: D1'e hedefli tetikleyiciler (MutationObserver tıklaması; başka sütunun yanıtı basışa denk); oran
>   tetikleyici ve ekran başına ayrı; AC-11'in 0/200 cümlesi yalnız düz koşular için.
> - B2: X3'ün ayırt edicisi olaydan bağımsız (`focusin`'de referans, başarısızlıkta `isConnected` +
>   `activeElement`); AC-12'ye var eşi.
> - B3: AC-11 kanıtı AC-2/AC-3 iddia hatası, aynı koşuda AC-1 yeşil; ayrı worktree, kopyalanan test.
> - B4–B6: S3 → AC-6, AC-1 iki kapsamlı satır, S19 → AC-13 (iptal edilen okuma).
> - B7: S12 katalogdan çıktı, D4 Bedel'i. B8: çağıranlar değişmez; D4 kancanın içinde.
> - *Delta (QA 1 @`e92e4f8`, 0/1/2; PM kararı):* N1 D4 `useEffectEvent`, render'da ref yazımı yok, lint sıfır uyarı;
>   N2 S3 çıktı (S18 kapsıyor); N3 S22 Chromium'da yeşil beklenir, zorunlu kontrol AC-12 `replaceWith` eşi.
>
> **Ön ölçüm (bu taslak, `003b703`, geçici vitest sondası, commit edilmedi):** birinci aday **kodda gerçek
> bir yol**. Ayrıntı § Context'te. Tarayıcıda hangisinin oluştuğu ölçülmedi: Host'u ve yığını analist
> başlatmaz. Tarayıcı ölçümü D1'in işi.

---

## Intent

Ziyaretçi karşılaştırma ya da favoriler ekranında bir aracın bilgisi gelmediğinde "tekrar dene"ye basar.
Bilgi gelince klavyeyle gezen ziyaretçinin odağı o aracın bağlantısına taşınmalı ki kaldığı yerden devam
etsin. Bugün bu çoğu zaman oluyor ama bazen olmuyor: odak sayfanın başına düşüyor ve ziyaretçi, ekran
okuyucuyla geziyorsa, yerini kaybediyor. Aynı kusur otomatik testlerde de seyrek bir kırmızı olarak
görünüyor. İş bittiğinde "tekrar dene"den sonra odak her seferinde doğru yere gider ve bunu ölçen test
kırmızıya dönmez.

---

## Requirements

- **R1.** "Tekrar dene"den sonra yeniden okunan öğe(ler) sonuçlandığında odak, `frontend-003` BULGU-5'in
  kuralıyla taşınır:
  - çözülen ilk öğenin görünür kartındaki model bağlantısına;
  - hepsi yine hatadaysa "tekrar dene" düğmesinde kalır (zaten oradadır);
  - biri vitrinden düştüyse ekranın `fallback` öğesine.
- **R2.** Bu taşıma, "tekrar dene" ile yeniden okumanın sonucu arasında başka bir render olsa da olur. O render
  başka bir öğenin sonucundan, bir zamanlayıcıdan ya da React'in bekleyen etkilerinden gelebilir.
- **R3.** Taşıma bir kez olur. Sonraki ilgisiz render'lar odağı yeniden taşımaz.
- **R4.** Davranış iki ekranda aynıdır (karşılaştırma ve favoriler); tek kanca.

---

## Constraints

### Uyulması zorunlu

- **C1.** Görünür davranış değişmez: R1'in hedefleri `frontend-003` BULGU-5'tekiyle aynı. İskelet yalnız ilk
  yüklemede, yeniden deneme yalnız o öğeyi `retrying` yapar (`detailReads.tsx:11-21`).
- **C2.** `useDetailReads`'in okuma modeli (slug başına `DetailRead`, anahtarında yeniden deneme sayacı, iptal
  edilen okuma sonuç yazmaz) değişmez.
- **C3.** Var olan iki BULGU-5 testi (`ComparePage.test.tsx:290`, `FavoritesPage.test.tsx:334`) değişmeden
  yeşil kalır. Yeni testler eklenir.
- **C4.** İlk paket bütçesi: değişiklik kanca içinde; yeni bağımlılık yok.

### KAPSAM DIŞI

- **X1.** Ana sayfa hero font CLS'i — *neden:* sıradaki ayrı kart.
- **X2.** `useRetryFocus` dışındaki odak yönetimi (diyaloglar, liste filtreleri) — *neden:* bu kartın kusuru
  değil.
- **X3. Durma kuralı (PM şartı (b)).** D1'in tarayıcı ölçümü mekanizma 2'yi gösterirse **iş durur**. Belirti:
  odak bağlantıya gider, sonra bağlantı DOM'dan sökülür ve odak `<body>`'e düşer. *(CLARIFY B2)* Ayırt edici
  **olaydan bağımsızdır**: odaklanan öğeyi silmek bazı tarayıcılarda hiçbir olay ateşlemez. Sayfa `focusin`'de
  odaklanan öğenin referansını tutar. Başarısızlık anında `ref.isConnected === false && document.activeElement
  === document.body` ise mekanizma 2'dir. Referans bağlantıya hiç ulaşmadıysa (hedef `null`) mekanizma 1'dir. DEV hiçbir tasarım değişikliği yapmaz (D2 dahil, mekanizma 2 için yeni kod dahil).
  Ölçümü (izler, N, oran) PR'a ya da karta yazar ve PM'e döner. PM karar verene kadar uygulama commit'i
  yoktur. Mekanizma 1 de aynı koşuda görülüyorsa yine durulur: ikisinin birlikte düzeltilmesi PM kararıdır.

---

## Context

### Kod (`003b703`)

`useRetryFocus` (`detailReads.tsx:59-88`):
- `pending` bir `useRef`.
- `focusAfterRetry(slugs)` onu yazar.
- Etki `[results, scope, fallback]`'e bağlı. `pending` doluysa ve hiçbiri `retrying` değilse `pending`'i
  boşaltır, sonra hedefi seçip odaklar.

Çağıranlar `scope` ve `fallback`'i **satır içi işlev** olarak veriyor:
- `ComparePage.tsx:32-36` ve `FavoritesPage.tsx:29-33`;
- bu yüzden etki **her commit'te** koşar.

"Tekrar dene" işleyicisi önce `focusAfterRetry`, sonra `retry` çağırır (`ComparePage.tsx:52-55`,
`FavoritesPage.tsx:53-56`). `retry` `results`'ı `retrying`'e çeker (`:34-43`).

### Aday mekanizma 1 — eski sonuçlarla koşan etki `pending`'i tüketir (ölçüldü: kodda gerçek)

1. `focusAfterRetry(['b'])` ref'i hemen yazar.
2. `retry`'nin `retrying`'i henüz commit edilmemiştir.
3. Bu arada `results.b`'nin hâlâ `'error'` olduğu bir commit'in etkisi koşar. Örnek: tıklamadan önceki
   render'ın bekleyen (henüz boşaltılmamış) pasif etkisi. React onu bir sonraki render'dan önce boşaltır,
   yani ref yazıldıktan sonra.
4. Etki `pending = ['b']` görür. Hiçbiri `retrying` değil: `pending`'i boşaltır. Çözülen yok, düşen yok:
   hedef `null`, odak taşınmaz.
5. Sonra `retrying` ve ardından çözülen sonuç gelir. `pending` boş, odak hiç taşınmaz. Ekran: kart ve
   bağlantı basılı, `compare-loading` yok, odak `<body>`'de. Bu, tablodaki kırmızının birebir görüntüsü.

**Sonda** (geçici `frontend/src/features/catalog/__sonda__/sonda0038.test.tsx`, vitest, jsdom): kancayı
saran küçük bir bileşen.
- *Kontrol:* `act(() => { focus(['b']); setResults({b:'retrying'}) })` → `act(() => setResults({b: nesne}))`.
  Odak bağlantıda. **Yeşil.**
- *H1:* `act(() => { focus(['b']); bump() })`. İlgisiz bir state, `results.b` hâlâ `'error'`.
  → `act(() => setResults({b:'retrying'}))` → `act(() => setResults({b: nesne}))`. Odak bağlantıda olmalı.
  **Kırmızı** (`activeElement` bağlantı değil).

Yani 3. adımdaki gibi bir commit araya girdiğinde kanca odağı kaybediyor. Satır içi `scope`/`fallback` bu
pencereyi büyütüyor: etkiyi `results` değişmeyen commit'lerde de koşturuyor. Ama tek başına nedeni değil;
`results`'ın değiştiği bir ara commit de aynısını yapar.

### Aday mekanizma 2 — odaklanan bağlantı yeniden bağlanır (ölçülmedi)

Odak bağlantıya gider, sonra bir render bağlantıyı DOM'dan söküp yenisini koyar ve odak `<body>`'e düşer.
Koddan okunan tek aday: başlık hücresi ya da kart yeni bir `key` ile yeniden kurulursa. `ComparePage`'in
sütun anahtarları slug'a bağlı, sonuç durumuna değil (okundu). Bu yüzden düşük olası, ama tarayıcıda
ölçülmeden dışlanmaz (D1).

### Testler

- `ComparePage.test.tsx:290-325` ve `FavoritesPage.test.tsx:334-` BULGU-5'i ölçüyor. `0034` testin kendi yarışını
  kapattı: çözücü istek yapılmadan çağrılıyordu (`:311-313` yorumu). Kalan seyrek kırmızı ürün kodunda.
- `frontend/e2e/favoriler.spec.ts`'te "tekrar dene" senaryosu yok (okundu). Tarayıcıda yeniden üretim
  bugün hiç denenmemiş.

---

## Verilen kararlar (taslak)

**D1 — Önce tarayıcıda yeniden üretim (PM'in ilk adımı), sonra düzeltme.** DEV'in ilk işi, düzeltmeden önce
`main` üzerinde bir Playwright senaryosu:
- yalıtılmış yığın (`5181`) ya da `page.route` ile sahte detay yanıtı;
- bir slug'ın ilk yanıtı `500`, yeniden denemede gecikmeli başarı;
- CPU yavaşlatma (CDP `Emulation.setCPUThrottlingRate`, 4–6×);
- "tekrar dene" klavyeyle (`Enter`); başarı geldiğinde `document.activeElement`'in `href`'i beklenir.

*(CLARIFY B1)* Düz koşu tek başına pencereyi pek yakalamaz. Pencere "bir okuma commit'inin pasif etkileri henüz
boşaltılmamışken basış", yaklaşık bir makro görev; `Enter` ise `toBeVisible`'dan sonra geliyor. Bu yüzden üç
tetikleyici koşar:
- **T-düz:** yukarıdaki klavye koşusu;
- **T-gözlemci:** sayfaya eklenen bir `MutationObserver` "tekrar dene" düğmesi DOM'a girdiği anda `click()` çağırır
  (mikro görev; o commit'in pasif etkileri boşaltılmadan önce);
- **T-eşzamanlı:** başka bir sütunun/kartın yanıtı (`page.route` gecikmesiyle) basışla aynı ana denk getirilir.
  Bir okuma commit'i tıklamadan hemen önce düşer.

Her tetikleyici ve ekran için N=200. Oran tetikleyici × ekran başına ayrı yazılır. Hedefli tetikleyicilerin
`main`'de yeniden üretmesi beklenir; üretmezse bu yazılır ve D2'yi engellemez. CPU yavaşlatma yalnız
Chromium'da var (CDP); Firefox/WebKit koşuları yavaşlatmasızdır ve öyle yazılır.

Sonuç PR'a yazılır: kırmızı sayısı ve **hangi mekanizma**. Mekanizma 1 için `pending`'in boşaldığı an bir
`console.debug` iziyle, yalnız ölçüm commit'inde. Mekanizma 2 için ayırt edici olaydan bağımsızdır (X3).
- *Gerekçe:* PM şartı. Mekanizma 1'in kodda gerçek olduğu jsdom'da gösterildi. Tarayıcıdaki sıklık ve
  ikinci mekanizmanın varlığı ancak orada ölçülür.
- *Bedel:* tarayıcıda yeniden üretim olasılıksal. 200 koşuda 0 kırmızı çıkarsa bu "tarayıcıda yok" demek
  değildir. O durumda D3'ün belirlenimli testi esas ölçü olur ve PR "tarayıcıda N/200" yazar.

**D2 — `pending` ancak `retrying` görüldükten sonra tüketilir.** Kancanın ref'i iki aşamalı olur:
`focusAfterRetry` slug'ları "bekliyor" diye yazar. Etki bu slug'ları **en az bir kez `retrying` gördüğünde**
"silahlı" yapar. Yalnız silahlı `pending`, hiçbiri `retrying` değilken tüketilir. Silahlanmamış `pending`'i
eski bir commit'in etkisi görürse hiçbir şey yapmaz.
- *Gerekçe:* mekanizma 1'in kökü, ref'in `retry`'nin commit'inden önce görünür olması. "`retrying`'i gördüm"
  aşaması ref'i o commit'e bağlar. Değişiklik kancanın içinde kalır, çağıranlar (`ComparePage`, `FavoritesPage`) **değişmez** (C1, B8).
- *Alternatif (önerilmedi):* `pending`'i `useDetailReads`'in state'ine taşıyıp `retry` ile aynı toplu
  güncellemede yazmak. Daha "React'e uygun", ama iki kancayı birleştirir ve imzaları değiştirir. D2 aynı
  garantiyi daha küçük değişiklikle verir.
- *Bedel:* `retry` bir slug'ı `retrying` yapmazsa (bugün her zaman yapıyor, `:34-38`) `pending` hiç silahlanmaz
  ve odak taşınmaz. AC-5 bunu ölçer: `retry`'nin sözleşmesi.

**D3 — Belirlenimli birim testi (sondanın kalıcı hâli).** `frontend/src/features/catalog/detailReads.test.tsx`
(yeni) kancayı küçük bir bileşenle ölçer. Satırlar AC-1–AC-6.
- *Gerekçe:* var olan iki test yarışı ancak 1/300–1/600 olasılıkla yakalıyor. Ara commit'i elle kuran test
  her koşuda kırmızı ya da yeşildir.
- *Bedel:* test kancanın iç sırasını (`act` sınırları) kurar. React'in etki boşaltma zamanlaması
  değişirse testin modeli eskiyebilir. Gerçek tarayıcı ölçüsü (D1) bu yüzden PR'da kalır.

**D4 — `scope` ve `fallback` kancanın içinde kararlı olur.** *(CLARIFY B8, delta N1)* Kanca onları React 19.2'nin
`useEffectEvent`'iyle okur (`frontend/package.json`: `react` `^19.2.8`). Etki olay işlevini çağırır, `scope`/`fallback`
bağımlılık dizisinde yoktur. **Render sırasında ref yazılmaz.** `eslint-plugin-react-hooks` 7.1.1 `recommended-latest`
`react-hooks/refs` kuralını hata düzeyinde taşıyor ve yapılandırma uyarı kabul etmiyor; lint (sıfır uyarı) geçer.
Çağıranlar değişmez; `useCallback` ile çağıranda çözme seçeneği kaldırıldı.
- *Gerekçe:* etkinin her commit'te koşması mekanizma 1'in penceresini büyütüyor ve R3'ün "bir kez"ini
  kırılgan yapıyor. Tek başına düzeltme değildir; D2 ile birlikte.
- *Bedel (B7):* D4 bir **hijyen** adımıdır ve ayrıca ölçülmez. D2 tek başına AC-1–AC-6'yı yeşile çevirir; D4'ü geri
  almak (satır içi işlevler yine bağımlılıkta) hiçbir AC'yi kırmızıya çevirmez. Eski S12 bu yüzden katalogdan
  çıktı. QA 2 kodda ref'leri ve bağımlılık dizisini okur.

**D5 — Kırılganlar tablosu.** `docs/testing.md`'nin `ComparePage.test.tsx` satırı düzeltmeden sonra kaldırılmaz:
"düzeltildi, `0038`; izleniyor" notuyla kalır. `0034`'ün ölçüm yöntemiyle (N koşu) yeniden ölçülür ve sayı
yazılır. Bir sonraki kapanışta 0 ise satır kalkar.
- *Gerekçe:* `0034` dersi. Seyrek kırmızı tek koşuyla kapanmış sayılmaz.

**D6 — İki ekran, tek kanca, tek test.** `FavoritesPage` ayrı düzeltilmez. D3'ün testi kancayı ölçer, iki
ekranın var olan testleri (C3) entegrasyonu.

---

## Sahibe sorular

Yok.

---

## Bilerek değişecek eski testler

Yok (C3).

---

## Acceptance Criteria

**Kanca (D2, D3)**

- **AC-1.** *Kontrol.* `focusAfterRetry(['b'])` ve `retrying` aynı commit'te, sonra `b` çözülür → odak
  `/cars/b` bağlantısında. *(B5) İki kapsamlı satır:* sayfada `/cars/b` bağlantısı iki kapta var, `scope` ikinciyi
  döner → odak ikinci kaptaki bağlantıda.
- **AC-2.** *Mekanizma 1.* `focusAfterRetry(['b'])` ile `retrying` arasında, `results.b` hâlâ `'error'` olan
  bir commit (ilgisiz state) → `retrying` → çözülür → odak `/cars/b` bağlantısında. **Bugün kırmızı**
  (sonda).
- **AC-3.** AC-2'nin ara commit'i `results`'ı da değiştirir (başka bir slug `'error'` → nesne) → yine odak
  `/cars/b`'de.
- **AC-4.** R3: odak taşındıktan sonra iki ilgisiz commit ve başka bir slug'ın sonucu → odak yerinde kalır ve
  `focus()` bir kez çağrılmıştır (casus).
- **AC-5.** D2'nin sözleşmesi: `retry` bir slug'ı `retrying` yapmadan (sahte `retry`) sonuç gelirse odak
  taşınmaz ve `pending` sonraki gerçek denemeyi bozmaz: ardından normal deneme AC-1 gibi çalışır.
- **AC-6.** R1'in öbür dalları aynı test dosyasında: hepsi yine `'error'` → odak düğmede (taşınmaz); biri
  `'gone'` → `fallback`. Her ikisi AC-2'nin ara commit'iyle de. İki slug birlikte yeniden denenir, `a` önce
  çözülür, `b` hâlâ `retrying` → odak henüz taşınmaz; `b` sonuçlanınca odak `a`'nın bağlantısına (çözülen
  ilk öğe, gövde sırası).

**Ekranlar ve tarayıcı (D1, D6)**

- **AC-7.** C3: iki BULGU-5 testi değişmeden yeşil (`git diff` boş).
- **AC-8.** D1'in Playwright senaryosu `frontend/e2e/favoriler.spec.ts`'e kalıcı olarak eklenir: karşılaştırma
  ve favoriler, klavyeyle "tekrar dene", ilk yanıt `500`, ikinci gecikmeli başarı → odak model bağlantısında.
  CPU yavaşlatma yalnız ölçüm koşusunda (kalıcı testte yok).
- **AC-9.** PR gövdesi düzeltmeden önceki ve sonraki tarayıcı ölçümünü taşır: N, kırmızı sayısı ve gözlenen
  mekanizma. Ayrıca var olan vitest BULGU-5 testinin `0034` yöntemiyle N=600 sayısını taşır (önce/sonra).

- **AC-11.** *(Şart (a).)* D3'ün testi (AC-2 ve AC-3 satırları) **bugünkü kancada kırmızıdır**: PR, değişiklikten
  önceki commit'te bu testin kırmızı koşusunu (komut + çıktı) ve değişiklikten sonraki yeşil koşusunu taşır.
  *(CLARIFY B3)* Kırmızı, AC-2 ve AC-3'te **iddia hatasıdır** (`activeElement` bağlantı değil); derleme ya da içe
  aktarma hatası sayılmaz. Aynı koşuda AC-1 yeşildir. Test dosyası yalnız `main`'in genel API'sini kullanır
  (`useRetryFocus`'un bugünkü imzası). Ölçü: değişiklik öncesi commit'te **ayrı bir worktree**, test dosyası
  oraya kopyalanır, `git stash` yok (`negatif-kanit-izlenmeyen-dosya` dersi).

  D1'in Playwright oranı tetikleyici × ekran başına ayrı yazılır (T-düz, T-gözlemci, T-eşzamanlı ×
  karşılaştırma, favoriler; `k/200`), kullanılan koşullarla (CPU yavaşlatma oranı, gecikme, tarayıcı, yığın).
  **T-düz**'de `0/200` "tarayıcıda yeniden üretilemedi" diye yazılır ve D2'yi engellemez. Hedefli tetikleyicide
  `0/200` da yazılır ve engellemez (D1).
- **AC-12.** *(Şart (b).)* PR, D1'in ölçümünde mekanizma 2'nin belirtisinin (X3) **görülmediğini** her kırmızı koşu
  için iz kaydıyla söyler: `focusin`'de tutulan referansın `isConnected`'ı ve `activeElement`. Görüldüyse PR
  açılmaz, kart X3'e göre PM'e döner. *(B2) Var eşi:* ayırt edici bir sentetik yeniden bağlanmayı yakalar. Ölçüm
  sayfasında bağlantı odaklanır, sonra `replaceWith(klon)` ile değiştirilir → ayırt edici "mekanizma 2" der.
  Bu kontrol ölçüm koşusunun başında bir kez, **Chromium'da** (zorunlu; delta N3) koşar ve PR'a yazılır.

- **AC-13.** *(B6)* İptal edilen okuma sonuç yazmaz (C2): `DetailRead` bağlanır, okuma bitmeden anahtarı değişir
  (yeniden deneme) ya da kaldırılır; sahte `fetchListingDetail` iptalde `AbortError` ile reddeder → eski okuma
  için `onResult` hiç çağrılmaz, yeni okumanınki bir kez çağrılır. Yeni test (`DetailRead.test.tsx`).

**Belge**

- **AC-10.** `docs/testing.md` satırı D5'e göre güncellenir.

### Sabotaj kataloğu (D3 testi ve AC-8)

Her biçim geçici commit'te uygulanır, `git diff` ile doğrulanır ve kırmızı beklenir. AC-1 (kontrol) her
sabotajda yeşil kalmalı; kalmıyorsa sabotaj yanlış yeri bozmuştur. İstisnalar satırında yazılı.

| # | Sabotaj | Kırmızıya döndürmesi gereken |
|---|---|---|
| S1 | D2 geri alınır (bugünkü kanca) | AC-2, AC-3 |
| S1b | *AP-08 (PM onayı, 2026-12-02):* *(bilgi)* yalnız D2 geri alınır, D4 kalır | AC-3, AC-5. AC-2 yeşil: D4 ile etki yalnız `results` değişince koşar, AC-2'nin ilgisiz commit'i etkiyi koşturmaz |
| S2 | Silahlanma "`retrying` gördüm" yerine "`pending` dolu" ile yapılır | AC-2. *AP-08 (PM onayı, 2026-12-02):* ölçülen yakalayan AC-3, AC-5 (AC-2 değil; D4 ilgisiz commit'te etkiyi koşturmaz) |
| S4 | Tüketildikten sonra `pending` boşaltılmaz | AC-4 (`focus` iki kez) |
| S5 | Etki `pending`'i hiçbiri `retrying` değilken değil, ilk sonuçta tüketir | AC-6 (yine hata dalı). *AP-08 (PM onayı, 2026-12-02):* ölçülen yakalayan AC-6 (iki slug satırı); tek slug'da "ilk sonuç" ile "hiçbiri `retrying` değil" aynı andır |
| S6 | `gone` dalı `fallback` yerine `scope`'u kullanır | AC-6 (`gone`) |
| S7 | Hedef seçici `href$="/cars/${slug}"` yerine ilk bağlantıyı alır | AC-1 (*istisna:* kontrol de kırmızı, hedef seçiciyi bozar), AC-3 |
| S8 | `focus()` `requestAnimationFrame` içine alınır (gecikmeli) | AC-1, AC-2 (`act` sonrası `activeElement`) — *istisna:* kontrol kırmızı |
| S9 | `focusAfterRetry` `retry`'den **sonra** çağrılır (çağıran tarafı, aynı işleyici) | *temiz eş:* yeşil kalmalı. İkisi aynı toplu güncellemede, sıra önemsiz; D2'nin garantisi çağıranın sırasına bağlı değil |
| S10 | Silahlı `pending` bir sonraki `focusAfterRetry` ile birleşir (eskisini silmez) | AC-5 |
| S11 | `retrying` hiç görülmezse zaman aşımıyla tüketilir (`setTimeout`) | AC-5 (sahte `retry` dalında odak taşınır) |
| S13 | Kanca `results`'ı bağımlılıktan çıkarır | AC-1 |
| S14 | Favoriler ekranında `focusAfterRetry` çağrısı silinir | `FavoritesPage.test.tsx:334` (C3 testi) ve AC-8 favoriler |
| S15 | Karşılaştırmada aynısı | `ComparePage.test.tsx:290` ve AC-8 karşılaştırma |
| S16 | AC-8'in sahte yanıtı ikinci denemede de `500` | AC-8 (odak düğmede kalır; test bağlantı bekler) |
| S17 | AC-8 "tekrar dene"yi fareyle tıklar (klavye değil) | *temiz eş:* yeşil kalmalı; odak taşıma kuralı giriş aygıtından bağımsız |
| S18 | Silahlı `pending`, bir slug hâlâ `retrying` iken tüketilir (ilk çözülende) | AC-6'nın iki slug'lı satırı |
| S19 | `DetailRead` iptal edilen okumada `'error'` yazar | AC-13 |
| S20 | Kanca bağlantıyı `scope` dışından arar (`document.querySelector`) | AC-1'in iki kapsamlı biçimi (aynı slug iki kapsamda) |
| S21 | *(B6)* `DetailRead` yeni okumanın sonucunu iki kez bildirir (ör. `finally`'de ikinci `onResult`) | AC-13 (`onResult` bir kez) |
| S22 | *(B2)* Ayırt edici `focusin` referansı yerine yalnız `focusout` olayına bakar | *(Delta N3)* e2e tarayıcımız Chromium. Chromium kaldırmada `focusout` ateşliyorsa S22 orada **yeşil kalır ve bu hata sayılmaz**. Firefox/WebKit yerelde kuruluysa DEV kontrolü bir kez orada koşar ve raporlar (zorunlu değil). Zorunlu kontrol AC-12'nin `replaceWith` var eşidir |

### Ölçülemeyen (bilerek)

- Ekran okuyucunun duyurduğu metin. Odak hedefi ölçülür, duyuru ölçülmez (`frontend-003` ile aynı sınır).

---

## Definition of Done

- [ ] <!-- DoD:T1 --> Tüm kabul kriterleri karşılandı; kriter → test eşlemesi PR'da tabloyla gösterildi.
      Sabotaj kataloğu komutuyla ve sonucuyla yazıldı.
- [ ] <!-- DoD:T2 --> Görsel kanıt **yok**: görünür değişiklik yok; odak ölçüsü Playwright'ta (AC-8).
- [ ] <!-- DoD:T3 --> Backend testi **yok** (backend değişmiyor); vitest ve Playwright yeşil.
- [ ] <!-- DoD:T4 --> Mimari testler yeşil — modül sınırı ihlali yok.
- [ ] <!-- DoD:T5 --> Yeni migration **yok**.
- [ ] <!-- DoD:T6 --> Çeviri anahtarı **yok**.
- [ ] <!-- DoD:T7 --> Yeni domain terimi **yok**.
- [ ] <!-- DoD:T8 --> Mimari karar **yok**; `docs/testing.md` D5 ile güncellendi.
- [ ] <!-- DoD:T9 --> Pipeline tamamen yeşil (`docs/git.md` § 4).
- [ ] <!-- DoD:T10 --> **Dış gözden geçirme yapıldı:** **merge'den önce** bir QA oturumu diff + spec +
      testleri okudu ve bulgularını verdi (`docs/roles/qa.md`). Yazarın kendi triyajı
      bunun yerine geçmez.
- [ ] <!-- DoD:T11 --> PR şablonu dolduruldu; karşılanmayan kriter varsa **açıkça** yazıldı.
- [ ] <!-- DoD:T12 --> Takım Yöneticisi onayladı ve squash-merge edildi.
- [ ] <!-- DoD:T13 --> **SCORECARD dolduruldu** (`Kaçan hata` hariç — o `izleniyor` kalır, § SCORECARD)
      ve spec `specs/done/` klasörüne taşındı.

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
| **Kaçan hata** | izleniyor | |

**Bu spec'ten çıkarılan ders:**
