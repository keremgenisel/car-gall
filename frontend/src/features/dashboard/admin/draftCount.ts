/**
 * `0031` D17 — taslakta bekleyen kayıt: en az bir dilinin KAYITLI satırı `draft` olan sayfa ya da
 * SSS. Kaydı olmayan dil sayılmaz; o "eksik dil"dir ve içerik ekranında ayrı gösteriliyor. Sistem
 * sayfaları da sayılır.
 */
export function countDrafts(
  entries: readonly { readonly locales: readonly { readonly status: string }[] }[],
): number {
  return entries.filter((entry) => entry.locales.some((row) => row.status === 'draft')).length
}
