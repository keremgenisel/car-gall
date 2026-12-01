import {
  cpSync,
  existsSync,
  mkdirSync,
  readFileSync,
  readdirSync,
  rmSync,
  writeFileSync,
} from 'node:fs'
import { tmpdir } from 'node:os'
import { basename, dirname, extname, join, relative } from 'node:path'
import { fileURLToPath } from 'node:url'
import { createHash } from 'node:crypto'
import { crc32, deflateRawSync, inflateRawSync } from 'node:zlib'

/**
 * `0034` D12 — kırmızı e2e yapıtı yüklenmeden önce maskelenir ve taranır (PM şartı (a)). Depo public: iz, HTML
 * rapor ve `host.log` CI sırrı, TOTP tohumu ya da oturum çerezi taşımamalı.
 *
 * Değer listesi koşunun kendisinden toplanır (desenle tahmin edilmez): kurulum parolası, iki anahtar, TOTP
 * tohumu, paylaşılan oturumun biriken çerezleri, testlerin KENDİ ürettiği sırlar (kendi hesabının tohumu ve
 * kurtarma kodları, bülten bağlantılarının `token`'ı — `e2e/giris.ts` `SIR_BIRIKIMI`), `YONETICI_PAROLA`, iki
 * biriktirme dosyasının adı ve `E2E_YAPIT_EK_SIRLAR` (satır başına bir değer; CI'da `secrets.*` kullanılırsa
 * buraya eklenir). Her değer düz, URL-kodlu, JSON kaçışlı, `\uXXXX` ve base64 (üç hizalama) biçimleriyle aranır.
 *
 * Yapıttan derlenen tohum (QA 2 BULGU-6): biriktirme yalnız tohumu OKUYAN yardımcıları görür; kurulumu başlatıp
 * tohumu yalnız ekranda gösteren bir test (ör. `evidence-0013` AC-10/AC-56) onu dosyaya hiç yazmaz. Bu yüzden
 * değer listesi, maskelemeden önce yapıtın kendisinden de beslenir: `two-factor-manual-secret` öğesinin metni
 * DOM anlık görüntüsünde (`["CODE",{"data-testid":"two-factor-manual-secret"},"<tohum>"]`, HTML biçimi) ve
 * aria anlık görüntüsünde (`error-context.md`, raporun `data/*.md`'si: `code [ref=…]: <Base32>`). Bulunan değer
 * listeye girer ve tüm biçimleriyle her yerde maskelenir; maskeleme kapalıyken tarama onu kırmızı basar.
 *
 * Yapısal maskeleme listeye EK: izdeki her `Cookie`/`Set-Cookie` başlığının değeri, `otpauth://` adresindeki
 * `secret=`, iki adımlı kurulum yanıtındaki `secret` alanı, `codes`/`recoveryCodes` dizileri, kurtarma kodu
 * biçimindeki her dize ve iki adımlı kurulumun kare kodu (SVG `path`'i). Açılan arşivler: her `trace.zip`, raporun
 * `data/*.zip`'leri ve `index.html`'e gömülü zip.
 *
 * Görüntü (QA 2 BULGU-1): tohum, kare kod ve kurtarma kodları ekranda da görünür; ekran karesi metin gibi
 * maskelenemez. İki adımlı kurulum ekranının DOM'u (anlık görüntüde `data-testid`) bulunan bir izde her görüntü
 * girdisi (`screencast/` kareleri, `attachments/`) boşaltılır; aynı klasördeki ve raporun `data/`'sındaki o
 * izin ekran görüntüleri silinir. Tarama bunu da denetler.
 *
 * Tarama maskelenmiş kopyada yapılır; bulunursa çıkış kodu 1'dir ve CI yükleme yapmaz. İleti dosya yolunu ve
 * değerin listedeki sırasını basar, değeri basmaz.
 *
 * Kullanım: `node scripts/e2e-yapit-maskele.mjs --cikti <klasör> [--host-log <dosya>] [--maskeleme-kapali]`
 */
const MASKE = '[maskeli]'
const IKILI = new Set(['.png', '.jpg', '.jpeg', '.webp', '.gif', '.ttf', '.woff', '.woff2', '.ico'])
/** `codes` ya da `recoveryCodes` dizisi (düz JSON ve JSON dizesi içinde kaçışlı). */
const KOD_DIZISI = /(\\?"(?:recoveryC|c)odes\\?"\s*:\s*\[)([^\]]*)(\])/g
const DIZI_DIZESI = /(\\?")(?:[^"\\]|\\(?!")[^"])*?(\\?")/g
/** Ürünün kurtarma kodu biçimi (`RecoveryCodeText`): dört dörtlü grup, alfabe 0/1/I/O'suz. */
const KURTARMA_KODU = /\b[A-HJ-NP-Z2-9]{4}(?:-[A-HJ-NP-Z2-9]{4}){3}\b/g
/** Kare kodun SVG yolu (`qrcode.react`): yalnız `M`/`h`/`v`/`H`/`V`/`z` ve sayılar, uzun. */
const KARE_KOD = /((?:\\?"d\\?"\s*:\s*\\?"|\bd=\\?"))M[MhvHVz0-9 ,.]{200,}/g
/** İki adımlı kurulum ekranının DOM'u (anlık görüntüde öznitelik olarak; `src/`'deki `getByTestId(...)` değil). */
const KURULUM_EKRANI =
  /data-testid(?:\\?"\s*:\s*\\?"|=\\?")(?:two-factor-manual-secret|two-factor-qr|recovery-codes)\\?"/
/** Elle giriş tohumunun öğesi: DOM anlık görüntüsü (JSON, kaçışlı ya da değil) ve HTML. */
const TOHUM_DOM =
  /\\?"data-testid\\?"\s*:\s*\\?"two-factor-manual-secret\\?"[^\]]*?\}\s*,\s*\\?"([^"\\]+)\\?"/g
const TOHUM_HTML = /data-testid=\\?"two-factor-manual-secret\\?"[^>]*>\s*([^<\s]+)\s*</g
/** Aria anlık görüntüsü öğe kimliğini taşımaz: `code` rolünde Base32 (RFC 4648, ≥16 karakter) metin. */
const TOHUM_ARIA = /\bcode(?: \[[^\]\n]*\])*:\s*"?([A-Z2-7]{16,}=*)"?/g
const kok = fileURLToPath(new URL('..', import.meta.url))
const arguman = argumanlar(process.argv.slice(2))
const cikti = arguman.get('--cikti')
const hostLog = arguman.get('--host-log')
const maskelemeKapali = arguman.has('--maskeleme-kapali')

if (!cikti) {
  console.error('--cikti gerekli.')
  process.exit(2)
}

// ---------------------------------------------------------------- kopya

rmSync(cikti, { recursive: true, force: true })
mkdirSync(cikti, { recursive: true })
if (hostLog !== undefined) {
  if (!existsSync(hostLog)) {
    console.error(`Host günlüğü yok: ${hostLog}`)
    process.exit(2)
  }
  cpSync(hostLog, join(cikti, 'host.log'))
}
for (const klasor of ['test-results', 'playwright-report']) {
  if (existsSync(join(kok, klasor)))
    cpSync(join(kok, klasor), join(cikti, klasor), { recursive: true })
}

// ---------------------------------------------------------------- değer listesi (kopyadan sonra: yapıttan derlenen tohum)

const liste = degerListesi()
const bicimler = liste.flatMap((deger, sira) =>
  bicimleri(deger.deger).map((b) => ({ b, sira, kaynak: deger.kaynak })),
)
bicimler.sort((x, y) => y.b.length - x.b.length)

// ---------------------------------------------------------------- maskeleme

let maskelenen = 0
let bosaltilan = 0
if (!maskelemeKapali) {
  // Önce: iki adımlı kurulum ekranını taşıyan izler ve onların ekran görüntüsü adları (içerik sha1'i).
  const { klasorler, adlar } = gorselIzleri(cikti)
  for (const dosya of dosyalar(cikti)) {
    if (gorselMi(readFileSync(dosya)) && gorselSilinir(dosya, klasorler, adlar)) {
      rmSync(dosya)
      bosaltilan++
    }
  }
  for (const dosya of dosyalar(cikti)) {
    const veri = readFileSync(dosya)
    const yeni = dosyaMaskele(dosya, veri)
    if (yeni !== null) writeFileSync(dosya, yeni)
  }
}

// ---------------------------------------------------------------- tarama

const bulgular = []
for (const dosya of dosyalar(cikti)) tara(relative(cikti, dosya), dosya, readFileSync(dosya))
{
  const { klasorler, adlar } = gorselIzleri(cikti)
  for (const dosya of dosyalar(cikti)) {
    if (gorselMi(readFileSync(dosya)) && gorselSilinir(dosya, klasorler, adlar))
      bulgular.push(
        `${relative(cikti, dosya)}: iki adımlı kurulum ekranını taşıyan izin ekran görüntüsü`,
      )
  }
}

console.log(
  `D12: ${liste.length} değer (${bicimler.length} biçim), ${maskelemeKapali ? 'maskeleme KAPALI' : `${maskelenen} yerde maskelendi, ${bosaltilan} görüntü silindi`}.`,
)
if (bulgular.length > 0) {
  console.error('D12 tarama KIRMIZI — yapıt yüklenmeyecek:')
  for (const bulgu of [...new Set(bulgular)]) console.error(`  ${bulgu}`)
  process.exit(1)
}
console.log(
  'D12 tarama yeşil: listedeki hiçbir değer, maskelenmemiş çerez başlığı, tohum, kurtarma kodu, kare kod ve iki adımlı kurulumun görüntüsü yok.',
)

// ================================================================ yardımcılar

function argumanlar(dizi) {
  const harita = new Map()
  for (let i = 0; i < dizi.length; i++) {
    if (!dizi[i].startsWith('--')) continue
    const sonraki = dizi[i + 1]
    if (sonraki === undefined || sonraki.startsWith('--')) {
      harita.set(dizi[i], '')
    } else {
      harita.set(dizi[i], sonraki)
      i++
    }
  }
  return harita
}

function degerListesi() {
  const degerler = []
  const ekle = (kaynak, deger) => {
    const temiz = (deger ?? '').trim()
    if (temiz.length >= 4 && !degerler.some((d) => d.deger === temiz))
      degerler.push({ kaynak, deger: temiz })
  }
  ekle('SEED_ADMIN_PASSWORD', process.env.SEED_ADMIN_PASSWORD)
  ekle('TWO_FACTOR_KEY', process.env.TWO_FACTOR_KEY)
  ekle('NEWSLETTER_SIGNING_KEY', process.env.NEWSLETTER_SIGNING_KEY)
  ekle('TOTP tohumu', oku(join(tmpdir(), 'cargall-e2e-ikinci-adim.txt')))
  for (const satir of oku(join(tmpdir(), 'cargall-e2e-sir-birikimi.txt')).split('\n'))
    ekle('testin ürettiği sır', satir)
  for (const satir of oku(join(tmpdir(), 'cargall-e2e-cerez-birikimi.txt')).split('\n'))
    ekle('oturum çerezi', satir)
  try {
    for (const cerez of JSON.parse(oku(join(tmpdir(), 'cargall-e2e-oturum.json')) || '[]'))
      ekle('oturum çerezi', cerez.value)
  } catch {
    // Oturum dosyası yoksa ya da bozuksa biriken liste yeterli.
  }
  const kurulum = oku(join(kok, 'e2e', 'global-setup.ts'))
  ekle('YONETICI_PAROLA', /export const YONETICI_PAROLA = '([^']+)'/.exec(kurulum)?.[1])
  // AC-46 — çerez biriktirme dosyasının ADI da yapıtta geçmez (izdeki `src/` giris.ts'i taşır).
  ekle('çerez biriktirme dosyasının adı', 'cargall-e2e-cerez-birikimi')
  ekle('sır biriktirme dosyasının adı', 'cargall-e2e-sir-birikimi')
  for (const satir of (process.env.E2E_YAPIT_EK_SIRLAR ?? '').split('\n'))
    ekle('E2E_YAPIT_EK_SIRLAR', satir)
  const tohumlar = new Set()
  for (const dosya of dosyalar(cikti)) tohumDerle(basename(dosya), readFileSync(dosya), tohumlar)
  for (const tohum of tohumlar) ekle('yapıttaki tohum (two-factor-manual-secret)', tohum)
  return degerler
}

/** BULGU-6 — yapıtta ekranda görünen elle giriş tohumları (izler, gömülü zip, aria/error-context). */
function tohumDerle(ad, veri, tohumlar) {
  if (ad.startsWith('src/')) return
  if (ad.endsWith('.zip')) {
    for (const g of zipOku(veri)) tohumDerle(g.ad, g.veri, tohumlar)
    return
  }
  if (ikiliMi(ad, veri)) return
  const metin = veri.toString('utf8')
  if (ad.endsWith('.html')) {
    for (const m of metin.matchAll(/data:application\/zip;base64,([A-Za-z0-9+/=]+)/g))
      for (const g of zipOku(Buffer.from(m[1], 'base64'))) tohumDerle(g.ad, g.veri, tohumlar)
  }
  for (const desen of [TOHUM_DOM, TOHUM_HTML, TOHUM_ARIA])
    for (const m of metin.matchAll(desen)) if (m[1] !== MASKE) tohumlar.add(m[1])
}

function oku(yol) {
  try {
    return readFileSync(yol, 'utf8')
  } catch {
    return ''
  }
}

function bicimleri(deger) {
  const sonuc = new Set([deger])
  const dene = (f) => {
    try {
      const v = f()
      if (v && v.length >= 4) sonuc.add(v)
    } catch {
      // Biçim bu değere uygulanamıyor (ör. geçersiz yüzde kodlaması).
    }
  }
  dene(() => encodeURIComponent(deger))
  dene(() => decodeURIComponent(deger))
  dene(() => JSON.stringify(deger).slice(1, -1))
  dene(() => [...deger].map((c) => `\\u${c.charCodeAt(0).toString(16).padStart(4, '0')}`).join(''))
  dene(() =>
    deger.replace(/[^A-Za-z0-9]/g, (c) => `\\u${c.charCodeAt(0).toString(16).padStart(4, '0')}`),
  )
  const baytlar = Buffer.from(deger, 'utf8')
  dene(() => baytlar.toString('base64'))
  // Daha büyük bir metnin içinde base64'lenmiş değer: üç hizanın her biri için yalnız değerin baytlarına bağlı
  // orta kısım (baştaki ve sondaki karışık dörtlüler atılır).
  for (let kayma = 0; kayma < 3; kayma++) {
    const b64 = Buffer.concat([Buffer.alloc(kayma), baytlar]).toString('base64')
    const bas = kayma === 0 ? 0 : 4
    const son = Math.floor((kayma + baytlar.length) / 3) * 4
    dene(() => b64.slice(bas, son))
  }
  return [...sonuc]
}

function* dosyalar(klasor) {
  for (const ad of readdirSync(klasor, { withFileTypes: true })) {
    const tam = join(klasor, ad.name)
    if (ad.isDirectory()) yield* dosyalar(tam)
    else yield tam
  }
}

function ikiliMi(ad, veri) {
  if (IKILI.has(extname(ad).toLowerCase())) return true
  return veri.subarray(0, 8000).includes(0)
}

/** Bir dosyanın maskelenmiş içeriği; değişiklik yoksa `null`. */
function dosyaMaskele(ad, veri) {
  if (ad.endsWith('.zip')) return zipMaskele(veri)
  if (ikiliMi(ad, veri)) return null
  let metin = veri.toString('utf8')
  if (ad.endsWith('.html')) {
    metin = metin.replace(/data:application\/zip;base64,([A-Za-z0-9+/=]+)/g, (_, b64) => {
      const girdiler = zipOku(Buffer.from(b64, 'base64')).map((g) => ({
        ad: g.ad,
        veri: girdiMaskele(g.ad, g.veri),
      }))
      return `data:application/zip;base64,${zipYaz(girdiler).toString('base64')}`
    })
  }
  const yeni = metinMaskele(ad, metin)
  return yeni === veri.toString('utf8') ? null : Buffer.from(yeni, 'utf8')
}

function zipMaskele(veri) {
  const girdiler = zipOku(veri)
  const kurulum = kurulumEkraniVar(girdiler)
  return zipYaz(
    girdiler.map((g) => {
      if (kurulum && gorselMi(g.veri)) {
        bosaltilan++
        return { ad: g.ad, veri: Buffer.alloc(0) }
      }
      return { ad: g.ad, veri: girdiMaskele(g.ad, g.veri) }
    }),
  )
}

function girdiMaskele(ad, veri) {
  if (ad.endsWith('.zip')) return zipMaskele(veri)
  if (ikiliMi(ad, veri)) return veri
  return Buffer.from(metinMaskele(ad, veri.toString('utf8')), 'utf8')
}

function metinMaskele(ad, metin) {
  let sonuc = metin
  // Yapısal: iz olaylarında (JSON satırları) Cookie/Set-Cookie başlıkları ve `cookies` dizileri.
  if (/\.(trace|network)$/.test(ad) || ad.endsWith('.json')) {
    sonuc = sonuc
      .split('\n')
      .map((satir) => {
        if (!satir.trim().startsWith('{') && !satir.trim().startsWith('[')) return satir
        try {
          const nesne = JSON.parse(satir)
          return cerezleriMaskele(nesne, null) ? JSON.stringify(nesne) : satir
        } catch {
          return satir
        }
      })
      .join('\n')
  }
  sonuc = sonuc
    .replace(/(otpauth:\/\/[^\s"'<>]*?[?&](?:amp;)?secret=)[^&\s"'<>\\]+/gi, `$1${MASKE}`)
    .replace(/("secret"\s*:\s*")[^"]*(")/g, `$1${MASKE}$2`)
    .replace(/(\\"secret\\"\s*:\s*\\")(?:[^"\\]|\\[^"])*(\\")/g, `$1${MASKE}$2`)
    .replace(
      KOD_DIZISI,
      (_, bas, govde, son) => `${bas}${govde.replace(DIZI_DIZESI, `$1${MASKE}$2`)}${son}`,
    )
    .replace(KURTARMA_KODU, MASKE)
    .replace(KARE_KOD, `$1${MASKE}`)
  for (const { b } of bicimler) {
    if (sonuc.includes(b)) sonuc = sonuc.split(b).join(MASKE)
  }
  if (sonuc !== metin) maskelenen++
  return sonuc
}

function gorselMi(veri) {
  return (
    (veri.length > 8 && veri.subarray(0, 8).equals(Buffer.from('89504e470d0a1a0a', 'hex'))) ||
    (veri.length > 3 && veri[0] === 0xff && veri[1] === 0xd8 && veri[2] === 0xff)
  )
}

function kurulumEkraniVar(girdiler) {
  return girdiler.some(
    (g) =>
      !g.ad.startsWith('src/') && !gorselMi(g.veri) && KURULUM_EKRANI.test(g.veri.toString('utf8')),
  )
}

/** Kurulum ekranını taşıyan izlerin klasörleri ve içlerindeki görüntülerin adları (`attachments/<sha1>`). */
function gorselIzleri(klasor) {
  const klasorler = new Set()
  const adlar = new Set()
  for (const dosya of dosyalar(klasor)) {
    if (!dosya.endsWith('.zip')) continue
    const girdiler = zipOku(readFileSync(dosya))
    if (!kurulumEkraniVar(girdiler)) continue
    klasorler.add(dirname(dosya))
    for (const g of girdiler) if (g.ad.startsWith('attachments/')) adlar.add(basename(g.ad))
  }
  return { klasorler, adlar }
}

/**
 * Zip dışındaki bir görüntü: kurulum ekranlı izle aynı `test-results/` klasöründeyse ya da adı (raporun `data/`'sı)
 * veya içeriğinin sha1'i o izin bir ekine eşitse.
 */
function gorselSilinir(dosya, klasorler, adlar) {
  const ad = basename(dosya).replace(/\.[^.]+$/, '')
  const ozet = createHash('sha1').update(readFileSync(dosya)).digest('hex')
  const rapor = dosya.includes(`${join('playwright-report', 'data')}`)
  return (!rapor && klasorler.has(dirname(dosya))) || adlar.has(ad) || adlar.has(ozet)
}

function cerezleriMaskele(dugum, ustAnahtar) {
  let degisti = false
  if (Array.isArray(dugum)) {
    for (const oge of dugum) degisti = cerezleriMaskele(oge, ustAnahtar) || degisti
    return degisti
  }
  if (dugum === null || typeof dugum !== 'object') return false
  if (typeof dugum.name === 'string' && typeof dugum.value === 'string') {
    if (/^(set-)?cookie$/i.test(dugum.name) || ustAnahtar === 'cookies') {
      if (dugum.value !== MASKE) {
        dugum.value = MASKE
        degisti = true
      }
    }
  }
  for (const [anahtar, deger] of Object.entries(dugum)) {
    if (/^(set-)?cookie$/i.test(anahtar) && typeof deger === 'string' && deger !== MASKE) {
      dugum[anahtar] = MASKE
      degisti = true
    } else {
      degisti = cerezleriMaskele(deger, anahtar) || degisti
    }
  }
  return degisti
}

function tara(yol, ad, veri) {
  if (ad.endsWith('.zip')) {
    const girdiler = zipOku(veri)
    const kurulum = kurulumEkraniVar(girdiler)
    for (const g of girdiler) {
      if (kurulum && gorselMi(g.veri))
        bulgular.push(`${yol} › ${g.ad}: iki adımlı kurulum ekranını taşıyan izde görüntü`)
      tara(`${yol} › ${g.ad}`, g.ad, g.veri)
    }
    return
  }
  if (ikiliMi(ad, veri)) return
  const metin = veri.toString('utf8')
  if (ad.endsWith('.html')) {
    let sira = 0
    for (const m of metin.matchAll(/data:application\/zip;base64,([A-Za-z0-9+/=]+)/g)) {
      for (const g of zipOku(Buffer.from(m[1], 'base64')))
        tara(`${yol} › gömülü zip ${sira} › ${g.ad}`, g.ad, g.veri)
      sira++
    }
  }
  for (const { b, sira, kaynak } of bicimler) {
    if (metin.includes(b)) bulgular.push(`${yol}: liste #${sira + 1} (${kaynak})`)
  }
  // Yapısal: listede olmayan TOTP tohumları (testin kendi kurduğu) ve iki adımlı kurulum yanıtları.
  for (const m of metin.matchAll(/otpauth:\/\/[^\s"'<>]*?[?&](?:amp;)?secret=([^&\s"'<>\\]+)/gi)) {
    if (m[1] !== MASKE) bulgular.push(`${yol}: maskelenmemiş otpauth secret=`)
  }
  for (const m of metin.matchAll(
    /"secret"\s*:\s*"([^"]*)"|\\"secret\\"\s*:\s*\\"((?:[^"\\]|\\[^"])*)\\"/g,
  )) {
    const deger = m[1] ?? m[2]
    if (deger !== MASKE && deger !== '') bulgular.push(`${yol}: maskelenmemiş "secret" alanı`)
  }
  for (const m of metin.matchAll(KOD_DIZISI)) {
    for (const d of m[2].matchAll(DIZI_DIZESI)) {
      if (!d[0].includes(MASKE) && d[0].replace(/\\?"/g, '') !== '')
        bulgular.push(`${yol}: maskelenmemiş codes/recoveryCodes dizisi`)
    }
  }
  if (KURTARMA_KODU.test(metin)) bulgular.push(`${yol}: kurtarma kodu biçiminde dize`)
  KURTARMA_KODU.lastIndex = 0
  if (KARE_KOD.test(metin)) bulgular.push(`${yol}: iki adımlı kurulumun kare kodu (SVG path)`)
  KARE_KOD.lastIndex = 0
  if (/\.(trace|network)$/.test(ad)) {
    for (const satir of metin.split('\n')) {
      if (!satir.trim().startsWith('{')) continue
      try {
        if (maskelenmemisCerez(JSON.parse(satir), null)) {
          bulgular.push(`${yol}: maskelenmemiş Cookie/Set-Cookie başlığı`)
          break
        }
      } catch {
        // JSON olmayan satır.
      }
    }
  }
}

function maskelenmemisCerez(dugum, ustAnahtar) {
  if (Array.isArray(dugum)) return dugum.some((oge) => maskelenmemisCerez(oge, ustAnahtar))
  if (dugum === null || typeof dugum !== 'object') return false
  if (typeof dugum.name === 'string' && typeof dugum.value === 'string') {
    if (
      (/^(set-)?cookie$/i.test(dugum.name) || ustAnahtar === 'cookies') &&
      dugum.value !== MASKE &&
      dugum.value !== ''
    )
      return true
  }
  return Object.entries(dugum).some(([anahtar, deger]) =>
    /^(set-)?cookie$/i.test(anahtar) && typeof deger === 'string'
      ? deger !== MASKE && deger !== ''
      : maskelenmemisCerez(deger, anahtar),
  )
}

// ---------------------------------------------------------------- zip (yalnız store ve deflate, zip64 yok)

function zipOku(veri) {
  let eocd = -1
  for (let i = veri.length - 22; i >= Math.max(0, veri.length - 65_557); i--) {
    if (veri.readUInt32LE(i) === 0x06054b50) {
      eocd = i
      break
    }
  }
  if (eocd < 0) throw new Error('zip sonu bulunamadı')
  const sayi = veri.readUInt16LE(eocd + 10)
  let konum = veri.readUInt32LE(eocd + 16)
  const girdiler = []
  for (let i = 0; i < sayi; i++) {
    if (veri.readUInt32LE(konum) !== 0x02014b50) throw new Error('zip merkez dizini bozuk')
    const yontem = veri.readUInt16LE(konum + 10)
    const sikisik = veri.readUInt32LE(konum + 20)
    const adUzunluk = veri.readUInt16LE(konum + 28)
    const ekUzunluk = veri.readUInt16LE(konum + 30)
    const notUzunluk = veri.readUInt16LE(konum + 32)
    const yerel = veri.readUInt32LE(konum + 42)
    if (sikisik === 0xffffffff || yerel === 0xffffffff) throw new Error('zip64 desteklenmiyor')
    const ad = veri.subarray(konum + 46, konum + 46 + adUzunluk).toString('utf8')
    const veriBas = yerel + 30 + veri.readUInt16LE(yerel + 26) + veri.readUInt16LE(yerel + 28)
    const ham = veri.subarray(veriBas, veriBas + sikisik)
    girdiler.push({ ad, veri: yontem === 8 ? inflateRawSync(ham) : Buffer.from(ham) })
    konum += 46 + adUzunluk + ekUzunluk + notUzunluk
  }
  return girdiler
}

function zipYaz(girdiler) {
  const yereller = []
  const merkez = []
  let konum = 0
  for (const { ad, veri } of girdiler) {
    const adBayt = Buffer.from(ad, 'utf8')
    const sikisik = deflateRawSync(veri)
    const crc = crc32(veri)
    const yerel = Buffer.alloc(30)
    yerel.writeUInt32LE(0x04034b50, 0)
    yerel.writeUInt16LE(20, 4)
    yerel.writeUInt16LE(0x0800, 6)
    yerel.writeUInt16LE(8, 8)
    yerel.writeUInt32LE(crc, 14)
    yerel.writeUInt32LE(sikisik.length, 18)
    yerel.writeUInt32LE(veri.length, 22)
    yerel.writeUInt16LE(adBayt.length, 26)
    yereller.push(yerel, adBayt, sikisik)
    const m = Buffer.alloc(46)
    m.writeUInt32LE(0x02014b50, 0)
    m.writeUInt16LE(20, 4)
    m.writeUInt16LE(20, 6)
    m.writeUInt16LE(0x0800, 8)
    m.writeUInt16LE(8, 10)
    m.writeUInt32LE(crc, 16)
    m.writeUInt32LE(sikisik.length, 20)
    m.writeUInt32LE(veri.length, 24)
    m.writeUInt16LE(adBayt.length, 28)
    m.writeUInt32LE(konum, 42)
    merkez.push(m, adBayt)
    konum += 30 + adBayt.length + sikisik.length
  }
  const merkezBayt = Buffer.concat(merkez)
  const son = Buffer.alloc(22)
  son.writeUInt32LE(0x06054b50, 0)
  son.writeUInt16LE(girdiler.length, 8)
  son.writeUInt16LE(girdiler.length, 10)
  son.writeUInt32LE(merkezBayt.length, 12)
  son.writeUInt32LE(konum, 16)
  return Buffer.concat([...yereller, merkezBayt, son])
}
