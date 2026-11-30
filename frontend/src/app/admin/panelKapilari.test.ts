import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, relative } from 'node:path'
import ts from 'typescript'
import { describe, expect, it } from 'vitest'

/**
 * `0031` iki kaynak kapısı, TypeScript sözdizimi ağacıyla. Yorum ve metin içi eşleşme sayılmaz.
 *
 * <ol>
 *   <li><b>AC-28 / D6 — açık yönlendirme yok.</b> Kapı BÜTÜN `src`'yi tarar, yalnız panel dizinlerini
 *   değil (QA 2 BULGU-2). Sorgu kaynağına dokunan her dosya (`location.search/href/hash`,
 *   `location.toString()`, `location`'ın yapı bozumu, `document.URL`, `.searchParams`) izin listesinde
 *   ADIYLA ve gerekçesiyle durur. Hiçbir dosya `returnUrl`, `returnTo`, `next`, `redirect`, `continue` ya da
 *   `from` anahtarını okumaz. Sorgu nesnesi üzerinde yineleme (`for…of`, `forEach`, `entries`,
 *   `Object.fromEntries`, yayma) bütün anahtarları okuduğu için yasaktır.</li>
 *   <li><b>P12 (Proje Yöneticisi şartı) — oturum düştü bağlantısı.</b> Panel kaynağındaki her hata dalı
 *   (`catch` bloğu, `.catch(fn)`, `['catch'](fn)`) YAPISAL olarak bağlıdır. Yardımcı dalın ilk koşullu
 *   deyimidir; yalnız AbortError koruması ondan önce gelebilir. Biçimi
 *   `if (leaveIfSessionLost(<catch değişkeni>)) { return }`'dur. Yalnız o dalın kendi deyimi sayılır; içteki
 *   bir dal dışarıyı bağlamaz. `.then(ok, hata)` ve `Promise.allSettled` panel ekranlarında yasaktır.
 *   Muafiyet gerekçeli `oturum-düştü: muaf —` yorumuyla verilir.</li>
 * </ol>
 *
 * <p>Her "yok" ölçüsünün "var" eşi var (`0030` dersi): QA 2'nin kaçak biçimleri katalog satırıdır ve
 * her biri kırmızı verip dosyayı adıyla söyler.</p>
 */

const YASAK = ['returnurl', 'returnto', 'next', 'redirect', 'continue', 'from']
const MUAF = 'oturum-düştü: muaf —'
const YARDIMCI = 'leaveIfSessionLost'
/** `location`'ın sorgu dizesine dokunmayan üyeleri. */
const GUVENLI_KONUM = new Set([
  'pathname',
  'origin',
  'assign',
  'replace',
  'reload',
  'protocol',
  'host',
  'hostname',
  'port',
])
const YINELEME = new Set(['forEach', 'entries', 'keys', 'values'])

/**
 * AC-28 izin listesi: sorgu kaynağına meşru olarak dokunan dosyalar. Her girdi gerçekten dokunmalıdır;
 * bayat girdi kırmızı verir.
 */
const SORGU_IZINLI: Readonly<Record<string, string>> = {
  'features/catalog/useListUrlState.ts':
    "`0015` liste filtreleri ve sayfalama URL'de yaşar (frontend.md § 2)",
  'features/catalog/ComparePage.tsx': "karşılaştırma listesinin slug'ları adreste",
  'features/notifications/NewsletterConfirmPage.tsx': '`0018` bülten teyit belirteci',
  'features/notifications/NewsletterUnsubscribePage.tsx': '`0018` bülten çıkış belirteci',
  'app/LocaleSwitcher.tsx': 'dil değişiminde sorgu dizesi TAŞINIR, yorumlanmaz',
  'features/catalog/admin/VehicleListPage.tsx':
    'panel araç listesinin sayfa, sıralama ve arşiv durumu',
  'shared/lib/adminSession.ts': '`0031` D5 — dönüş adresi sorgu dizesini TAŞIR, yorumlamaz',
  'features/leads/admin/LeadListPage.tsx':
    '`0032` D14 — talep listesinin sayfası; adreste yalnız `?page=` (D23)',
}

/**
 * AC-28 anahtar kaynağı izin listesi: anahtarı sabit olmayan sorgu okuması yalnız bu dosyalarda olabilir, çünkü
 * anahtarlar adı verilen VERİ kaynağından gelir. Kapı o kaynağın bütün değerlerini ayrıca denetler.
 */
const ANAHTAR_KAYNAGI: Readonly<Record<string, string>> = {
  'features/catalog/listUrlState.ts': 'features/catalog/listQueryParams.json',
}

function agac(kaynak: string, ad: string): ts.SourceFile {
  return ts.createSourceFile(
    ad,
    kaynak,
    ts.ScriptTarget.Latest,
    true,
    ad.endsWith('.tsx') ? ts.ScriptKind.TSX : ts.ScriptKind.TS,
  )
}

function gez(dugum: ts.Node, ziyaret: (d: ts.Node) => void) {
  ziyaret(dugum)
  ts.forEachChild(dugum, (cocuk) => gez(cocuk, ziyaret))
}

/** Sabit dize: metin, şablon (yer tutucusuz) ya da bunların `+` ile birleşimi; değilse `null`. */
function sabitDize(ifade: ts.Expression): string | null {
  if (ts.isStringLiteralLike(ifade)) {
    return ifade.text
  }
  if (ts.isParenthesizedExpression(ifade)) {
    return sabitDize(ifade.expression)
  }
  if (ts.isBinaryExpression(ifade) && ifade.operatorToken.kind === ts.SyntaxKind.PlusToken) {
    const sol = sabitDize(ifade.left)
    const sag = sabitDize(ifade.right)
    return sol !== null && sag !== null ? sol + sag : null
  }
  return null
}

/** `.ad` ya da `['ad']` biçiminde çağrılan üye adı. */
function uyeAdi(cagri: ts.CallExpression): string | null {
  const ifade = cagri.expression
  if (ts.isPropertyAccessExpression(ifade)) {
    return ifade.name.text
  }
  if (ts.isElementAccessExpression(ifade)) {
    return sabitDize(ifade.argumentExpression)
  }
  return null
}

function alici(cagri: ts.CallExpression): ts.Expression | null {
  const ifade = cagri.expression
  return ts.isPropertyAccessExpression(ifade) || ts.isElementAccessExpression(ifade)
    ? ifade.expression
    : null
}

function konumMu(ifade: ts.Node): boolean {
  return (
    (ts.isIdentifier(ifade) && ifade.text === 'location') ||
    (ts.isPropertyAccessExpression(ifade) && ifade.name.text === 'location')
  )
}

// ---------------------------------------------------------------- kapı 1: AC-28

/** Dosya sorgu kaynağına dokunuyor mu; dokunduğu satırlar. */
function sorguKaynaklari(kok: ts.SourceFile): number[] {
  const satirlar: number[] = []
  const satir = (d: ts.Node) => kok.getLineAndCharacterOfPosition(d.getStart()).line + 1
  gez(kok, (d) => {
    // `location` ya da `x.location`: değer olarak kullanılıyorsa ya da güvenli olmayan bir üyesi seçiliyorsa
    // dokunuyor. `window.location`'daki ad tanımlayıcısı ve nesne/tip adları sayılmaz.
    if (
      konumMu(d) &&
      !(ts.isIdentifier(d) && ts.isPropertyAccessExpression(d.parent) && d.parent.name === d)
    ) {
      const ust = d.parent
      const adDegil =
        ts.isPropertyAssignment(ust) && ust.name === d
          ? false
          : !(ts.isBindingElement(ust) || ts.isParameter(ust) || ts.isVariableDeclaration(ust)) ||
            (ust as ts.VariableDeclaration).initializer === d
      if (adDegil) {
        if (ts.isPropertyAccessExpression(ust) && ust.expression === d) {
          if (!GUVENLI_KONUM.has(ust.name.text)) {
            satirlar.push(satir(d))
          }
        } else {
          satirlar.push(satir(d))
        }
      }
    }
    if (
      ts.isPropertyAccessExpression(d) &&
      d.name.text === 'URL' &&
      ts.isIdentifier(d.expression) &&
      d.expression.text === 'document'
    ) {
      satirlar.push(satir(d))
    }
    if (ts.isPropertyAccessExpression(d) && ['documentURI', 'baseURI'].includes(d.name.text)) {
      satirlar.push(satir(d))
    }
    if (ts.isPropertyAccessExpression(d) && d.name.text === 'searchParams') {
      satirlar.push(satir(d))
    }
  })
  return satirlar
}

/** Alıcı bir sorgu nesnesi mi: `URLSearchParams`/`searchParams` ifadesi ya da öyle kurulmuş bir değişken. */
function sorguNesnesiMi(kok: ts.SourceFile, ifade: ts.Expression): boolean {
  // Yalnız nesnenin KENDİSİ: `new URLSearchParams(…)` ya da `x.searchParams`. `getAll(…)` gibi bir çağrının
  // sonucu artık değerler dizisidir, sorgu nesnesi değil.
  const dogrudan = (e: ts.Expression): boolean =>
    (ts.isNewExpression(e) && e.expression.getText(kok) === 'URLSearchParams') ||
    (ts.isPropertyAccessExpression(e) && e.name.text === 'searchParams') ||
    (ts.isParenthesizedExpression(e) && dogrudan(e.expression))
  if (dogrudan(ifade)) {
    return true
  }
  if (!ts.isIdentifier(ifade)) {
    return false
  }
  const sorgu = (metin: string) => /URLSearchParams|searchParams/.test(metin)
  let kuruldu = false
  gez(kok, (d) => {
    if (
      ts.isVariableDeclaration(d) &&
      ts.isIdentifier(d.name) &&
      d.name.text === ifade.text &&
      d.initializer !== undefined &&
      dogrudan(d.initializer)
    ) {
      kuruldu = true
    }
    if (
      ts.isParameter(d) &&
      ts.isIdentifier(d.name) &&
      d.name.text === ifade.text &&
      d.type !== undefined &&
      sorgu(d.type.getText(kok))
    ) {
      kuruldu = true
    }
  })
  return kuruldu
}

/** Anahtar kapsayan fonksiyonun parametresiyse dosyadaki çağrılarda aldığı değerler (`null`: çözülemedi). */
function parametreDegerleri(kok: ts.SourceFile, cagri: ts.Node, ad: string): (string | null)[] {
  let fonksiyon: ts.Node | undefined = cagri.parent
  while (fonksiyon !== undefined && !ts.isFunctionLike(fonksiyon)) {
    fonksiyon = fonksiyon.parent
  }
  if (
    fonksiyon === undefined ||
    !ts.isFunctionDeclaration(fonksiyon) ||
    fonksiyon.name === undefined
  ) {
    return [null]
  }
  const sira = fonksiyon.parameters.findIndex((p) => ts.isIdentifier(p.name) && p.name.text === ad)
  if (sira < 0) {
    return [null]
  }
  const fonksiyonAdi = fonksiyon.name.text
  const degerler: (string | null)[] = []
  gez(kok, (d) => {
    if (
      ts.isCallExpression(d) &&
      ts.isIdentifier(d.expression) &&
      d.expression.text === fonksiyonAdi
    ) {
      const arg = d.arguments[sira]
      degerler.push(arg === undefined ? null : sabitDize(arg))
    }
  })
  return degerler.length === 0 ? [null] : degerler
}

export function donusKapisiIhlalleri(yol: string, kaynak: string): string[] {
  const kok = agac(kaynak, yol)
  const ihlaller: string[] = []
  const satir = (d: ts.Node) => kok.getLineAndCharacterOfPosition(d.getStart()).line + 1
  const bildir = (d: ts.Node, ne: string) => ihlaller.push(`${yol}:${satir(d)}: ${ne}`)

  // R5 — sorgu kaynağına dokunan dosya izin listesinde olmalı.
  const kaynaklar = sorguKaynaklari(kok)
  if (kaynaklar.length > 0 && !(yol in SORGU_IZINLI)) {
    ihlaller.push(`${yol}:${kaynaklar.join(',')}: sorgu kaynağına dokunuyor, izin listesinde değil`)
  }

  gez(kok, (d) => {
    if (ts.isCallExpression(d)) {
      const ad = uyeAdi(d)
      const kim = alici(d)

      // R1 — `.get/.getAll/.has(<sabit yasak anahtar>)`, alıcı ne olursa olsun; birleştirilmiş anahtar da.
      if (ad !== null && ['get', 'getAll', 'has'].includes(ad)) {
        const ilk = d.arguments[0]
        const anahtar = ilk === undefined ? null : sabitDize(ilk)
        if (anahtar !== null && YASAK.includes(anahtar.toLowerCase())) {
          bildir(d, `${ad}('${anahtar}') yasak anahtarı okuyor`)
        }
        // R2 — sorgu nesnesinde sabit olmayan anahtar: dosyadaki her çağrı sitesi çözülmeli.
        if (
          ilk !== undefined &&
          anahtar === null &&
          kim !== null &&
          sorguNesnesiMi(kok, kim) &&
          !(yol in ANAHTAR_KAYNAGI)
        ) {
          const degerler = ts.isIdentifier(ilk) ? parametreDegerleri(kok, d, ilk.text) : [null]
          for (const deger of degerler) {
            if (deger === null) {
              bildir(d, `${ad}(${ilk.getText(kok)}) çözülemeyen anahtar`)
            } else if (YASAK.includes(deger.toLowerCase())) {
              bildir(d, `${ad}(${ilk.getText(kok)} = '${deger}') yasak anahtarı okuyor`)
            }
          }
        }
      }

      // R3 — sorgu nesnesi üzerinde yineleme: bütün anahtarları okur.
      if (ad !== null && YINELEME.has(ad) && kim !== null && sorguNesnesiMi(kok, kim)) {
        bildir(d, `sorgu nesnesi üzerinde ${ad}()`)
      }
      if (
        d.expression.getText(kok) === 'Object.fromEntries' &&
        d.arguments.some((arg) => sorguNesnesiMi(kok, arg))
      ) {
        bildir(d, 'Object.fromEntries(sorgu nesnesi)')
      }
    }
    if (ts.isForOfStatement(d) && sorguNesnesiMi(kok, d.expression)) {
      bildir(d, 'for…of sorgu nesnesi')
    }
    if ((ts.isSpreadElement(d) || ts.isSpreadAssignment(d)) && sorguNesnesiMi(kok, d.expression)) {
      bildir(d, 'sorgu nesnesi yayılıyor')
    }

    // R4 — düzenli ifade ya da metin `next=` biçiminde parametre arıyor.
    if (
      (ts.isRegularExpressionLiteral(d) || ts.isStringLiteralLike(d)) &&
      YASAK.some((ad) => new RegExp(`(^|[^a-z0-9_])${ad}=`, 'i').test(d.text))
    ) {
      bildir(d, `'${d.text}' parametre arıyor`)
    }
  })

  return ihlaller
}

// ---------------------------------------------------------------- kapı 2: P12

function panelDosyasiMi(yol: string): boolean {
  return (
    (yol.startsWith('app/admin/') ||
      /^features\/[^/]+\/admin\//.test(yol) ||
      yol.startsWith('features/identity/')) &&
    !/\.test\.(ts|tsx)$/.test(yol)
  )
}

/** `return` ya da yalnız `return` taşıyan blok. */
function yalnizDonus(deyim: ts.Statement): boolean {
  if (ts.isReturnStatement(deyim)) {
    return deyim.expression === undefined
  }
  return ts.isBlock(deyim) && deyim.statements.length === 1 && yalnizDonus(deyim.statements[0]!)
}

/** `if (… AbortError …) { return }`: yardımcıdan önce gelebilecek tek deyim. */
function iptalKorumasi(deyim: ts.Statement, kok: ts.SourceFile): boolean {
  return (
    ts.isIfStatement(deyim) &&
    deyim.expression.getText(kok).includes("'AbortError'") &&
    deyim.elseStatement === undefined &&
    yalnizDonus(deyim.thenStatement)
  )
}

/** `if (leaveIfSessionLost(<degisken>)) { return }`. */
function yardimciDeyimi(deyim: ts.Statement | undefined, degisken: string): boolean {
  if (
    deyim === undefined ||
    !ts.isIfStatement(deyim) ||
    deyim.elseStatement !== undefined ||
    !yalnizDonus(deyim.thenStatement)
  ) {
    return false
  }
  const kosul = deyim.expression
  return (
    ts.isCallExpression(kosul) &&
    ts.isIdentifier(kosul.expression) &&
    kosul.expression.text === YARDIMCI &&
    kosul.arguments.length === 1 &&
    ts.isIdentifier(kosul.arguments[0]!) &&
    (kosul.arguments[0] as ts.Identifier).text === degisken
  )
}

export function oturumKapisiIhlalleri(
  yol: string,
  kaynak: string,
): { ihlaller: string[]; dallar: number } {
  if (!panelDosyasiMi(yol)) {
    return { ihlaller: [], dallar: 0 }
  }
  const kok = agac(kaynak, yol)
  const ihlaller: string[] = []
  let dallar = 0
  const satir = (d: ts.Node) => kok.getLineAndCharacterOfPosition(d.getStart()).line + 1
  const bildir = (d: ts.Node, ne: string) => ihlaller.push(`${yol}:${satir(d)}: ${ne}`)

  /** Dalın kendi deyimleri: yalnız dışarıdaki sıra sayılır. */
  const denetle = (dugum: ts.Node, degisken: string | null, govde: ts.Block | null) => {
    dallar += 1
    if (
      govde !== null &&
      kok.getFullText().slice(govde.getFullStart(), govde.getEnd()).includes(MUAF)
    ) {
      return
    }
    if (degisken === null || govde === null) {
      bildir(dugum, `hata dalının değişkeni ya da blok gövdesi yok; ${YARDIMCI} bağlanamaz`)
      return
    }
    const deyimler = govde.statements
    const ilk = deyimler[0] !== undefined && iptalKorumasi(deyimler[0], kok) ? 1 : 0
    if (!yardimciDeyimi(deyimler[ilk], degisken)) {
      bildir(
        dugum,
        `hata dalının ilk koşullu deyimi if (${YARDIMCI}(${degisken})) { return } değil`,
      )
    }
  }

  gez(kok, (d) => {
    if (ts.isCatchClause(d)) {
      const ad =
        d.variableDeclaration !== undefined && ts.isIdentifier(d.variableDeclaration.name)
          ? d.variableDeclaration.name.text
          : null
      denetle(d, ad, d.block)
    }

    if (ts.isCallExpression(d)) {
      const ad = uyeAdi(d)
      if (ad === 'catch') {
        const geri = d.arguments[0]
        if (geri === undefined || !(ts.isArrowFunction(geri) || ts.isFunctionExpression(geri))) {
          dallar += 1
          bildir(d, '.catch(…) satır içi fonksiyon değil; denetlenemez')
        } else {
          const p = geri.parameters[0]
          denetle(
            d,
            p !== undefined && ts.isIdentifier(p.name) ? p.name.text : null,
            ts.isBlock(geri.body) ? geri.body : null,
          )
        }
      }
      if (ad === 'then' && d.arguments.length >= 2) {
        dallar += 1
        bildir(d, '.then(ok, hata) biçimi yasak; .catch kullanın')
      }
      if (
        d.expression.getText(kok).replace(/\s/g, '') === 'Promise.allSettled' ||
        ad === 'allSettled'
      ) {
        dallar += 1
        bildir(d, 'Promise.allSettled panel ekranlarında yasak; rejected dalı denetlenemez')
      }
    }
  })

  return { ihlaller, dallar }
}

// ---------------------------------------------------------------- kaynak

const SRC = join(process.cwd(), 'src')

function dosyalar(dizin: string): string[] {
  return readdirSync(dizin).flatMap((ad) => {
    const yol = join(dizin, ad)
    return statSync(yol).isDirectory() ? dosyalar(yol) : [yol]
  })
}

function kaynakDosyalari(): string[] {
  return dosyalar(SRC)
    .map((yol) => relative(SRC, yol).split('\\').join('/'))
    .filter(
      (yol) => /\.(ts|tsx)$/.test(yol) && !/\.test\.(ts|tsx)$/.test(yol) && !yol.endsWith('.d.ts'),
    )
}

function oku(yol: string): string {
  return readFileSync(join(SRC, yol), 'utf8')
}

const QA_PANEL = 'features/qasabotaj/admin/QaSabotaj.tsx'
const QA_LIB = 'shared/lib/qaQuery.ts'

// ---------------------------------------------------------------- AC-28

describe('0031/AC-28 — hiçbir kaynak dönüş parametresi okumaz; sorgu kaynağı izin listesinde', () => {
  it('bütün src yeşil', () => {
    const dosya = kaynakDosyalari()
    // Pozitif kontrol: tarama panelle sınırlı değil, vitrini de görüyor.
    expect(dosya.length).toBeGreaterThan(150)
    expect(dosya).toContain('features/catalog/useListUrlState.ts')
    expect(dosya).toContain('features/dashboard/admin/DashboardPage.tsx')

    expect(dosya.flatMap((yol) => donusKapisiIhlalleri(yol, oku(yol)))).toEqual([])
  })

  it('anahtar kaynağı izin listesi: veri kaynağındaki hiçbir anahtar yasak değil ve dosya kaynağı gerçekten içe aktarıyor', () => {
    for (const [yol, veri] of Object.entries(ANAHTAR_KAYNAGI)) {
      const degerler = Object.values(JSON.parse(oku(veri)) as Record<string, string>)
      expect(degerler.length, veri).toBeGreaterThan(0)
      expect(
        degerler.filter((deger) => YASAK.includes(deger.toLowerCase())),
        veri,
      ).toEqual([])
      expect(oku(yol), yol).toContain(veri.split('/').pop()!)
    }
    // "Var" eşi: kaynak dosyası anahtar izin listesinden çıkınca dinamik okumaları kırmızı.
    const yol = 'features/catalog/listUrlState.ts'
    const kopya = 'features/catalog/listUrlState.kopya.ts'
    expect(
      donusKapisiIhlalleri(kopya, oku(yol)).some((ihlal) => ihlal.includes('çözülemeyen anahtar')),
    ).toBe(true)
  })

  it('izin listesinin her girdisi var olan ve sorgu kaynağına GERÇEKTEN dokunan bir dosya (bayat girdi yok)', () => {
    for (const yol of Object.keys(SORGU_IZINLI)) {
      expect(sorguKaynaklari(agac(oku(yol), yol)).length, yol).toBeGreaterThan(0)
    }
  })

  it('pozitif kontrol: meşru okumalar izin listesinden çıkınca kırmızı ve dosyayı adıyla söyler', () => {
    for (const yol of Object.keys(SORGU_IZINLI)) {
      const kopya = `${yol.replace(/\.(tsx?)$/, '')}.kopya.${yol.endsWith('tsx') ? 'tsx' : 'ts'}`
      const ihlaller = donusKapisiIhlalleri(kopya, oku(yol))
      expect(
        ihlaller.some(
          (ihlal) => ihlal.startsWith(`${kopya}:`) && ihlal.includes('izin listesinde değil'),
        ),
        yol,
      ).toBe(true)
    }
  })

  it("pozitif kontrol: VehicleListPage'in gerçek okumasına yasak anahtar verilince kırmızı", () => {
    const yol = 'features/catalog/admin/VehicleListPage.tsx'
    const kaynak = oku(yol)
    const bozuk = kaynak.replace(".get('sort')", ".get('next')")
    expect(bozuk).not.toBe(kaynak)
    expect(donusKapisiIhlalleri(yol, bozuk).some((ihlal) => ihlal.startsWith(`${yol}:`))).toBe(true)
  })

  /**
   * QA 2'nin kaçak biçimleri (#156, BULGU-2), QA 2'nin dosyalarında. Her biri kırmızı verir ve dosyayı adıyla söyler.
   * 17–18 DEV'in varyantları. İzin listesindeki bir dosyada da kırmızı kalması gereken biçimler ayrıca o yolla koşar.
   */
  const katalog: readonly [string, string, string][] = [
    [
      "QA 8: okuma shared/lib yardımcısında, panelden readParam('next')",
      QA_LIB,
      "export function readParam(k: string) { return new URLSearchParams(location.search).get(k) }\nexport const h = readParam('next')",
    ],
    [
      'QA 8 (panel tarafı): panel yardımcıyı yasak anahtarla çağırır',
      QA_PANEL,
      "import { readParam } from '../../../shared/lib/qaQuery'\nfunction oku(p: URLSearchParams, k: string) { return p.get(k) }\nexport const h = readParam('next') ?? oku(new URLSearchParams(), 'next')",
    ],
    [
      'QA 9: ara değişken + Object.fromEntries',
      QA_PANEL,
      'const p = new URLSearchParams(location.search)\nexport const h = Object.fromEntries(p).next',
    ],
    [
      'QA 9 (izinli dosyada)',
      'features/catalog/admin/VehicleListPage.tsx',
      'const p = new URLSearchParams(window.location.search)\nexport const h = Object.fromEntries(p)',
    ],
    [
      'QA 10: for…of new URLSearchParams(location.search)',
      QA_PANEL,
      'export function f() { for (const [k, v] of new URLSearchParams(location.search)) { if (k) return v } }',
    ],
    [
      'QA 10 (izinli dosyada)',
      'features/catalog/admin/VehicleListPage.tsx',
      'export function f() { for (const [k, v] of new URLSearchParams(window.location.search)) { if (k) return v } }',
    ],
    [
      'QA 11: new URLSearchParams(location.search).forEach',
      QA_PANEL,
      'export function f(cb: (v: string) => void) { new URLSearchParams(location.search).forEach(cb) }',
    ],
    [
      'QA 11 (izinli dosyada)',
      'features/catalog/admin/VehicleListPage.tsx',
      'export function f(cb: (v: string) => void) { new URLSearchParams(window.location.search).forEach(cb) }',
    ],
    [
      'QA 12: yapı bozumu const { search } = location',
      QA_PANEL,
      "const { search } = location\nexport const h = search.split('&')",
    ],
    ['QA 13: document.URL.split', QA_PANEL, "export const h = document.URL.split('?')[1]"],
    [
      'QA 14: location.toString().split',
      QA_PANEL,
      "export const h = location.toString().split('?')[1]",
    ],
    [
      'QA 15: decodeURIComponent(location.search).split',
      QA_PANEL,
      "export const h = decodeURIComponent(location.search).split('&')",
    ],
    [
      "QA 16: birleştirilmiş anahtar .get('ne' + 'xt')",
      QA_PANEL,
      "export const h = new URLSearchParams(location.search).get('ne' + 'xt')",
    ],
    [
      'QA 16 (izinli dosyada)',
      'features/catalog/admin/VehicleListPage.tsx',
      "export const h = new URLSearchParams(window.location.search).get('ne' + 'xt')",
    ],
    [
      'DEV 17: new URL(location.href).searchParams dinamik anahtarla',
      QA_LIB,
      'export function oku(k: string) { return new URL(window.location.href).searchParams.get(k) }',
    ],
    ['DEV 18: location.href.split', QA_PANEL, "export const h = location.href.split('?')[1]"],
    ['DEV: window.location yayılıyor', QA_PANEL, 'export const h = { ...window.location }'],
    ['DEV: String(location)', QA_PANEL, "export const h = String(location).split('?')"],
  ]

  for (const [ad, yol, kaynak] of katalog) {
    it(`kaçak biçim kırmızı: ${ad}`, () => {
      const ihlaller = donusKapisiIhlalleri(yol, kaynak)
      expect(ihlaller.length, kaynak).toBeGreaterThan(0)
      expect(
        ihlaller.every((ihlal) => ihlal.startsWith(`${yol}:`)),
        ihlaller.join('\n'),
      ).toBe(true)
    })
  }

  const temiz: readonly [string, string, string][] = [
    [
      'izinli dosyada izinli anahtar',
      'features/catalog/admin/VehicleListPage.tsx',
      "export const s = new URLSearchParams(window.location.search).get('sort')",
    ],
    [
      'izinli dosyada dinamik anahtar, çözülen izinli çağrı',
      'features/catalog/admin/VehicleListPage.tsx',
      "function oku(k: string) { return new URLSearchParams(window.location.search).get(k) }\nexport const p = oku('page')",
    ],
    [
      'panelde yalnız güvenli konum üyeleri',
      QA_PANEL,
      "export const h = window.location.pathname\nwindow.location.assign('/admin')",
    ],
    [
      'yorumda geçmesi',
      QA_PANEL,
      "// new URLSearchParams(location.search).get('next')\nexport const a = 1",
    ],
    [
      'ilgisiz next değişkeni ve Map.get',
      QA_PANEL,
      "const next = 1\nconst m = new Map<string, number>()\nexport const b = m.get('sort') ?? next",
    ],
    [
      'sorgu nesnesi kurmak (okumadan)',
      QA_PANEL,
      "const q = new URLSearchParams()\nq.set('page', '2')\nexport const s = q.toString()",
    ],
  ]

  for (const [ad, yol, kaynak] of temiz) {
    it(`"yok" eşi yeşil: ${ad}`, () => {
      expect(donusKapisiIhlalleri(yol, kaynak)).toEqual([])
    })
  }
})

// ---------------------------------------------------------------- P12

describe('0031/P12 — panelin her hata dalı yapısal olarak oturum düştü yardımcısından geçer', () => {
  it('panel kaynağında bağlanmamış hata dalı yok', () => {
    let toplam = 0
    const bulgular = kaynakDosyalari().flatMap((yol) => {
      const { ihlaller, dallar } = oturumKapisiIhlalleri(yol, oku(yol))
      toplam += dallar
      return ihlaller
    })

    expect(bulgular).toEqual([])
    // Pozitif kontrol: 53 bağlı + 3 muaf + kutuların ortak dalı.
    expect(toplam).toBeGreaterThanOrEqual(57)
  })

  it('muaf dallar tam olarak üç ve her biri gerekçeli', () => {
    const muaflar = kaynakDosyalari()
      .filter(panelDosyasiMi)
      .flatMap((yol) =>
        oku(yol)
          .split('\n')
          .filter((satir) => satir.includes(MUAF))
          .map(() => yol),
      )
    expect(muaflar.sort()).toEqual([
      'app/admin/AdminApp.tsx',
      'features/identity/LoginPage.tsx',
      'features/identity/TwoFactorPhase.tsx',
    ])
  })

  it('panel dışındaki dosya kapsam dışı (vitrin hata dalları bu kapının konusu değil)', () => {
    expect(
      oturumKapisiIhlalleri('features/catalog/ComparePage.tsx', 'g().catch(() => setError(true))')
        .ihlaller,
    ).toEqual([])
  })

  /** QA 2'nin kaçak biçimleri (#156, BULGU-2) ve DEV varyantları; hepsi `features/qasabotaj/admin/QaSabotaj.tsx`'te. */
  const katalog: readonly [string, string][] = [
    [
      'QA 1: yardımcı hatadan SONRA',
      'async function f() { try { await g() } catch (c) { setError(c); leaveIfSessionLost(c) } }',
    ],
    [
      'QA 2: dış catch bağlanmamış, iç try/catch bağlı',
      'async function f() { try { await g() } catch (c) { try { await h() } catch (d) { if (leaveIfSessionLost(d)) { return } } setError(c) } }',
    ],
    [
      'QA 3: yanlış argüman',
      'async function f() { try { await g() } catch (c) { if (leaveIfSessionLost(null)) { return } setError(c) } }',
    ],
    [
      'QA 4: ölü dalda çağrı',
      'async function f() { try { await g() } catch (c) { if (false) leaveIfSessionLost(c); setError(c) } }',
    ],
    [
      'QA 5: hiç çağrılmayan kapanışta',
      'async function f() { try { await g() } catch (c) { const k = () => leaveIfSessionLost(c); setError(c) } }',
    ],
    [
      'QA 6: Promise.allSettled + rejected',
      "async function f() { const r = await Promise.allSettled([g()]); if (r[0].status === 'rejected') setError(r[0].reason) }",
    ],
    ['QA 7: köşeli parantezle catch', "g()['catch']((c: unknown) => { setError(c) })"],
    ['DEV: .catch ifade gövdeli ok', 'g().catch(() => setError(true))'],
    ['DEV: .catch adlandırılmış işleyici', 'g().catch(hataGoster)'],
    ['DEV: .then(ok, hata)', 'g().then(goster, (c) => setError(c))'],
    ['DEV: bağlamasız catch', 'async function f() { try { await g() } catch { setError(true) } }'],
    [
      'DEV: yardımcı yalnız yorumda',
      'g().catch((c) => { /* if (leaveIfSessionLost(c)) { return } */ setError(c) })',
    ],
    [
      'DEV: başka yardımcı adı',
      'g().catch((c) => { if (isSessionLost(c)) { return } setError(c) })',
    ],
    [
      'DEV: yardımcı else dalıyla',
      'g().catch((c) => { if (leaveIfSessionLost(c)) { return } else { setError(c) } })',
    ],
    [
      'DEV: koşul olumsuzlanmış',
      'g().catch((c) => { if (!leaveIfSessionLost(c)) { setError(c) } })',
    ],
    [
      'DEV: iptal korumasının yerine başka deyim',
      'g().catch((c) => { if (c instanceof Error) { return } if (leaveIfSessionLost(c)) { return } setError(c) })',
    ],
    [
      'DEV: iç içe — dış bağlı, iç değil',
      'g().catch((c) => { if (leaveIfSessionLost(c)) { return } h().catch((e) => setError(e)) })',
    ],
  ]

  for (const [ad, kaynak] of katalog) {
    it(`kaçak biçim kırmızı: ${ad}`, () => {
      const { ihlaller } = oturumKapisiIhlalleri(QA_PANEL, kaynak)
      expect(ihlaller.length, kaynak).toBeGreaterThan(0)
      expect(
        ihlaller.every((ihlal) => ihlal.startsWith(`${QA_PANEL}:`)),
        ihlaller.join('\n'),
      ).toBe(true)
    })
  }

  const temiz: readonly [string, string][] = [
    [
      'bağlı catch',
      'async function f() { try { await g() } catch (cause) { if (leaveIfSessionLost(cause)) { return } setError(cause) } }',
    ],
    [
      'iptal korumasından sonra bağlı .catch',
      "g().catch((cause: unknown) => { if (cause instanceof DOMException && cause.name === 'AbortError') { return } if (leaveIfSessionLost(cause)) { return } setError(cause) })",
    ],
    [
      'köşeli parantezle bağlı catch',
      "g()['catch']((c: unknown) => { if (leaveIfSessionLost(c)) { return } setError(c) })",
    ],
    [
      'muaf catch',
      'async function f() { try { await g() } catch (cause) {\n  // oturum-düştü: muaf — giriş ekranı\n  setError(cause)\n} }',
    ],
    ['.then tek argüman', 'g().then((x) => goster(x))'],
  ]

  for (const [ad, kaynak] of temiz) {
    it(`"yok" eşi yeşil: ${ad}`, () => {
      expect(oturumKapisiIhlalleri(QA_PANEL, kaynak).ihlaller).toEqual([])
    })
  }
})
