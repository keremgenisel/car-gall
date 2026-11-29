import type { AdminView } from './route'

/**
 * `0031` D2/D13 — bir rolün bir panel ekranına erişip erişemediği. Gezinme, "erişim yok" hâli ve
 * Pano kutularının görünürlüğü AYNI yüklemden okur; ayrı bir liste ilk yeni rolde ayrışırdı.
 *
 * <p>Bu bir güvenlik sınırı DEĞİL (`0006` C19): sınır sunucudaki politikadır. Burada yalnız,
 * yetkisi olmayana `403`'e yürüyen bir ekran ya da bağlantı basılmaz.</p>
 *
 * <p>Model tek rol taşıyor (D10). Çoklu rol gelirse "rollerden biri erişiyorsa" diye genişler.</p>
 */
export function canAccess(role: string, view: AdminView): boolean {
  if (MANAGER_VIEWS.has(view)) {
    return role === 'manager'
  }

  if (CONTENT_VIEWS.has(view)) {
    return role === 'manager' || role === 'content_editor'
  }

  return true
}

/** `0008` AC-4, `0020` D2, `0021` D4, `0030` D5 — yalnız Yönetici. */
const MANAGER_VIEWS: ReadonlySet<AdminView> = new Set<AdminView>([
  'staff',
  'gallery',
  'branches',
  'branch-new',
  'branch-edit',
  'brands',
  'brand-edit',
  'field-settings',
])

/** `0017` D24/D25, `0022` D9 — İçerik bölümü: Yönetici ve İçerik Editörü. */
const CONTENT_VIEWS: ReadonlySet<AdminView> = new Set<AdminView>([
  'content',
  'content-edit',
  'content-home',
])
