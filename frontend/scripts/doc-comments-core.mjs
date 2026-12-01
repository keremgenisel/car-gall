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
 */
export function docYorumBulgulari(dosyaAdi, metin) {
  const kaynak = ts.createSourceFile(
    dosyaAdi,
    metin,
    ts.ScriptTarget.Latest,
    true,
    betikTuru(dosyaAdi),
  )
  const yorumlar = new Map()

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
    if (kuyruk.trim() !== '') {
      const { line: kapanis } = kaynak.getLineAndCharacterOfPosition(aralik.end)
      bulgular.push(
        `${dosyaAdi}:${kapanis + 1}  yorum erken kapanıyor, kuyruğu koda dönüyor: '${kuyruk.trim()}'`,
      )
      continue
    }

    if (satirSonu >= 0) {
      const sonraki = metin
        .slice(satirSonu + 1)
        .split(/\r?\n/)
        .find((s) => s.trim() !== '')
      if (sonraki !== undefined && sonraki.trim().startsWith('*')) {
        const { line: kapanis } = kaynak.getLineAndCharacterOfPosition(aralik.end)
        bulgular.push(
          `${dosyaAdi}:${kapanis + 1}  yorum satır sonunda erken kapanıyor, sonraki satır '*' ile devam ediyor`,
        )
      }
    }
  }

  return bulgular
}

function betikTuru(dosyaAdi) {
  if (dosyaAdi.endsWith('.tsx')) return ts.ScriptKind.TSX
  if (dosyaAdi.endsWith('.ts')) return ts.ScriptKind.TS
  if (dosyaAdi.endsWith('.jsx')) return ts.ScriptKind.JSX
  return ts.ScriptKind.JS
}
