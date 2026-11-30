import type { AppLocale } from '../lib/locale'
import { getJson, sendJson } from './client'
import type { MoneyView } from '../i18n/format'
import type { PagedResult } from './types'

/**
 * `0032` — panelin talep okumaları ve Pano'nun bülten sayıları. Sorgu dizesi yalnız `page` taşır (D23, AC-96):
 * kişisel bir değer adres satırına, tarayıcı geçmişine ya da erişim günlüğüne girmez. `0033` D1 — tek yazma isteği
 * kişisel bilgileri silmedir; adres yalnız talep kimliğini taşır, gövde yok (C5).
 */

const LEADS = '/api/admin/leads'

/** `0032` D4 — liste satırı. Telefon, e-posta ve mesaj yok (SS2). */
export interface LeadListItem {
  readonly id: string
  readonly type: string
  readonly status: string
  readonly capturedAt: string
  readonly branchId: string
  readonly vehicleModelName: string
  readonly fullName: string | null
  readonly isAnonymized: boolean
}

/** `0032` D24 — Pano'nun dar satırı: ad ve iletişim yok. */
export interface LeadRecentItem {
  readonly id: string
  readonly type: string
  readonly capturedAt: string
  readonly vehicleModelName: string
}

export interface LeadContact {
  readonly fullName: string | null
  readonly phone: string | null
  readonly email: string | null
  readonly message: string | null
}

export interface LeadVehicle {
  readonly listingId: string
  readonly vehicleId: string | null
  readonly modelName: string
  readonly price: MoneyView | null
}

/**
 * `0033` D6 — aynı e-posta ya da telefonla bırakılmış diğer talep: TAM OLARAK bu dört alan. Ad ve iletişim yok;
 * eşleşme sunucuda yapılır (D21).
 */
export interface LeadRelatedItem {
  readonly id: string
  readonly type: string
  readonly capturedAt: string
  readonly vehicleModelName: string
}

/** `0032` D5 — detay; `0033` D6 — silme anı ve ilgili talepler. */
export interface LeadDetail {
  readonly id: string
  readonly type: string
  readonly status: string
  readonly capturedAt: string
  readonly submittedLocale: string
  readonly branchId: string
  readonly consentGiven: boolean
  readonly privacyNoticeStatus: string
  readonly contact: LeadContact
  readonly isAnonymized: boolean
  readonly vehicle: LeadVehicle
  readonly anonymizedAt: string | null
  readonly relatedLeads: readonly LeadRelatedItem[]
}

/** `0032` D8 — bülten sayıları. */
export interface NewsletterSummary {
  readonly activeCount: number
  readonly pendingCount: number
}

/** D14 — 1. sayfa parametresiz; sonraki sayfalar yalnız `page`. */
export function fetchLeads(
  page: number,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<PagedResult<LeadListItem>> {
  return getJson<PagedResult<LeadListItem>>(
    page > 1 ? `${LEADS}?page=${page}` : LEADS,
    locale,
    signal,
  )
}

export function fetchLead(
  id: string,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<LeadDetail> {
  return getJson<LeadDetail>(`${LEADS}/${encodeURIComponent(id)}`, locale, signal)
}

/** `0033` D1 — kişisel bilgileri siler. Gövdesiz `POST`; başarıda `204`. */
export async function anonymizeLead(
  id: string,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<void> {
  await sendJson<never>(
    'POST',
    `${LEADS}/${encodeURIComponent(id)}/anonymize`,
    undefined,
    locale,
    signal,
  )
}

/** D24 — parametresiz (AC-74: sorgu dizesi boş). */
export function fetchRecentLeads(
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<readonly LeadRecentItem[]> {
  return getJson<readonly LeadRecentItem[]>(`${LEADS}/recent`, locale, signal)
}

/** D8 — parametresiz. */
export function fetchNewsletterSummary(
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<NewsletterSummary> {
  return getJson<NewsletterSummary>('/api/admin/newsletter/summary', locale, signal)
}
