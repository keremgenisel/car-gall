import { docYorumBulgulari, istisnalariUygula } from './doc-comments-core.mjs'
import { istisnaliBicimler, katalog, yesiller } from './doc-comments-fixtures.mjs'

/**
 * `0034` D8 — `check:comments`'in fikstür kendi-testi (AC-21..24, AC-39..41). CI'da ayrı bir adım olarak koşar.
 *
 * Fikstürler bellekte kurulur: diskte duran kusurlu bir fikstür `tsc`, ESLint ve Prettier'ı da kırardı. Dosya
 * adı uzantıyı ve klasörü taşır; çekirdek ayrıştırıcıyı uzantıdan seçer. Her sabotaj biçiminin bir temiz eşi var:
 * biçim kırmızı, temiz eşi yeşil vermezse adım düşer.
 */
const hatalar = []
const satirlar = []

for (const [no, aciklama, dosya, kusurlu, temiz] of katalog) {
  const kirmizi = docYorumBulgulari(dosya, kusurlu)
  const yesil = docYorumBulgulari(dosya, temiz)
  satirlar.push(
    `${no.padStart(2)}  ${kirmizi.length > 0 ? 'kırmızı' : 'YEŞİL!'} / ${yesil.length === 0 ? 'yeşil' : 'KIRMIZI!'}  ${aciklama}`,
  )
  if (kirmizi.length === 0) hatalar.push(`biçim ${no} (${aciklama}) kırmızı vermedi`)
  if (yesil.length > 0) hatalar.push(`biçim ${no}'in temiz eşi kırmızı: ${yesil.join(' / ')}`)
}

for (const [no, aciklama, dosya, metin] of yesiller) {
  const bulgular = docYorumBulgulari(dosya, metin)
  satirlar.push(`${no.padStart(3)} ${bulgular.length === 0 ? 'yeşil' : 'KIRMIZI!'}  ${aciklama}`)
  if (bulgular.length > 0) hatalar.push(`${no} (${aciklama}) yanlış alarm: ${bulgular.join(' / ')}`)
}

for (const [no, aciklama, dosya, metin, yer] of istisnaliBicimler) {
  const bulgular = docYorumBulgulari(dosya, metin)
  const istisnali = istisnalariUygula(bulgular, [yer])
  const bayat = istisnalariUygula([], [yer]).bayat
  satirlar.push(
    `${no.padStart(3)} ${bulgular.length > 0 ? 'kırmızı' : 'YEŞİL!'} / istisnayla ${istisnali.kalan.length === 0 ? 'yeşil' : 'KIRMIZI!'} / bayat istisna ${bayat.length === 1 ? 'kırmızı' : 'YEŞİL!'}  ${aciklama}`,
  )
  if (bulgular.length === 0)
    hatalar.push(`${no} (${aciklama}) bilinen yanlış pozitif artık yeşil; Bedel'den çıkar`)
  if (istisnali.kalan.length > 0 || istisnali.bayat.length > 0)
    hatalar.push(`${no} istisna yolu çalışmıyor: ${istisnali.kalan.join(' / ')}`)
  if (bayat.length !== 1) hatalar.push(`${no} bayat istisna yakalanmadı`)
}

for (const satir of satirlar) console.log(satir)

if (katalog.length < 22) hatalar.push(`katalog ${katalog.length} biçim; en az 22 olmalı`)

if (hatalar.length > 0) {
  console.error('check:comments kendi-testi düştü:')
  for (const hata of hatalar) console.error(`  ${hata}`)
  process.exit(1)
}

console.log(
  `check:comments kendi-testi: ${katalog.length} biçim kırmızı, eşleri ve ${yesiller.length} yanlış pozitif fikstürü yeşil; ${istisnaliBicimler.length} bilinen yanlış pozitif kırmızı ve istisnayla yeşil.`,
)
