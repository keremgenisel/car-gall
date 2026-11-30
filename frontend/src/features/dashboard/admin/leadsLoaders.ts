import { fetchNewsletterSummary, fetchRecentLeads } from '../../../shared/api/leadsAdmin'
import type { TileLoader } from './useTileData'

/** `0032` D16, D24 — Pano'nun dar son talepler okuması; liste ucu KULLANILMAZ (şart (b)). */
export const loadRecentLeads: TileLoader<Awaited<ReturnType<typeof fetchRecentLeads>>> = (
  locale,
  signal,
) => fetchRecentLeads(locale, signal)

/** `0032` D8, D16 — bülten sayıları; kendi isteği, son taleplerle paralel. */
export const loadNewsletterSummary: TileLoader<
  Awaited<ReturnType<typeof fetchNewsletterSummary>>
> = (locale, signal) => fetchNewsletterSummary(locale, signal)

/** `0032` D24 — sunucu en çok 5 döner; kutu da en çok 5 basar. */
export const RECENT_LEAD_LIMIT = 5
