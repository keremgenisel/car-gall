import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, relative } from 'node:path'
import ts from 'typescript'
import { describe, expect, it } from 'vitest'

/**
 * `0031` iki kaynak kapısı, TypeScript sözdizimi ağacıyla (yorum ve metin içi eşleşme sayılmaz):
 *
 * <ol>
 *   <li><b>AC-28 / D6 — açık yönlendirme yok.</b> Panel kaynağı `returnUrl`, `returnTo`, `next`,
 *   `redirect`, `continue` ya da `from` adlı bir sorgu parametresini OKUMAZ.</li>
 *   <li><b>P12 (Proje Yöneticisi şartı) — oturum düştü bağlantısı.</b> Panel kaynağındaki her hata dalı
 *   (`catch` bloğu, `.catch(...)` geri çağrısı) `leaveIfSessionLost`'tan geçer ya da gerekçeli bir
 *   `oturum-düştü: muaf —` yorumu taşır. `.then(ok, hata)` ve `.catch(adlandırılmış)` biçimleri
 *   denetlenemediği için yasaktır.</li>
 * </ol>
 *
 * <p>Her "yok" ölçüsünün "var" eşi vardır (`0030` dersi): sabotaj kümesi kapının olağan biçimleri
 * gördüğünü, pozitif kontrol de taramanın boş geçmediğini ölçer.</p>
 */

const YASAK = ['returnurl', 'returnto', 'next', 'redirect', 'continue', 'from']
const MUAF = 'oturum-düştü: muaf —'
const YARDIMCI = 'leaveIfSessionLost'
const AYRISTIRMA = new Set(['split', 'match', 'matchAll', 'replace', 'replaceAll', 'slice', 'substring', 'substr', 'indexOf', 'includes', 'startsWith', 'endsWith', 'search', 'exec', 'test'])

function agac(kaynak: string, ad = 'kaynak.tsx'): ts.SourceFile {
  return ts.createSourceFile(ad, kaynak, ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX)
}

function gez(dugum: ts.Node, ziyaret: (d: ts.Node) => void) {
  ziyaret(dugum)
  ts.forEachChild(dugum, (cocuk) => gez(cocuk, ziyaret))
}

function yasakMi(metin: string): boolean {
  return YASAK.includes(metin.toLowerCase())
}

/** `location.search`, `window.location.search`, `document.location.search`, `location.href`. */
function konumSorgusuMu(ifade: ts.Expression): boolean {
  if (!ts.isPropertyAccessExpression(ifade) || !['search', 'href'].includes(ifade.name.text)) {
    return false
  }
  const alici = ifade.expression
  return (
    (ts.isIdentifier(alici) && alici.text === 'location') ||
    (ts.isPropertyAccessExpression(alici) && alici.name.text === 'location')
  )
}

// ---------------------------------------------------------------- kapı 1: AC-28

export function donusKapisiIhlalleri(kaynak: string): string[] {
  const kok = agac(kaynak)
  const ihlaller: string[] = []
  const satir = (d: ts.Node) => kok.getLineAndCharacterOfPosition(d.getStart()).line + 1

  gez(kok, (d) => {
    // A1 — `.get/.getAll/.has('next')`: alıcı ne olursa olsun (URLSearchParams, searchParams, FormData…).
    if (ts.isCallExpression(d) && ts.isPropertyAccessExpression(d.expression) && ['get', 'getAll', 'has'].includes(d.expression.name.text)) {
      const ilk = d.arguments[0]
      if (ilk !== undefined && ts.isStringLiteralLike(ilk) && yasakMi(ilk.text)) {
        ihlaller.push(`${satir(d)}: ${d.expression.name.text}('${ilk.text}')`)
      }
      // A1b — sorgu nesnesinde dinamik anahtar: kapsayan fonksiyonun parametresiyse dosyadaki her çağrı
      // sitesi çözülür. Map/Set'in `get(id)`'si sorgu nesnesi olmadığı için sayılmaz.
      if (ilk !== undefined && ts.isIdentifier(ilk) && sorguNesnesiMi(kok, d.expression.expression)) {
        for (const deger of parametreDegerleri(kok, d, ilk.text)) {
          if (deger === null) {
            ihlaller.push(`${satir(d)}: ${d.expression.name.text}(${ilk.text}) çözülemeyen anahtar`)
          } else if (yasakMi(deger)) {
            ihlaller.push(`${satir(d)}: ${d.expression.name.text}(${ilk.text} = '${deger}')`)
          }
        }
      }
    }

    // A2 — `location.search` ya da `location.href` elle ayrıştırılıyor (`split`, `match`, …).
    if (ts.isCallExpression(d) && ts.isPropertyAccessExpression(d.expression) && AYRISTIRMA.has(d.expression.name.text) && konumSorgusuMu(d.expression.expression)) {
      ihlaller.push(`${satir(d)}: location.${(d.expression.expression as ts.PropertyAccessExpression).name.text}.${d.expression.name.text}(…)`)
    }

    // A3 — düzenli ifade ya da metin `next=` biçiminde parametre arıyor.
    if ((ts.isRegularExpressionLiteral(d) || ts.isStringLiteralLike(d)) && YASAK.some((ad) => new RegExp(`(^|[^a-z0-9_])${ad}=`, 'i').test(d.text))) {
      ihlaller.push(`${satir(d)}: '${d.text}' parametre arıyor`)
    }

    // A4 — `Object.fromEntries(new URLSearchParams(...))` ya da `[...params]` ile özellik okuması.
    if (ts.isCallExpression(d) && d.expression.getText(kok) === 'Object.fromEntries' && d.arguments.some((arg) => arg.getText(kok).includes('URLSearchParams'))) {
      ihlaller.push(`${satir(d)}: Object.fromEntries(URLSearchParams)`)
    }
  })

  return ihlaller
}

/** Alıcı bir sorgu nesnesi mi: `URLSearchParams`/`searchParams` ifadesi ya da öyle kurulmuş bir değişken. */
function sorguNesnesiMi(kok: ts.SourceFile, alici: ts.Expression): boolean {
  const sorgu = (metin: string) => /URLSearchParams|searchParams/.test(metin)
  if (sorgu(alici.getText(kok))) {
    return true
  }
  if (!ts.isIdentifier(alici)) {
    return false
  }
  let kuruldu = false
  gez(kok, (d) => {
    if (ts.isVariableDeclaration(d) && ts.isIdentifier(d.name) && d.name.text === alici.text && d.initializer !== undefined && sorgu(d.initializer.getText(kok))) {
      kuruldu = true
    }
  })
  return kuruldu
}

/** `.get(anahtar)`'ın anahtarı kapsayan fonksiyonun parametresiyse, dosyadaki çağrılarda aldığı değerler (`null`: çözülemedi). */
function parametreDegerleri(kok: ts.SourceFile, cagri: ts.Node, ad: string): (string | null)[] {
  let fonksiyon: ts.Node | undefined = cagri.parent
  while (fonksiyon !== undefined && !ts.isFunctionLike(fonksiyon)) {
    fonksiyon = fonksiyon.parent
  }
  if (fonksiyon === undefined || !ts.isFunctionDeclaration(fonksiyon) || fonksiyon.name === undefined) {
    return [null]
  }
  const sira = fonksiyon.parameters.findIndex((p) => ts.isIdentifier(p.name) && p.name.text === ad)
  if (sira < 0) {
    return [null]
  }
  const fonksiyonAdi = fonksiyon.name.text
  const degerler: (string | null)[] = []
  gez(kok, (d) => {
    if (ts.isCallExpression(d) && ts.isIdentifier(d.expression) && d.expression.text === fonksiyonAdi) {
      const arg = d.arguments[sira]
      degerler.push(arg !== undefined && ts.isStringLiteralLike(arg) ? arg.text : null)
    }
  })
  return degerler
}

// ---------------------------------------------------------------- kapı 2: P12

export function oturumKapisiIhlalleri(kaynak: string): { ihlaller: string[]; dallar: number } {
  const kok = agac(kaynak)
  const ihlaller: string[] = []
  let dallar = 0
  const satir = (d: ts.Node) => kok.getLineAndCharacterOfPosition(d.getStart()).line + 1
  const tam = kok.getFullText()
  const gecer = (d: ts.Node) => {
    const metin = tam.slice(d.getFullStart(), d.getEnd())
    return metin.includes(MUAF) || cagiriyor(d)
  }

  gez(kok, (d) => {
    if (ts.isCatchClause(d)) {
      dallar += 1
      if (!gecer(d.block)) {
        ihlaller.push(`${satir(d)}: catch bloğu ${YARDIMCI}'tan geçmiyor`)
      }
    }

    if (ts.isCallExpression(d) && ts.isPropertyAccessExpression(d.expression)) {
      const ad = d.expression.name.text
      if (ad === 'catch') {
        dallar += 1
        const geri = d.arguments[0]
        if (geri === undefined || !(ts.isArrowFunction(geri) || ts.isFunctionExpression(geri))) {
          ihlaller.push(`${satir(d)}: .catch(…) satır içi fonksiyon değil; denetlenemez`)
        } else if (!gecer(geri.body)) {
          ihlaller.push(`${satir(d)}: .catch geri çağrısı ${YARDIMCI}'tan geçmiyor`)
        }
      }
      if (ad === 'then' && d.arguments.length >= 2) {
        dallar += 1
        ihlaller.push(`${satir(d)}: .then(ok, hata) biçimi yasak; .catch kullanın`)
      }
    }
  })

  return { ihlaller, dallar }
}

/** Gövde `leaveIfSessionLost(...)` çağrısını gerçekten içeriyor mu (yorumda geçmesi sayılmaz). */
function cagiriyor(govde: ts.Node): boolean {
  let bulundu = false
  gez(govde, (d) => {
    if (ts.isCallExpression(d) && ts.isIdentifier(d.expression) && d.expression.text === YARDIMCI) {
      bulundu = true
    }
  })
  return bulundu
}

// ---------------------------------------------------------------- panel kaynağı

const SRC = join(__dirname, '..', '..')

function dosyalar(dizin: string): string[] {
  return readdirSync(dizin).flatMap((ad) => {
    const yol = join(dizin, ad)
    return statSync(yol).isDirectory() ? dosyalar(yol) : [yol]
  })
}

/** AC-28'in tanımı: `src/app/admin/**`, `src/features/**\/admin/**`, `src/features/identity/**`, panel yardımcıları. */
function panelKaynagi(): string[] {
  return dosyalar(SRC)
    .map((yol) => relative(SRC, yol).split('\\').join('/'))
    .filter((yol) => /\.(ts|tsx)$/.test(yol) && !/\.test\.(ts|tsx)$/.test(yol))
    .filter(
      (yol) =>
        yol.startsWith('app/admin/') ||
        /^features\/[^/]+\/admin\//.test(yol) ||
        yol.startsWith('features/identity/') ||
        yol === 'shared/lib/adminSession.ts' ||
        yol === 'shared/lib/adminAccess.ts',
    )
}

function oku(yol: string): string {
  return readFileSync(join(SRC, yol), 'utf8')
}

describe('0031/AC-28 — panel kaynağı hiçbir dönüş parametresini okumaz', () => {
  it('panel kaynağında yasak parametre okuması yok', () => {
    const dosya = panelKaynagi()
    // Pozitif kontrol: tarama boş bir kümeyi geçmiyor.
    expect(dosya.length).toBeGreaterThan(50)
    expect(dosya).toContain('shared/lib/adminSession.ts')
    expect(dosya).toContain('features/dashboard/admin/DashboardPage.tsx')

    const bulgular = dosya.flatMap((yol) => donusKapisiIhlalleri(oku(yol)).map((ihlal) => `${yol}:${ihlal}`))
    expect(bulgular).toEqual([])
  })

  it('pozitif kontrol: kapı panelin GERÇEK sorgu okumasını (VehicleListPage page/sort/archived) görüyor ve çözüyor', () => {
    const kaynak = oku('features/catalog/admin/VehicleListPage.tsx')
    expect(kaynak).toMatch(/new URLSearchParams\(window\.location\.search\)\.get\(/)
    // Aynı okumaya yasak bir anahtar verilince kırmızı: kapı bu dosyanın biçimini görüyor.
    const bozuk = kaynak.replace(".get('sort')", ".get('next')")
    expect(bozuk).not.toBe(kaynak)
    expect(donusKapisiIhlalleri(bozuk).length).toBeGreaterThan(0)
  })

  it("pozitif kontrol: returnTarget sorgu dizesini TAŞIR ama okumaz; kapı onu ihlal saymaz", () => {
    const kaynak = oku('shared/lib/adminSession.ts')
    expect(kaynak).toContain('source.pathname + source.search')
    expect(donusKapisiIhlalleri(kaynak)).toEqual([])
  })

  describe('AC-29 sabotaj kümesi: her biçim kırmızı', () => {
    const kume: readonly [string, string][] = [
      ['URLSearchParams(location.search).get', "const h = new URLSearchParams(location.search).get('next')"],
      ['window.location.search', "const h = new URLSearchParams(window.location.search).get('returnUrl')"],
      ['URL(...).searchParams.get', "const h = new URL(window.location.href).searchParams.get('redirect')"],
      ['ara değişkenli searchParams', "const p = new URL(location.href).searchParams\nconst h = p.get('returnTo')"],
      ['büyük harf anahtar', "const h = new URLSearchParams(location.search).get('ReturnUrl')"],
      ['has', "if (new URLSearchParams(location.search).has('continue')) {}"],
      ['getAll', "const h = new URLSearchParams(location.search).getAll('from')"],
      ['dinamik anahtar, dosyadaki çağrı', "function oku(k: string) { return new URLSearchParams(location.search).get(k) }\nconst h = oku('next')"],
      ['dinamik anahtar, çözülemeyen', "function oku(k: string) { return new URLSearchParams(location.search).get(k) }\nconst h = oku(String(x))"],
      ['location.search.split', "const h = location.search.split('&')"],
      ['window.location.search.match', 'const h = window.location.search.match(/x=([^&]*)/)'],
      ['location.href.slice', "const h = location.href.slice(location.href.indexOf('?'))"],
      ['düzenli ifade next=', "const h = /[?&]next=([^&]+)/.exec(s)"],
      ['metin returnUrl=', "const i = s.indexOf('returnUrl=')"],
      ['Object.fromEntries', 'const { next } = Object.fromEntries(new URLSearchParams(location.search))'],
    ]
    for (const [ad, satir] of kume) {
      it(ad, () => {
        expect(donusKapisiIhlalleri(satir).length, satir).toBeGreaterThan(0)
      })
    }
  })

  describe('AC-29 "yok" eşi: olağan panel biçimleri yeşil', () => {
    const temiz: readonly [string, string][] = [
      ['izinli anahtar', "const s = new URLSearchParams(window.location.search).get('sort')"],
      ['dinamik anahtar, izinli çağrı', "function oku(k: string) { return new URLSearchParams(window.location.search).get(k) }\nconst p = oku('page')"],
      ['sorgu dizesi taşınır', 'const h = location.pathname + location.search'],
      ['yorumda geçmesi', "// new URLSearchParams(location.search).get('next')\nconst a = 1"],
      ['ilgisiz next değişkeni', 'const next = 1; setNext(next)'],
      ['Map.get', "const m = new Map<string, number>(); m.get('sort')"],
    ]
    for (const [ad, satir] of temiz) {
      it(ad, () => {
        expect(donusKapisiIhlalleri(satir), satir).toEqual([])
      })
    }
  })
})

describe('0031/P12 — panelin her hata dalı oturum düştü yardımcısından geçer', () => {
  it('panel kaynağında yardımcıdan geçmeyen hata dalı yok', () => {
    let toplam = 0
    const bulgular = panelKaynagi()
      .filter((yol) => yol !== 'shared/lib/adminSession.ts')
      .flatMap((yol) => {
        const { ihlaller, dallar } = oturumKapisiIhlalleri(oku(yol))
        toplam += dallar
        return ihlaller.map((ihlal) => `${yol}:${ihlal}`)
      })

    expect(bulgular).toEqual([])
    // Pozitif kontrol: tarama 56 bilinen dalı görüyor (53 bağlı + 3 muaf) ve Pano kutularının ortak dalı.
    expect(toplam).toBeGreaterThanOrEqual(57)
  })

  it('muaf dallar tam olarak üç ve her biri gerekçeli', () => {
    const muaflar = panelKaynagi().flatMap((yol) =>
      oku(yol)
        .split('\n')
        .filter((satir) => satir.includes(MUAF))
        .map(() => yol),
    )
    expect(muaflar.sort()).toEqual(['app/admin/AdminApp.tsx', 'features/identity/LoginPage.tsx', 'features/identity/TwoFactorPhase.tsx'])
  })

  describe('sabotaj kümesi: her biçim kırmızı', () => {
    const kume: readonly [string, string][] = [
      ['catch bloğu', 'async function f() { try { await g() } catch (cause) { setError(cause) } }'],
      ['bağlamasız catch', 'async function f() { try { await g() } catch { setError(true) } }'],
      ['.catch ok fonksiyonu', 'g().catch((cause: unknown) => { setError(cause) })'],
      ['.catch ifade gövdeli ok', 'g().catch(() => setError(true))'],
      ['.catch function', 'g().catch(function (cause) { setError(cause) })'],
      ['.catch adlandırılmış işleyici', 'g().catch(hataGoster)'],
      ['.then(ok, hata)', 'g().then(goster, (cause) => setError(cause))'],
      ['yardımcı yalnız yorumda', 'g().catch((cause) => { /* leaveIfSessionLost(cause) */ setError(cause) })'],
      ['başka ada sahip yardımcı', 'g().catch((cause) => { if (isSessionLost(cause)) { return } setError(cause) })'],
      ['iç içe: dış catch bağlı, iç catch değil', 'g().catch((cause) => { if (leaveIfSessionLost(cause)) { return } h().catch((e) => setError(e)) })'],
    ]
    for (const [ad, satir] of kume) {
      it(ad, () => {
        expect(oturumKapisiIhlalleri(satir).ihlaller.length, satir).toBeGreaterThan(0)
      })
    }
  })

  describe('"yok" eşi: bağlı ve muaf biçimler yeşil', () => {
    const temiz: readonly [string, string][] = [
      ['bağlı catch', 'async function f() { try { await g() } catch (cause) { if (leaveIfSessionLost(cause)) { return } setError(cause) } }'],
      ['bağlı .catch', "g().catch((cause: unknown) => { if (cause instanceof DOMException && cause.name === 'AbortError') { return } if (leaveIfSessionLost(cause)) { return } setError(cause) })"],
      ['muaf catch', 'async function f() { try { await g() } catch (cause) {\n  // oturum-düştü: muaf — giriş ekranı\n  setError(cause)\n} }'],
      ['.then tek argüman', 'g().then((x) => goster(x))'],
    ]
    for (const [ad, satir] of temiz) {
      it(ad, () => {
        expect(oturumKapisiIhlalleri(satir).ihlaller, satir).toEqual([])
      })
    }
  })
})
