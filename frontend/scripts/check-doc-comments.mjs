import { existsSync, readFileSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { docYorumBulgulari } from './doc-comments-core.mjs'

/**
 * CI kapısı: blok yorumu erken kapanmamalı. `**R4**` ile `**D6**` arasına `·` yerine `/` koymak kaynakta `**` +
 * `/` üretir, yani yorumun sonlandırıcısını; yorumun kalanı koda dönüşür. Kusur `0012a`, `0012b` ve `0012c`'de
 * üç kez tekrarladı. Ayraç `·` olmalı (docs/frontend.md § 5).
 *
 * `0034` D8: yorumlar TypeScript'in ayrıştırıcısıyla bulunur (`doc-comments-core.mjs`). Kapsam `src/`, `e2e/`,
 * `scripts/` ve kök yapılandırma dosyaları; uzantılar `.ts`, `.tsx`, `.js`, `.mjs`, `.cjs`. Kapının kendi
 * fikstür testi: `npm run check:comments:self`.
 */
const kok = fileURLToPath(new URL('..', import.meta.url))
const UZANTI = /\.(ts|tsx|js|mjs|cjs)$/
const ATLA = new Set(['node_modules', 'dist', 'test-results', 'playwright-report'])

const dosyalar = [
  ...['src', 'e2e', 'scripts'].flatMap((klasor) => walk(`${kok}${klasor}`)),
  ...readdirSync(kok, { withFileTypes: true })
    .filter((ad) => ad.isFile() && UZANTI.test(ad.name))
    .map((ad) => `${kok}${ad.name}`),
]

if (dosyalar.length === 0) {
  console.error('check:comments hiç dosya bulamadı; kapsam boş.')
  process.exit(1)
}

const hatalar = dosyalar.flatMap((dosya) =>
  docYorumBulgulari(kisa(dosya), readFileSync(dosya, 'utf8')),
)

if (hatalar.length > 0) {
  console.error(
    'Blok yorumu erken kapanıyor ya da kapanmıyor; iki referansı `·` ile ayır (docs/frontend.md § 5):',
  )
  for (const hata of hatalar) console.error(`  ${hata}`)
  process.exit(1)
}

console.log(`Blok yorumlarında erken kapanış yok (${dosyalar.length} dosya).`)

function walk(klasor) {
  if (!existsSync(klasor)) return []
  const cikti = []
  for (const ad of readdirSync(klasor, { withFileTypes: true })) {
    if (ATLA.has(ad.name)) continue
    const tam = `${klasor}/${ad.name}`
    if (ad.isDirectory()) cikti.push(...walk(tam))
    else if (UZANTI.test(ad.name)) cikti.push(tam)
  }
  return cikti
}

function kisa(yol) {
  return yol.startsWith(kok) ? yol.slice(kok.length) : yol
}
