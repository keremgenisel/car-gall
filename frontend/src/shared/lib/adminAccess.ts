import {
  AUTHENTICATED_VIEWS,
  CONTENT_VIEWS,
  LEADS_VIEWS,
  MANAGER_VIEWS,
  type AdminView,
} from './adminViews'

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
  if (AUTHENTICATED_VIEWS.has(view)) {
    return true
  }

  if (MANAGER_VIEWS.has(view)) {
    return role === 'manager'
  }

  if (CONTENT_VIEWS.has(view)) {
    return role === 'manager' || role === 'content_editor'
  }

  if (LEADS_VIEWS.has(view)) {
    return role === 'manager' || role === 'sales_advisor'
  }

  // `0032` D26 — KAPALI varsayılan: kümesi olmayan görünüm kimseye açık değil (Tuzak 4).
  return false
}
