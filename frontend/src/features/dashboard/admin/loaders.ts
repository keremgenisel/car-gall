import { fetchVehicles, fetchVehicleSummary } from '../../../shared/api/catalogAdmin'
import { fetchAdminFaq, fetchAdminPages } from '../../../shared/api/contentAdmin'
import { countDrafts } from './draftCount'
import type { TileLoader } from './useTileData'

/** `0031` D17 — kutu en çok beş satır basar, sunucu fazlasını dönse bile. */
export const RECENT_VEHICLE_LIMIT = 5

/**
 * `0031` D17 — Pano özeti `archived=false` ile okur: araç listesi ekranının varsayılan görünümüyle
 * AYNI çağrı, aynı eksik bilgi kuralı (`0030` D16). Durum ve arşiv sayıları bayraktan bağımsız.
 */
export const loadVehicleCounts: TileLoader<Awaited<ReturnType<typeof fetchVehicleSummary>>> = (
  locale,
  signal,
) => fetchVehicleSummary(locale, signal, false)

/** `0031` D16/D17 — arşivde olmayanlar, "son güncellenen" ekseni (`0010b` D25), beş satır. */
export const loadRecentVehicles: TileLoader<Awaited<ReturnType<typeof fetchVehicles>>> = (
  locale,
  signal,
) => fetchVehicles(locale, 1, 'last-updated', signal, false, RECENT_VEHICLE_LIMIT)

/** `0031` D18 — iki istek kendi içinde de paralel. */
export const loadDraftContent: TileLoader<{ readonly pages: number; readonly faq: number }> = (
  locale,
  signal,
) =>
  Promise.all([fetchAdminPages(locale, signal), fetchAdminFaq(locale, signal)]).then(
    ([pages, faq]) => ({
      pages: countDrafts(pages),
      faq: countDrafts(faq),
    }),
  )
