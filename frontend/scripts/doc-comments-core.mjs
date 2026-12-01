import ts from 'typescript'

/**
 * `0034` D8 — `check:comments`'in çekirdeği: blok yorumu TypeScript'in kendi ayrıştırıcısıyla bulunur.
 *
 * Satır sezgisi dizedeki `'**' + '/admin/**'` gibi bir glob'u yorum sanıyordu (yanlış pozitif) ve tek satırlık,
 * düz `/* *` + `/` ya da `.mjs` dosyasındaki kusuru görmüyordu (yanlış negatif). Burada yorumlar sözdizimi
 * ağacının belirteçlerinden okunur: dize, regex, şablon ve JSX metni yorum değildir.
 *
 * Kural yalnız SATIR BAŞINDA açılan blok yorumlarına uygulanır (açılıştan önce yalnız boşluk). JSX içindeki
 * `{` + `/* … *` + `/}` ve satır içi `a /* not *` + `/ + b` kapsam dışı. Üç koşul hata verir:
 * 1. kapanıştan sonra AYNI satırda boşluk dışı metin var (yorum erken kapanmış, kuyruğu koda dönmüş);
 * 2. kapanış satır sonunda ve sonraki boş olmayan satır `*` ile başlıyor (JSDoc gövdesi devam ediyor);
 * 3. yorum hiç kapanmıyor.
 *
 * Meşru iki biçim (QA 2 BULGU-4) yeşil kalır: koşul 2'de sonraki satırın `*`'ı bir üretecin (`*uret()`) gerçek
 * belirteciyse; koşul 1'de tek satırlık `/** @type {…} *` + `/` (ya da `@satisfies`) kuyruğu `(` ile başlıyorsa (JSDoc
 * tür dönüşümü). Bilinen, düzeltilmeyen yanlış pozitifler (satır başında argüman etiketi, satır içi
 * `eslint-disable`, satır başında `* b` ile süren çarpma) `check-doc-comments.mjs`'in `ISTISNALAR` listesine
 * `dosya:satır` olarak yazılır (D8 Bedel).
 */
export function docYorumBulgulari(dosyaAdi, metin) {
  return docYorumTaramasi(dosyaAdi, metin).bulgular
}

/** Bulgular ve dosyanın ayrıştırma tanısı sayısı (tanılı dosyada ağaç eksik olabilir; CLI bunu basar). */
export function docYorumTaramasi(dosyaAdi, metin) {
  const kaynak = ts.createSourceFile(
    dosyaAdi,
    metin,
    ts.ScriptTarget.Latest,
    true,
    betikTuru(dosyaAdi),
  )
  const yorumlar = new Map()
  const uretecYildizlari = new Set()

  const topla = (araliklar) => {
    for (const aralik of araliklar ?? []) {
      if (aralik.kind === ts.SyntaxKind.MultiLineCommentTrivia) yorumlar.set(aralik.pos, aralik)
    }
  }

  const yuru = (dugum) => {
    // JSX metni trivia değildir: başındaki `//` ya da `/*` metindir, yorum değil.
    if (
      dugum.kind !== ts.SyntaxKind.JsxText &&
      dugum.kind !== ts.SyntaxKind.JsxTextAllWhiteSpaces
    ) {
      topla(ts.getLeadingCommentRanges(metin, dugum.pos))
      topla(ts.getTrailingCommentRanges(metin, dugum.end))
    }
    if (dugum.asteriskToken !== undefined && !ts.isYieldExpression(dugum))
      uretecYildizlari.add(dugum.asteriskToken.getStart(kaynak))
    for (const cocuk of dugum.getChildren(kaynak)) yuru(cocuk)
  }
  yuru(kaynak)

  const bulgular = []
  for (const aralik of [...yorumlar.values()].sort((a, b) => a.pos - b.pos)) {
    const satirBasi = metin.lastIndexOf('\n', aralik.pos - 1) + 1
    if (metin.slice(satirBasi, aralik.pos).trim() !== '') continue

    const govde = metin.slice(aralik.pos, aralik.end)
    const { line } = kaynak.getLineAndCharacterOfPosition(aralik.pos)
    const ilkSatir = govde.split(/\r?\n/)[0].trim()
    const yer = `${dosyaAdi}:${line + 1}`

    if (!govde.endsWith('*/') || govde.length < 4) {
      bulgular.push(`${yer}  yorum kapanmıyor: ${ilkSatir}`)
      continue
    }

    const satirSonu = metin.indexOf('\n', aralik.end)
    const kuyruk = metin
      .slice(aralik.end, satirSonu < 0 ? metin.length : satirSonu)
      .replace(/\r$/, '')
    const turDonusumu =
      /^\/\*\*\s*@(?:type|satisfies)\s*\{.*\}\s*\*\/$/.test(govde) &&
      kuyruk.trimStart().startsWith('(')
    if (kuyruk.trim() !== '' && !turDonusumu) {
      const { line: kapanis } = kaynak.getLineAndCharacterOfPosition(aralik.end)
      bulgular.push(
        `${dosyaAdi}:${kapanis + 1}  yorum erken kapanıyor, kuyruğu koda dönüyor: '${kuyruk.trim()}'`,
      )
      continue
    }

    if (satirSonu >= 0) {
      const sonrakiKonum = metin.slice(satirSonu + 1).search(/\S/)
      const yildiz = satirSonu + 1 + sonrakiKonum
      if (sonrakiKonum >= 0 && metin[yildiz] === '*' && !uretecYildizlari.has(yildiz)) {
        const { line: kapanis } = kaynak.getLineAndCharacterOfPosition(aralik.end)
        bulgular.push(
          `${dosyaAdi}:${kapanis + 1}  yorum satır sonunda erken kapanıyor, sonraki satır '*' ile devam ediyor`,
        )
      }
    }
  }

  return { bulgular, ayristirmaHatalari: kaynak.parseDiagnostics?.length ?? 0 }
}

/**
 * `dosya:satır` istisnaları (D8 Bedel): eşleşen bulgu düşer; hiçbir bulguyla eşleşmeyen istisna ayrıca döner (bayat
 * istisna kapıyı kırmızı yapar, liste kendiliğinden temiz kalır).
 */
export function istisnalariUygula(bulgular, istisnalar) {
  const kullanilan = new Set()
  const kalan = bulgular.filter((bulgu) => {
    const yer = bulgu.slice(0, bulgu.indexOf('  '))
    if (!istisnalar.includes(yer)) return true
    kullanilan.add(yer)
    return false
  })
  return { kalan, bayat: istisnalar.filter((istisna) => !kullanilan.has(istisna)) }
}

function betikTuru(dosyaAdi) {
  if (dosyaAdi.endsWith('.tsx')) return ts.ScriptKind.TSX
  if (dosyaAdi.endsWith('.ts')) return ts.ScriptKind.TS
  if (dosyaAdi.endsWith('.jsx')) return ts.ScriptKind.JSX
  return ts.ScriptKind.JS
}
