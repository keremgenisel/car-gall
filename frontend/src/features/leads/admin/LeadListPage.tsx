import { useEffect, useState } from 'react'
import { useLocale } from '../../../app/localeContext'
import { ApiError } from '../../../shared/api/client'
import { fetchBranchList } from '../../../shared/api/dealershipAdmin'
import { fetchLeads, type LeadListItem } from '../../../shared/api/leadsAdmin'
import type { PagedResult } from '../../../shared/api/types'
import { formatDateTime } from '../../../shared/i18n/format'
import { leaveIfSessionLost } from '../../../shared/lib/adminSession'
import { adminPath, leadDetailPath } from '../../../shared/lib/route'
import { EmptyState, ErrorState, Skeleton } from '../../../shared/ui'
import { leadTypeKey } from './leadTypeKey'
import './leads.css'

type Load =
  | { readonly kind: 'loading' }
  | { readonly kind: 'ready'; readonly page: PagedResult<LeadListItem> }
  | { readonly kind: 'error' }
  | { readonly kind: 'forbidden' }

/**
 * `0032` D14 — talep listesi: en yeni üstte, sayfalı. Telefon, e-posta ve mesaj YOK (SS2); satır detaya
 * bağlantıdır.
 *
 * <p><b>Adres</b> (D23, AC-96): yalnız `?page=`; 1. sayfa parametresizdir. Sayfa değişince adres `replaceState`
 * ile güncellenir, geçmiş büyümez. Adres panelin kendi okuması: AC-28 kapısının izin listesinde.</p>
 *
 * <p><b>Şube adı</b> (D7) talep isteğine PARALEL okunur; hatası talebi düşürmez, hücre "—" olur.</p>
 */
export function LeadListPage() {
  const { locale, t } = useLocale()
  const [page, setPage] = useState(readPage)
  const [attempt, setAttempt] = useState(0)
  const key = `${locale}:${page}:${attempt}`
  const [result, setResult] = useState<{ readonly key: string; readonly value: Load } | null>(null)
  const [branches, setBranches] = useState<ReadonlyMap<string, string>>(new Map())

  useEffect(() => {
    const controller = new AbortController()

    fetchLeads(page, locale, controller.signal)
      .then((value) => setResult({ key, value: { kind: 'ready', page: value } }))
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') {
          return
        }

        if (leaveIfSessionLost(cause)) {
          return
        }

        setResult({
          key,
          value:
            cause instanceof ApiError && cause.status === 403
              ? { kind: 'forbidden' }
              : { kind: 'error' },
        })
      })

    return () => controller.abort()
  }, [key, locale, page])

  useEffect(() => {
    const controller = new AbortController()

    fetchBranchList(locale, controller.signal)
      .then((list) => setBranches(new Map(list.map((branch) => [branch.branchId, branch.name]))))
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') {
          return
        }

        if (leaveIfSessionLost(cause)) {
          return
        }

        // D7 — şube adının hatası talep verisini düşürmez: hücreler "—" kalır, hata bandı yok (AC-57).
        setBranches(new Map())
      })

    return () => controller.abort()
  }, [locale])

  const state: Load = result !== null && result.key === key ? result.value : { kind: 'loading' }

  function go(next: number) {
    window.history.replaceState(
      window.history.state,
      '',
      next > 1 ? `${adminPath('leads')}?page=${next}` : adminPath('leads'),
    )
    setPage(next)
  }

  if (state.kind === 'forbidden') {
    return (
      <div className="admin-page">
        <EmptyState
          title={t('admin.noAccess.title')}
          description={t('admin.noAccess.body')}
          testId="admin-no-access"
        />
      </div>
    )
  }

  return (
    <div className="admin-page" data-testid="lead-list">
      <h1 className="admin-page__title">{t('leads.title')}</h1>

      {state.kind === 'loading' ? (
        <div data-testid="lead-list-loading">
          <Skeleton shape="line" />
          <Skeleton shape="line" />
          <Skeleton shape="line" />
        </div>
      ) : null}

      {state.kind === 'error' ? (
        <ErrorState
          testId="lead-list-error"
          title={t('leads.error.title')}
          description={t('leads.error.body')}
          retryLabel={t('leads.retry')}
          onRetry={() => setAttempt((value) => value + 1)}
        />
      ) : null}

      {state.kind === 'ready' && state.page.items.length === 0 ? (
        <EmptyState
          title={t('leads.empty.title')}
          description={t('leads.empty.body')}
          testId="lead-list-empty"
        />
      ) : null}

      {state.kind === 'ready' && state.page.items.length > 0 ? (
        <>
          <ul className="lead-list">
            {state.page.items.map((lead) => (
              <li key={lead.id}>
                <a
                  className="lead-list__row"
                  href={leadDetailPath(lead.id)}
                  data-testid={`lead-row-${lead.id}`}
                >
                  <span className="lead-list__cell" data-field="date">
                    <span className="lead-list__label">{t('leads.column.date')}</span>
                    {formatDateTime(lead.capturedAt, locale)}
                  </span>
                  <span className="lead-list__cell" data-field="type">
                    <span className="lead-list__label">{t('leads.column.type')}</span>
                    {t(leadTypeKey(lead.type))}
                  </span>
                  <span className="lead-list__cell" data-field="vehicle" dir="auto">
                    <span className="lead-list__label">{t('leads.column.vehicle')}</span>
                    {lead.vehicleModelName}
                  </span>
                  <span className="lead-list__cell" data-field="branch">
                    <span className="lead-list__label">{t('leads.column.branch')}</span>
                    <span dir="auto">{branches.get(lead.branchId) ?? t('leads.none')}</span>
                  </span>
                  <span className="lead-list__cell" data-field="name">
                    <span className="lead-list__label">{t('leads.column.name')}</span>
                    {lead.isAnonymized ? (
                      <span className="lead-list__anonymized">{t('leads.anonymized')}</span>
                    ) : (
                      <span dir="auto">{lead.fullName ?? t('leads.none')}</span>
                    )}
                  </span>
                  <span className="lead-list__cell" data-field="status">
                    <span className="lead-list__label">{t('leads.column.status')}</span>
                    {t(`lead.status.${lead.status}`)}
                  </span>
                </a>
              </li>
            ))}
          </ul>

          {state.page.totalPages > 1 ? (
            <nav
              className="vehicle-list__pager"
              aria-label={t('vehicle.list.pager')}
              data-testid="lead-pager"
            >
              <button
                type="button"
                className="ui-button ui-button--secondary"
                disabled={state.page.page <= 1}
                onClick={() => go(state.page.page - 1)}
              >
                {t('vehicle.list.previous')}
              </button>
              <span data-testid="lead-page-indicator">
                {t('vehicle.list.pageOf', {
                  page: state.page.page,
                  totalPages: state.page.totalPages,
                })}
              </span>
              <button
                type="button"
                className="ui-button ui-button--secondary"
                disabled={state.page.page >= state.page.totalPages}
                onClick={() => go(state.page.page + 1)}
              >
                {t('vehicle.list.next')}
              </button>
            </nav>
          ) : null}
        </>
      ) : null}
    </div>
  )
}

/** D14 — adresin tek okuması: `page`; sayı değilse ya da 1'den küçükse 1. */
function readPage(): number {
  const raw = new URLSearchParams(window.location.search).get('page')
  const value = raw === null ? Number.NaN : Number.parseInt(raw, 10)
  return Number.isFinite(value) && value >= 1 ? value : 1
}
