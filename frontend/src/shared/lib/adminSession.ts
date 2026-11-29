import { ApiError } from '../api/client'
import { ADMIN_SEGMENT, parseRoute } from './route'

/**
 * `0031` D5–D8 — panelin dönüş adresi ve "oturum düştü" kararı. TEK yer.
 *
 * <p><b>Yalnız panelden içe aktarılır</b> (D12, AC-42): vitrin girişi bu dosyayı görmez ve
 * `shared/lib`'in dizin dosyası yoktur.</p>
 */

const PANEL_ROOT = `/${ADMIN_SEGMENT}`

/** Hedefin üretildiği adres parçaları; testler kendi değerini verir (tuzak 4: jsdom `pathname` `/`). */
export type ReturnSource = Pick<Location, 'pathname' | 'search' | 'origin'>

/**
 * D5/D6 — giriş sonrası dönülecek adres = BULUNULAN adres. Hiçbir sorgu parametresinden hedef
 * okunmaz; sorgu dizesi taşınır ama yorumlanmaz. `#` parçası atılır.
 *
 * <p>Aynı köken, ilk yol parçası `admin`, yol `//` ya da `/\` ile başlamıyor: biri tutmazsa
 * `/admin`. `/admin/password` da `/admin`'dir: parola değişince oturumlar kapanıyor.</p>
 */
export function returnTarget(source: ReturnSource = window.location): string {
  const raw = source.pathname + source.search

  if (raw.startsWith('//') || raw.startsWith('/\\') || !raw.startsWith('/')) {
    return PANEL_ROOT
  }

  let url: URL

  try {
    url = new URL(raw, source.origin)
  } catch {
    return PANEL_ROOT
  }

  if (url.origin !== source.origin || url.pathname.split('/')[1] !== ADMIN_SEGMENT) {
    return PANEL_ROOT
  }

  // Rotanın kendi kararıyla: `/admin/password/`, `/admin//password` ve `/admin/password/x` de
  // parola ekranıdır (QA 2 BULGU-3); dize karşılaştırması onları kaçırıyordu.
  const route = parseRoute(url.pathname)
  if (route.kind === 'admin' && route.view === 'password') {
    return PANEL_ROOT
  }

  return url.pathname + url.search
}

/**
 * D8 — oturum düşmüştür: `401` VE kod `identity.no_session` ya da gövdesiz `401`'in kodu
 * (`api.unavailable`, politika reddi). Durum koduna da bakılır: `403 identity.no_session`
 * (`CrossOriginGuard`) oturum düşmesi değildir (AC-75). `two_factor_invalid`,
 * `two_factor_pending_expired` ve `invalid_credentials` taşıyan `401` de değildir (AC-37).
 */
export function isSessionLost(cause: unknown): boolean {
  return (
    cause instanceof ApiError &&
    cause.status === 401 &&
    (cause.errorCode === 'identity.no_session' || cause.errorCode === 'api.unavailable')
  )
}

/**
 * D8 — her panel ekranının ve her Pano kutusunun hata yolu, kendi hatasını göstermeden ÖNCE
 * bunu sorar. Oturum düştüyse bulunulan adrese TAM gezinme yapar (giriş formu orada basılır,
 * giriş sonrası aynı ekrana dönülür) ve `true` döner; çağıran başka bir şey basmaz.
 *
 * <p>Bağlantı kapısı: `src/app/admin/panelKapilari.test.ts` panel kaynağındaki her hata dalını tarar.</p>
 */
export function leaveIfSessionLost(cause: unknown): boolean {
  if (!isSessionLost(cause)) {
    return false
  }

  window.location.assign(returnTarget())
  return true
}
